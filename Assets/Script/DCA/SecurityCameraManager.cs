using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using OUTBREAK.Core;   // Enum PlayerRole (DCA, Survivor, Infected)
using OUTBREAK.Game;   // PlayerRoleRegistry quản lý Role phân bổ
using OUTBREAK.Lobby;  // MapDatabase, MapInfo
using TaskMgr = Outbreak.Game.TaskManager; // Alias để tránh conflict namespace
using GameTask = Outbreak.Game.GameTaskObject; // Alias để tránh conflict namespace

/// <summary>
/// Quản lý Hệ thống Camera An Ninh với 2 chế độ:
/// 1. Màn hình TV đa kênh (Multi-View TV Grid 6 Camera - 2x3 như màn hình an ninh)
/// 2. Xem toàn màn hình 1 Camera (Single CCTV View với HUD chi tiết)
/// </summary>
public partial class SecurityCameraManager : MonoBehaviour
{
    public static SecurityCameraManager Instance { get; private set; }

    public enum CamViewState
    {
        Closed,       // Đang ở Gameplay hoặc Dashboard
        MultiViewTV,  // Đang ở màn hình TV 6 camera
        SingleCCTV    // Đang xem 1 camera toàn màn hình
    }

    [Header("Cameras Setup")]
    [SerializeField] private SecurityCameraPoint[] cameras;
    private int currentCamIndex = 0;

    [Header("UI - Fullscreen Single CCTV View")]
    [SerializeField] private GameObject cctvCanvas;
    [SerializeField] private GameObject singleViewPanel; // Panel chứa HUD đơn cam (txtCamName, txtRec, v.v.)
    [SerializeField] private TextMeshProUGUI textCamName;
    [SerializeField] private TextMeshProUGUI textMapName;
    [SerializeField] private TextMeshProUGUI textRecStatus;
    [Tooltip("Nút [C] Quay về trên giao diện Single CCTV")]
    [SerializeField] private Button btnReturnFromSingle;

    [Header("UI - Morse Reference Chart (MG4)")]
    [Tooltip("Panel hiển thị Bảng Tra Mã Morse cho DCA. Bấm phím [M] để bật/tắt.")]
    [SerializeField] private GameObject morseReferenceChartPanel;

    [Header("UI - 6-Camera TV Grid (Multi-View)")]
    [Tooltip("Panel màn hình TV hiển thị lưới 6 Camera (2x3)")]
    [SerializeField] private GameObject tvGridPanel;
    [Tooltip("Container chứa 6 màn hình con (hoặc kéo trực tiếp 6 RawImage bên dưới)")]
    [SerializeField] private Transform tvScreensContainer;
    [SerializeField] private RawImage[] tvCameraScreens;
    [SerializeField] private Button[] tvCameraButtons;
    [SerializeField] private Button btnReturnFromTV;

    [Header("State")]
    public CamViewState currentViewState = CamViewState.Closed;
    public bool isViewingCamera => currentViewState != CamViewState.Closed;

    private int lastCloseFrame = -1;
    public bool JustClosedCameraThisFrame => Time.frameCount == lastCloseFrame;

    private RenderTexture[] camRenderTextures;
    private Camera displayKeeperCamera; // Camera ngầm chống 100% lỗi 'Display 1 No cameras rendering'
    private PlayerCamera localPlayerCamera;
    private Camera localPlayerActualCamera;
    private Camera sceneFallbackCamera;
    private PlayerController localPlayerController;

    private void Awake()
    {
        Instance = this;
        CreateDisplayKeeperCamera();
    }

    private void OnEnable()
    {
        if (TaskMgr.Instance != null)
        {
            TaskMgr.Instance.OnTaskCompleted -= OnCameraTaskCompletedRefresh;
            TaskMgr.Instance.OnTaskCompleted += OnCameraTaskCompletedRefresh;
        }

        Outbreak.CameraRepairTask.CameraRepairTaskManager.OnCameraRepairedEvent -= HandleCameraRepairedDirect;
        Outbreak.CameraRepairTask.CameraRepairTaskManager.OnCameraRepairedEvent += HandleCameraRepairedDirect;
    }

    private void OnDisable()
    {
        if (TaskMgr.Instance != null)
        {
            TaskMgr.Instance.OnTaskCompleted -= OnCameraTaskCompletedRefresh;
        }

        Outbreak.CameraRepairTask.CameraRepairTaskManager.OnCameraRepairedEvent -= HandleCameraRepairedDirect;
        
        // Giải phóng RenderTextures khi component bị disable
        CleanupRenderTextures();
    }

    private void OnDestroy()
    {
        // Giải phóng RenderTextures khi component bị destroy
        CleanupRenderTextures();
    }

    /// <summary>
    /// Trả camera TV sảnh về chiếu lên RenderTexture riêng của nó.
    /// Lưới DCA / xem đơn không được chiếm camera này, nếu không TV sảnh sẽ đứng hình.
    /// </summary>
    private void RestoreWorldTVCamera(int index)
    {
        SecurityCameraPoint point = GetCameraPoint(index);
        if (point == null || !point.IsWorldTV || point.CamComponent == null) return;
        RenderTexture worldTexture = point.worldTVTarget.texture as RenderTexture;
        if (worldTexture == null) return;
        // Camera hỏng (chưa xong nhiệm vụ sửa) được LoadTVPage tắt hẳn, đừng bật lại.
        var repairManager = Outbreak.CameraRepairTask.CameraRepairTaskManager.Instance;
        if (repairManager != null && repairManager.IsCameraBroken(point)) return;

        Camera cam = point.CamComponent;
        cam.targetTexture = worldTexture;
        cam.depth = 0f;
        cam.gameObject.SetActive(true);
        cam.enabled = !enableCctvOptimization;
        if (enableCctvOptimization) cam.Render();
    }

    /// <summary>
    /// Gỡ bỏ triệt để tất cả targetTexture đang tham chiếu đến camRenderTextures
    /// từ TẤT CẢ các Camera trong scene trước khi bất kỳ RenderTexture nào bị Release/Destroy.
    /// Điều này triệt tiêu 100% cảnh báo: "Releasing render texture that is set as Camera.targetTexture!"
    /// </summary>
    private void DetachAllCamerasFromRenderTextures()
    {
        if (camRenderTextures == null) return;

        // 1. Quét danh sách cameras của hệ thống camera an ninh
        if (cameras != null)
        {
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] != null && cameras[i].CamComponent != null)
                {
                    Camera cam = cameras[i].CamComponent;
                    if (cam.targetTexture != null)
                    {
                        for (int r = 0; r < camRenderTextures.Length; r++)
                        {
                            if (camRenderTextures[r] != null && cam.targetTexture == camRenderTextures[r])
                            {
                                // Nếu là WorldTV thì phục hồi lại texture riêng của WorldTV
                                if (cameras[i].IsWorldTV && cameras[i].worldTVTarget != null && cameras[i].worldTVTarget.texture is RenderTexture worldRT)
                                {
                                    cam.targetTexture = worldRT;
                                }
                                else
                                {
                                    cam.targetTexture = null;
                                }
                                break;
                            }
                        }
                    }

                    if (!cameras[i].IsWorldTV)
                    {
                        cam.enabled = false;
                        cam.gameObject.SetActive(false);
                    }
                }
            }
        }

        // 2. Quét mở rộng tất cả Camera trong scene (kể cả inactive) phòng trường hợp camera bị trỏ nhầm
        var allSceneCameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var c in allSceneCameras)
        {
            if (c != null && c.targetTexture != null)
            {
                for (int r = 0; r < camRenderTextures.Length; r++)
                {
                    if (camRenderTextures[r] != null && c.targetTexture == camRenderTextures[r])
                    {
                        c.targetTexture = null;
                        break;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Giải phóng tất cả RenderTextures để tránh memory leak và triệt tiêu warning Camera.targetTexture
    /// </summary>
    private void CleanupRenderTextures()
    {
        DetachAllCamerasFromRenderTextures();
        
        // Giờ mới giải phóng RenderTextures an toàn tuyệt đối
        if (camRenderTextures != null)
        {
            for (int i = 0; i < camRenderTextures.Length; i++)
            {
                if (camRenderTextures[i] != null)
                {
                    camRenderTextures[i].Release();
                    Destroy(camRenderTextures[i]);
                    camRenderTextures[i] = null;
                }
            }
            camRenderTextures = null;
        }
    }

    private void Start()
    {
        if (TaskMgr.Instance != null)
        {
            TaskMgr.Instance.OnTaskCompleted -= OnCameraTaskCompletedRefresh;
            TaskMgr.Instance.OnTaskCompleted += OnCameraTaskCompletedRefresh;
        }

        Outbreak.CameraRepairTask.CameraRepairTaskManager.OnCameraRepairedEvent -= HandleCameraRepairedDirect;
        Outbreak.CameraRepairTask.CameraRepairTaskManager.OnCameraRepairedEvent += HandleCameraRepairedDirect;

        // Tự động gán reference nếu quên kéo trong Inspector
        if (cctvCanvas == null || cameras == null || cameras.Length == 0)
        {
            AutoAssignAllReferences();
        }

        // 1. Tự động tìm kiếm 6 Camera nếu chưa kéo vào Inspector
        if (cameras == null || cameras.Length == 0)
        {
            var found = FindObjectsByType<SecurityCameraPoint>(FindObjectsSortMode.None);
            if (found != null && found.Length > 0)
            {
                System.Array.Sort(found, (a, b) => a.cameraIndex.CompareTo(b.cameraIndex));
                cameras = found;
                Debug.Log($"[SecurityCameraManager] Tự động tìm thấy {cameras.Length} camera trong Scene.");
            }
        }

        EnsureCameraSlimeTargets();

        // 2. Tạo RenderTextures động cho 6 camera để hiển thị lên màn hình TV
        InitializeCameraRenderTextures();

        // 3. Tự động tìm và liên kết 6 màn hình con trong TV Grid nếu chưa gán
        InitializeTVScreens();
        InitializeCameraSlimeVisuals();

        // 4. Gắn sự kiện cho các nút bấm quay về
        if (btnReturnFromSingle != null)
        {
            btnReturnFromSingle.onClick.RemoveAllListeners();
            btnReturnFromSingle.onClick.AddListener(ReturnToTVGrid);
        }

        if (btnReturnFromTV != null)
        {
            btnReturnFromTV.onClick.RemoveAllListeners();
            btnReturnFromTV.onClick.AddListener(CloseAllCameraViewsToDashboard);
        }

        // 5. Khởi tạo trạng thái ẩn ban đầu
        if (tvGridPanel != null) tvGridPanel.SetActive(false);
        if (singleViewPanel != null) singleViewPanel.SetActive(false);
        if (cctvCanvas != null) cctvCanvas.SetActive(false);

        CacheSceneFallbackCamera();

        if (textMapName != null)
        {
            var mapInfo = MapDatabase.GetMap(0);
            if (mapInfo != null)
                textMapName.text = $"SECTOR: {mapInfo.MapName.ToUpper()}";
        }
    }

    /// <summary>
    /// Callback khi có camera được sửa xong, refresh lại màn hình TV nếu đang mở
    /// </summary>
    private void OnCameraTaskCompletedRefresh(GameTask completedTask)
    {
        if (completedTask == null) return;

        // Kiểm tra xem task này có liên quan đến camera không
        if (completedTask.displayName.IndexOf("Camera", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            // Nếu đang ở chế độ TV Grid, refresh lại trang hiện tại
            if (currentViewState == CamViewState.MultiViewTV)
            {
                LoadTVPage(currentTVPage);
                Debug.Log("[SecurityCameraManager] Camera đã được sửa xong! Đã refresh màn hình TV.");
            }
        }
    }

    /// <summary>
    /// Callback trực tiếp từ CameraRepairTaskManager khi sửa xong camera hỏng
    /// </summary>
    private void HandleCameraRepairedDirect()
    {
        Debug.Log("[SecurityCameraManager] Nhận sự kiện OnCameraRepairedEvent từ CameraRepairTaskManager!");
        if (currentViewState == CamViewState.MultiViewTV)
        {
            LoadTVPage(currentTVPage);
            Debug.Log("[SecurityCameraManager] Đã làm mới CCTV TV Grid sau khi camera hỏng được sửa thành công.");
        }
    }

    private void Update()
    {
        RefreshCameraSlimeVisuals();
        if (!IsLocalPlayerDCA()) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        // Phím M: Bật/Tắt Bảng tra cứu mã Morse
        if (keyboard.mKey.wasPressedThisFrame)
        {
            ToggleMorseChart();
        }

        // XỬ LÝ PHÍM BẤM KHI ĐANG XEM CAMERA:
        if (currentViewState == CamViewState.SingleCCTV)
        {
            // Phím Q / E: Chuyển đổi giữa 6 camera khi đang xem full screen
            if (cameras != null && cameras.Length > 0)
            {
                if (keyboard.eKey.wasPressedThisFrame)
                {
                    SwitchSingleCamera((currentCamIndex + 1) % cameras.Length);
                }
                else if (keyboard.qKey.wasPressedThisFrame)
                {
                    SwitchSingleCamera((currentCamIndex - 1 + cameras.Length) % cameras.Length);
                }
            }

            // Phím C: Quay về Màn hình TV 6 camera
            if (keyboard.cKey.wasPressedThisFrame || keyboard.fKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
            {
                ReturnToTVGrid();
            }
        }
        else if (currentViewState == CamViewState.MultiViewTV)
        {
            // Phím F/C: Quay về DCA Dashboard
            if (keyboard.cKey.wasPressedThisFrame || keyboard.fKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
            {
                CloseAllCameraViewsToDashboard();
            }
            // Phím Q/E hoặc Trái/Phải: Chuyển trang (Page)
            else if (keyboard.eKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
            {
                LoadTVPage(currentTVPage + 1);
            }
            else if (keyboard.qKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
            {
                LoadTVPage(currentTVPage - 1);
            }
        }
    }

    #region Khởi tạo Render Textures & Màn Hình TV

    private int currentTVPage = 0;

    /// <summary>
    /// Tạo 6 RenderTexture động gán vào 6 RawImage trên màn hình TV.
    /// Không còn tạo 11 RenderTexture, tiết kiệm RAM và GPU!
    /// </summary>
    private void InitializeCameraRenderTextures()
    {
        if (cameras == null || cameras.Length == 0) return;

        var rootCams = GameObject.Find("SECURITY_CAMERAS");
        if (rootCams != null) rootCams.SetActive(true);

        // KHÔNG tạo camRenderTextures ở đây nữa - sẽ tạo trong LoadTVPage khi cần
        // Chỉ khởi tạo các camera components và WorldTV
        
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] == null) continue;
            Camera cam = cameras[i].CamComponent;
            if (cam == null)
            {
                cam = cameras[i].gameObject.AddComponent<Camera>();
                cameras[i].CamComponent = cam;
            }
            cam.targetDisplay = 0;
            
            if (sceneFallbackCamera != null) cam.cullingMask = sceneFallbackCamera.cullingMask;
            else if (cam.cullingMask == 0) cam.cullingMask = ~0;
            
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = cctvFarClipPlane;

            if (cameras[i].IsWorldTV)
            {
                // Camera TV 3D: tạo RenderTexture riêng, bật ngay, chiếu lên TV trong phòng
                InitializeWorldTVCamera(cameras[i], cam);
            }
            else
            {
                // Camera DCA: tắt ban đầu, chỉ bật khi DCA mở Dashboard
                cam.targetTexture = null;
                cam.enabled = false;
                cam.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Khởi tạo camera gán TV 3D trong scene.
    /// Camera này có RenderTexture riêng, luôn chạy độc lập, KHÔNG bị ảnh hưởng bởi phân trang DCA.
    /// </summary>
    private void InitializeWorldTVCamera(SecurityCameraPoint camPoint, Camera cam)
    {
        int rtWidth = enableCctvOptimization ? cctvResolution.x : 960;
        int rtHeight = enableCctvOptimization ? cctvResolution.y : 540;
        var rt = new RenderTexture(rtWidth, rtHeight, 24, RenderTextureFormat.Default);
        rt.name = $"RT_WorldTV_{camPoint.cameraCode}";
        rt.antiAliasing = 1;
        rt.useMipMap = false;
        rt.autoGenerateMips = false;
        rt.Create();

        cam.targetTexture = rt;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = cctvFarClipPlane;

        // Bật toàn bộ phân cấp cha để camera hoạt động
        Transform p = camPoint.transform;
        while (p != null)
        {
            if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);
            p = p.parent;
        }
        cam.gameObject.SetActive(true);
        cam.enabled = !enableCctvOptimization;

        // Chiếu thẳng lên RawImage của TV 3D trong phòng
        camPoint.worldTVTarget.texture = rt;
        camPoint.worldTVTarget.color = Color.white;

        // Render 1 lần ban đầu để màn hình TV có ảnh sẵn, không bị đen
        cam.Render();

        Debug.Log($"[SecurityCamera] WorldTV '{camPoint.cameraCode}' ({camPoint.roomName}) đã khởi động (FarClip: {cam.farClipPlane}m, Res: {rtWidth}x{rtHeight}, Opt: {enableCctvOptimization}).");
    }

    private void InitializeTVScreens()
    {
        if (tvScreensContainer != null && (tvCameraScreens == null || tvCameraScreens.Length == 0))
        {
            tvCameraScreens = tvScreensContainer.GetComponentsInChildren<RawImage>(true);
        }

        if (tvScreensContainer != null && (tvCameraButtons == null || tvCameraButtons.Length == 0))
        {
            tvCameraButtons = tvScreensContainer.GetComponentsInChildren<Button>(true);
        }
    }

    private void LoadTVPage(int pageIndex)
    {
        if (cameras == null || cameras.Length == 0)
        {
            Debug.LogError("[SecurityCameraManager] LoadTVPage: Không có camera nào! cameras = null hoặc Length = 0");
            return;
        }
        
        int maxScreens = tvCameraScreens != null ? tvCameraScreens.Length : 6;
        
        // QUAN TRỌNG: Luôn tạo mới RenderTextures mỗi lần LoadTVPage để tránh bị mất texture
        if (camRenderTextures == null || camRenderTextures.Length != maxScreens)
        {
            Debug.Log($"[SecurityCameraManager] LoadTVPage: Đang tạo {maxScreens} RenderTextures mới...");
            
            // Dọn dẹp sạch sẽ RenderTextures cũ và gỡ targetTexture trước khi tạo mới
            CleanupRenderTextures();
            
            // Tạo mới RenderTextures
            camRenderTextures = new RenderTexture[maxScreens];
            for (int i = 0; i < maxScreens; i++)
            {
                camRenderTextures[i] = new RenderTexture(960, 540, 24, RenderTextureFormat.Default);
                camRenderTextures[i].name = $"RT_SecurityCam_Screen_{i + 1}";
                camRenderTextures[i].antiAliasing = 1;
                camRenderTextures[i].useMipMap = false;
                camRenderTextures[i].autoGenerateMips = false;
                camRenderTextures[i].Create();
                Debug.Log($"[SecurityCameraManager] Đã tạo RenderTexture {i}: {camRenderTextures[i].name}");
            }
        }
        
        int totalPages = Mathf.CeilToInt((float)cameras.Length / maxScreens);
        
        Debug.Log($"[SecurityCameraManager] LoadTVPage {pageIndex}: Total {cameras.Length} cameras, {maxScreens} screens per page");
        
        // Loop trang nếu bấm quá tay
        if (pageIndex >= totalPages) pageIndex = 0;
        if (pageIndex < 0) pageIndex = totalPages - 1;

        currentTVPage = pageIndex;
        int startIndex = currentTVPage * maxScreens;
        ClearActiveGridCameras();

        // 1. Tắt tất cả camera trừ WorldTV để giải phóng tài nguyên
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null && cameras[i].CamComponent != null && !cameras[i].IsWorldTV)
            {
                cameras[i].CamComponent.targetTexture = null;
                cameras[i].CamComponent.enabled = false;
                cameras[i].CamComponent.gameObject.SetActive(false);
            }
            else
            {
                // Quay về từ xem đơn: camera TV sảnh phải chiếu lại lên TV
                RestoreWorldTVCamera(i);
            }
        }

        // 2. Xóa UI cũ trên tất cả màn hình trước
        for (int i = 0; i < maxScreens; i++)
        {
            if (tvCameraScreens != null && i < tvCameraScreens.Length)
            {
                tvCameraScreens[i].texture = null;
                tvCameraScreens[i].color = Color.black;
                
                TextMeshProUGUI label = tvCameraScreens[i].GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.text = "NO SIGNAL";
                
                if (tvCameraButtons != null && i < tvCameraButtons.Length)
                    tvCameraButtons[i].interactable = false;
            }
        }

        // 3. Bật và render 6 camera của trang hiện tại
        for (int i = 0; i < maxScreens; i++)
        {
            int camIdx = startIndex + i;

            // Gán camera nếu có
            if (camIdx < cameras.Length && cameras[camIdx] != null)
            {
                if (cameras[camIdx].CamComponent == null)
                {
                    Debug.LogError($"[SecurityCameraManager] Camera {camIdx} ({cameras[camIdx].gameObject.name}) không có Camera component!");
                    continue;
                }
                
                Camera cam = cameras[camIdx].CamComponent;
                string camName = cameras[camIdx].gameObject.name;
                
                // Kiểm tra trạng thái sửa camera
                bool isCameraRepaired = IsCameraRepaired(cameras[camIdx]);
                
                Debug.Log($"[SecurityCameraManager] Screen {i}: Camera {cameras[camIdx].cameraCode} ({camName}) - Repaired: {isCameraRepaired}");
                
                if (!isCameraRepaired)
                {
                    // Camera chưa được sửa -> Hiển thị MẤT TÍN HIỆU / NO SIGNAL rõ ràng trên UI
                    Debug.Log($"[SecurityCameraManager] Camera {camName} chưa được sửa -> Hiển thị [MẤT TÍN HIỆU]");

                    if (tvCameraScreens != null && i < tvCameraScreens.Length && tvCameraScreens[i] != null)
                    {
                        tvCameraScreens[i].texture = null;
                        tvCameraScreens[i].color = Color.black;

                        TextMeshProUGUI label = tvCameraScreens[i].GetComponentInChildren<TextMeshProUGUI>();
                        if (label != null)
                        {
                            label.text = $"{cameras[camIdx].cameraCode}: [MẤT TÍN HIỆU]";
                            label.color = new Color(1f, 0.25f, 0.25f, 1f); // Màu đỏ cảnh báo
                        }

                        if (tvCameraButtons != null && i < tvCameraButtons.Length && tvCameraButtons[i] != null)
                        {
                            tvCameraButtons[i].interactable = false;
                            tvCameraButtons[i].onClick.RemoveAllListeners();
                        }
                    }

                    // Tắt Camera component để không render ngầm
                    if (cam != null)
                    {
                        cam.targetTexture = null;
                        cam.enabled = false;
                    }

                    continue;
                }
                
                // Bật hierarchy cha để camera hoạt động
                Transform p = cameras[camIdx].transform;
                while (p != null)
                {
                    if (!p.gameObject.activeSelf) 
                    {
                        p.gameObject.SetActive(true);
                        Debug.Log($"[SecurityCameraManager] Activated parent: {p.name}");
                    }
                    p = p.parent;
                }
                
                // Camera TV sảnh: dùng chung RenderTexture đang chiếu lên TV, không cướp camera
                RenderTexture screenTexture = cameras[camIdx].IsWorldTV
                    ? cameras[camIdx].worldTVTarget.texture as RenderTexture
                    : null;

                // Gán RenderTexture và bật camera
                if (screenTexture == null && camRenderTextures != null && i < camRenderTextures.Length)
                    screenTexture = camRenderTextures[i];
                if (screenTexture != null)
                {
                    if (screenTexture != cam.targetTexture)
                    {
                        cam.targetTexture = screenTexture;
                        cam.targetDisplay = 0;
                        cam.gameObject.SetActive(true);
                        cam.enabled = !enableCctvOptimization;

                        // Force render ngay lập tức
                        cam.Render();
                    }

                    if (enableCctvOptimization)
                    {
                        cam.enabled = false;
                        RegisterActiveGridCamera(cam);
                    }
                    else
                    {
                        cam.enabled = true;
                    }

                    Debug.Log($"[SecurityCameraManager] Camera {cameras[camIdx].cameraCode} đã render lên Screen {i}");

                    // Gán texture lên RawImage
                    if (tvCameraScreens != null && i < tvCameraScreens.Length)
                    {
                        tvCameraScreens[i].texture = screenTexture;
                        tvCameraScreens[i].color = Color.white;
                        
                        TextMeshProUGUI label = tvCameraScreens[i].GetComponentInChildren<TextMeshProUGUI>();
                        if (label != null) 
                        {
                            label.text = $"{cameras[camIdx].cameraCode}: {cameras[camIdx].roomName.ToUpper()}";
                            label.color = Color.white;
                        }
                        
                        if (tvCameraButtons != null && i < tvCameraButtons.Length)
                        {
                            tvCameraButtons[i].interactable = true;
                            int capturedCamIdx = camIdx;
                            tvCameraButtons[i].onClick.RemoveAllListeners();
                            tvCameraButtons[i].onClick.AddListener(() => OpenSingleCCTV(capturedCamIdx));
                        }
                    }
                }
                else
                {
                    Debug.LogError($"[SecurityCameraManager] camRenderTextures[{i}] null hoặc không tồn tại! Length={camRenderTextures?.Length}");
                }
            }
        }
        
        Debug.Log($"[SecurityCameraManager] LoadTVPage {pageIndex} hoàn tất!");
    }

    /// <summary>
    /// Kiểm tra xem camera này đã được sửa chưa theo CameraRepairTaskManager
    /// </summary>
    private bool IsCameraRepaired(SecurityCameraPoint camPoint)
    {
        if (camPoint == null) return true;
        return IsCameraRepaired(camPoint.gameObject.name, camPoint);
    }

    private bool IsCameraRepaired(string cameraObjectName, SecurityCameraPoint camPoint = null)
    {
        // Tìm CameraRepairTaskManager
        var repairManager = Outbreak.CameraRepairTask.CameraRepairTaskManager.Instance;
        
        // Nếu không có repair manager hoặc chưa khởi tạo, mặc định camera hoạt động
        if (repairManager == null) 
        {
            return true;
        }

        // Nếu task đã hoàn thành, tất cả camera đều hoạt động
        if (repairManager.IsTaskCompleted)
        {
            return true;
        }

        // Kiểm tra xem camera này có phải là camera bị hỏng không qua helper thông minh
        bool isBroken = false;
        if (camPoint != null)
        {
            isBroken = repairManager.IsCameraBroken(camPoint);
        }
        else
        {
            isBroken = repairManager.IsCameraBroken(cameraObjectName);
        }

        if (isBroken)
        {
            Debug.Log($"[SecurityCameraManager] ❌ Camera {cameraObjectName} đang BỊ HỎNG (Chưa hoàn thành nhiệm vụ sửa camera) -> Hiển thị MẤT TÍN HIỆU");
        }
        else
        {
            Debug.Log($"[SecurityCameraManager] ✓ Camera {cameraObjectName} đang HOẠT ĐỘNG");
        }
        
        return !isBroken;
    }

    #endregion

    #region Chuyển đổi trạng thái (Dashboard <-> TV Grid <-> Single CCTV)

    public void OpenTVGrid()
    {
        currentViewState = CamViewState.MultiViewTV;
        FindLocalPlayerComponents();
        CacheSceneFallbackCamera();

        if (localPlayerCamera != null) localPlayerCamera.enabled = false;
        if (localPlayerActualCamera != null) localPlayerActualCamera.enabled = false;
        if (sceneFallbackCamera != null) sceneFallbackCamera.enabled = false; // Tắt cam của DCA/Player
        if (displayKeeperCamera != null) displayKeeperCamera.enabled = true;

        // Tính trang chứa camera hiện tại để load đúng trang đó
        int maxScreens = tvCameraScreens != null ? tvCameraScreens.Length : 6;
        currentTVPage = currentCamIndex / maxScreens;
        LoadTVPage(currentTVPage);

        if (cctvCanvas != null) cctvCanvas.SetActive(true);
        if (tvGridPanel != null) tvGridPanel.SetActive(true);
        if (singleViewPanel != null) singleViewPanel.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("[SecurityCameraManager] Đã mở màn hình TV. Bấm Q/E để chuyển trang.");
    }

    public void OpenSingleCCTV(int camIndex)
    {
        if (cameras == null || camIndex < 0 || camIndex >= cameras.Length) return;

        // Kiểm tra xem camera này đã được sửa chưa
        bool isCameraRepaired = IsCameraRepaired(cameras[camIndex].gameObject.name);
        if (!isCameraRepaired)
        {
            Debug.Log($"[SecurityCameraManager] Camera {cameras[camIndex].cameraCode} chưa được sửa, không thể xem chi tiết!");
            return;
        }

        currentViewState = CamViewState.SingleCCTV;
        currentCamIndex = camIndex;

        if (tvGridPanel != null) tvGridPanel.SetActive(false);
        if (singleViewPanel != null) singleViewPanel.SetActive(true);
        if (cctvCanvas != null) cctvCanvas.SetActive(true);

        FindLocalPlayerComponents();
        if (localPlayerActualCamera != null) localPlayerActualCamera.enabled = false;
        if (localPlayerCamera != null) localPlayerCamera.enabled = false;
        if (sceneFallbackCamera != null) sceneFallbackCamera.enabled = false;

        // Tắt hết camera của TV Grid
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null && cameras[i].CamComponent != null)
            {
                if (i == camIndex)
                {
                    cameras[i].CamComponent.targetTexture = null;
                    cameras[i].CamComponent.targetDisplay = 0;
                    cameras[i].CamComponent.depth = 99; // Ưu tiên render đè lên mọi camera khác
                    cameras[i].CamComponent.gameObject.SetActive(true);
                    cameras[i].CamComponent.enabled = true;
                }
                else if (cameras[i].IsWorldTV)
                {
                    RestoreWorldTVCamera(i);
                }
                else
                {
                    cameras[i].CamComponent.enabled = false;
                    cameras[i].CamComponent.gameObject.SetActive(false);
                }
            }
        }

        UpdateCameraUI(currentCamIndex);
    }

    private void SwitchSingleCamera(int newIndex)
    {
        if (cameras == null || cameras.Length == 0) return;

        int oldIndex = currentCamIndex;
        currentCamIndex = Mathf.Clamp(newIndex, 0, cameras.Length - 1);

        // Kiểm tra xem camera mới có được sửa chưa
        bool isCameraRepaired = IsCameraRepaired(cameras[currentCamIndex].gameObject.name);
        if (!isCameraRepaired)
        {
            // Nếu camera chưa được sửa, tiếp tục tìm camera tiếp theo đã được sửa
            int searchDirection = (newIndex > oldIndex) ? 1 : -1;
            int searchCount = 0;
            while (!isCameraRepaired && searchCount < cameras.Length)
            {
                currentCamIndex = (currentCamIndex + searchDirection + cameras.Length) % cameras.Length;
                isCameraRepaired = IsCameraRepaired(cameras[currentCamIndex].gameObject.name);
                searchCount++;
            }

            // Nếu không tìm thấy camera nào hoạt động, quay về TV Grid
            if (!isCameraRepaired)
            {
                Debug.Log("[SecurityCameraManager] Không có camera nào hoạt động, quay về TV Grid.");
                ReturnToTVGrid();
                return;
            }
        }

        if (oldIndex != currentCamIndex && cameras[oldIndex] != null && cameras[oldIndex].CamComponent != null)
        {
            if (cameras[oldIndex].IsWorldTV)
            {
                RestoreWorldTVCamera(oldIndex);
            }
            else
            {
                cameras[oldIndex].CamComponent.enabled = false;
                cameras[oldIndex].CamComponent.gameObject.SetActive(false);
            }
        }

        if (cameras[currentCamIndex] != null && cameras[currentCamIndex].CamComponent != null)
        {
            cameras[currentCamIndex].CamComponent.targetTexture = null;
            cameras[currentCamIndex].CamComponent.targetDisplay = 0;
            cameras[currentCamIndex].CamComponent.depth = 99; // Giữ depth cao nhất khi chuyển cam
            cameras[currentCamIndex].CamComponent.gameObject.SetActive(true);
            cameras[currentCamIndex].CamComponent.enabled = true;
        }

        UpdateCameraUI(currentCamIndex);
    }

    public void ReturnToTVGrid()
    {
        if (cameras != null && currentCamIndex >= 0 && currentCamIndex < cameras.Length && cameras[currentCamIndex] != null && cameras[currentCamIndex].CamComponent != null)
        {
            cameras[currentCamIndex].CamComponent.depth = 0;
        }
        OpenTVGrid();
    }

    /// <summary>
    /// Bước 4: Đang ở Màn hình TV, bấm [C] hoặc [F] lần nữa ➔ Thoát hẳn về DCA Dashboard
    /// </summary>
    public void CloseAllCameraViewsToDashboard()
    {
        lastCloseFrame = Time.frameCount;
        currentViewState = CamViewState.Closed;

        if (cameras != null && currentCamIndex >= 0 && currentCamIndex < cameras.Length && cameras[currentCamIndex] != null && cameras[currentCamIndex].CamComponent != null)
        {
            cameras[currentCamIndex].CamComponent.depth = 0;
        }

        // 1. Gỡ RenderTexture và tắt toàn bộ camera DCA (không tắt WorldTV)
        CleanupRenderTextures();
        ClearActiveGridCameras();
        // Camera TV sảnh vừa xem đơn (targetTexture = null) phải chiếu lại lên TV
        if (cameras != null)
            for (int i = 0; i < cameras.Length; i++)
                RestoreWorldTVCamera(i);

        // 2. Tắt toàn bộ UI Camera
        if (tvGridPanel != null) tvGridPanel.SetActive(false);
        if (singleViewPanel != null) singleViewPanel.SetActive(false);
        if (morseReferenceChartPanel != null) morseReferenceChartPanel.SetActive(false);
        if (cctvCanvas != null) cctvCanvas.SetActive(false);

        // 3. Khôi phục lại Camera người chơi
        RestorePlayerCamera();

        // 4. Mở lại DCA Dashboard
        if (OUTBREAK.DCA.DCADashboardController.Instance != null)
        {
            OUTBREAK.DCA.DCADashboardController.Instance.OpenDashboard();
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        Debug.Log("[SecurityCameraManager] Đã thoát toàn bộ Camera ➔ Quay trở lại DCA Dashboard.");
    }

    /// <summary>
    /// Khôi phục camera của người chơi và đảm bảo Display 1 luôn có camera rendering
    /// </summary>
    private void RestorePlayerCamera()
    {
        FindLocalPlayerComponents();
        CacheSceneFallbackCamera();

        bool hasActiveCamera = false;

        if (localPlayerActualCamera != null)
        {
            localPlayerActualCamera.gameObject.SetActive(true);
            localPlayerActualCamera.enabled = true;
            hasActiveCamera = true;
        }

        if (sceneFallbackCamera != null && sceneFallbackCamera != localPlayerActualCamera)
        {
            sceneFallbackCamera.gameObject.SetActive(true);
            sceneFallbackCamera.enabled = true;
            hasActiveCamera = true;
        }

        if (localPlayerCamera != null)
        {
            bool isDashboardOpen = OUTBREAK.DCA.DCADashboardController.Instance != null && OUTBREAK.DCA.DCADashboardController.Instance.IsDashboardOpen;
            localPlayerCamera.enabled = !isDashboardOpen;
        }

        // BẢO VỆ TUYỆT ĐỐI: Nếu chưa có camera nào active thì bật DisplayKeeperCamera để chống "No cameras rendering"
        if (displayKeeperCamera != null)
        {
            displayKeeperCamera.enabled = !hasActiveCamera;
        }
    }

    // Tương thích ngược với nút cũ
    public void OpenSecurityCamera()
    {
        OpenTVGrid();
    }

    public void CloseSecurityCamera()
    {
        if (currentViewState == CamViewState.SingleCCTV)
            ReturnToTVGrid();
        else
            CloseAllCameraViewsToDashboard();
    }

    #endregion

    #region Bảo vệ Display 1 (Chống lỗi 'No cameras rendering')

    /// <summary>
    /// Tạo 1 Camera ngầm chỉ xóa màn hình màu đen ở Depth cực thấp (-100) và CullingMask = 0 (không render 3D).
    /// Đảm bảo Display 1 LUÔN CÓ CAMERA RENDERING dưới mọi tình huống, triệt tiêu 100% màn hình đen lỗi.
    /// </summary>
    private void CreateDisplayKeeperCamera()
    {
        if (displayKeeperCamera == null)
        {
            // \u2500\u2500 FIX: DontDestroyOnLoad ch\u1ec9 ho\u1ea1t \u0111\u1ed9ng v\u1edbi root GameObject.
            // T\u1ea1o object \u1edf root tr\u01b0\u1edbc, g\u1ecdi DontDestroyOnLoad, sau \u0111\u00f3 m\u1edbi g\u00e1n parent. \u2500\u2500
            GameObject keeperObj = new GameObject("DCA_DisplayKeeper_Camera");
            displayKeeperCamera = keeperObj.AddComponent<Camera>();
            displayKeeperCamera.clearFlags = CameraClearFlags.SolidColor;
            displayKeeperCamera.backgroundColor = Color.black;
            displayKeeperCamera.cullingMask = 0;
            displayKeeperCamera.depth = -100;
            displayKeeperCamera.targetDisplay = 0;
            // [FIX CHÁY SÁNG] Mặc định TẮT — camera này là Base Camera thứ 2 trên Display 1.
            // Nếu để enabled=true trong gameplay, URP/HDRP sẽ chạy Post-Processing 2 lần
            // (PlayerCam + KeeperCam) → cộng dồn Bloom/Exposure → cháy sáng.
            // Chỉ bật khi đang xem CCTV (PlayerCamera đã tắt), rồi tắt lại khi trở về gameplay.
            displayKeeperCamera.enabled = false;

            DontDestroyOnLoad(keeperObj);
            keeperObj.transform.SetParent(transform);
        }
    }

    private void CacheSceneFallbackCamera()
    {
        if (sceneFallbackCamera == null)
        {
            if (Camera.main != null)
            {
                sceneFallbackCamera = Camera.main;
            }
            else
            {
                var cams = FindObjectsByType<Camera>(FindObjectsSortMode.None);
                foreach (var c in cams)
                {
                    if (c.GetComponentInParent<SecurityCameraPoint>() == null && c != displayKeeperCamera)
                    {
                        sceneFallbackCamera = c;
                        break;
                    }
                }
            }
        }
    }

    private void UpdateCameraUI(int index)
    {
        if (cameras != null && index >= 0 && index < cameras.Length && cameras[index] != null)
        {
            if (textCamName != null)
            {
                textCamName.text = $"{cameras[index].cameraCode} - {cameras[index].roomName.ToUpper()}";
            }
        }
    }

    private bool IsLocalPlayerDCA()
    {
        var net = NetWorkManager.Instance;
        if (net != null && net.runner != null && net.runner.IsRunning)
        {
            PlayerRole role = PlayerRoleRegistry.GetRole(net.runner.LocalPlayer);
            return role == PlayerRole.DCA;
        }
        return true;
    }

    private void FindLocalPlayerComponents()
    {
        if (localPlayerCamera == null)
        {
            var cams = FindObjectsByType<PlayerCamera>(FindObjectsSortMode.None);
            foreach (var cam in cams)
            {
                if (cam.HasInputAuthority)
                {
                    localPlayerCamera = cam;
                    break;
                }
            }
            if (localPlayerCamera == null && cams.Length > 0)
                localPlayerCamera = cams[0];
        }

        if (localPlayerCamera != null)
        {
            localPlayerActualCamera = localPlayerCamera.Camera;
            if (localPlayerActualCamera == null)
            {
                localPlayerActualCamera = localPlayerCamera.GetComponentInChildren<Camera>(true);
            }
        }

        if (localPlayerActualCamera == null && Camera.main != null && Camera.main != displayKeeperCamera)
        {
            localPlayerActualCamera = Camera.main;
        }

        if (localPlayerController == null)
        {
            var controllers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var ctrl in controllers)
            {
                if (ctrl.HasInputAuthority)
                {
                    localPlayerController = ctrl;
                    break;
                }
            }
            if (localPlayerController == null && controllers.Length > 0)
                localPlayerController = controllers[0];
        }
    }

    /// <summary>
    /// Bấm chuột phải vào tiêu đề Component trên Inspector -> Chọn 'Auto Assign All References'
    /// để tự động điền toàn bộ các ô kéo thả chỉ trong 1 giây!
    /// </summary>
    [ContextMenu("Auto Assign All References")]
    public void AutoAssignAllReferences()
    {
        // 1. Tìm CCTV_Canvas
        if (cctvCanvas == null)
        {
            var foundCanvas = GameObject.Find("CCTV_Canvas");
            if (foundCanvas != null) cctvCanvas = foundCanvas;
        }

        // 2. Tìm các Panel con bên trong CCTV_Canvas
        if (cctvCanvas != null)
        {
            if (tvGridPanel == null)
            {
                var t = cctvCanvas.transform.Find("TV_Grid_Panel");
                if (t != null) tvGridPanel = t.gameObject;
            }

            if (singleViewPanel == null)
            {
                var t = cctvCanvas.transform.Find("Single_View_Panel");
                if (t != null) singleViewPanel = t.gameObject;
            }

            if (tvScreensContainer == null && tvGridPanel != null)
            {
                var t = tvGridPanel.transform.Find("Screens_Container");
                if (t != null) tvScreensContainer = t;
            }

            // 3. Tìm các text và nút bên trong Single_View_Panel hoặc CCTV_Canvas
            Transform searchRoot = (singleViewPanel != null) ? singleViewPanel.transform : cctvCanvas.transform;

            if (textCamName == null)
            {
                var t = searchRoot.Find("txtCamName");
                if (t != null) textCamName = t.GetComponent<TextMeshProUGUI>();
            }

            if (textMapName == null)
            {
                var t = searchRoot.Find("txtMapName");
                if (t != null) textMapName = t.GetComponent<TextMeshProUGUI>();
            }

            if (textRecStatus == null)
            {
                var t = searchRoot.Find("txtRec");
                if (t != null) textRecStatus = t.GetComponent<TextMeshProUGUI>();
            }

            if (btnReturnFromSingle == null)
            {
                var t = searchRoot.Find("Btn_ReturnDashboard");
                if (t != null) btnReturnFromSingle = t.GetComponent<Button>();
            }

            if (btnReturnFromTV == null && tvGridPanel != null)
            {
                var t = tvGridPanel.transform.Find("Btn_ReturnDashboard");
                if (t != null) btnReturnFromTV = t.GetComponent<Button>();
            }
        }

        // 4. Tìm 6 Camera an ninh theo thứ tự CHÍNH XÁC yêu cầu
        // Mapping theo yêu cầu người dùng (Screen_01 -> CAM01 -> LAB3_CCTV_GEN_AUX.001)
        var exactOrder = new string[]
        {
            "LAB3_CCTV_GEN_AUX.001",      // Screen_01 - CAM01
            "LAB3_CCTV_MEDICAL.001",      // Screen_02 - CAM02
            "LAB3_CCTV_STORAGE.001",      // Screen_03 - CAM03
            "LAB3_CCTV_POI_ALPHA.001",    // Screen_04 - CAM04
            "LAB3_CCTV_BIOLOGY.001",      // Screen_05 - CAM05
            "LAB3_CCTV_SECRET_LAB.001"    // Screen_06 - CAM06
        };

        var orderedCameras = new System.Collections.Generic.List<SecurityCameraPoint>();
        for (int i = 0; i < exactOrder.Length; i++)
        {
            var foundCam = GameObject.Find(exactOrder[i]);
            if (foundCam != null)
            {
                var camPoint = foundCam.GetComponent<SecurityCameraPoint>();
                if (camPoint == null)
                    camPoint = foundCam.AddComponent<SecurityCameraPoint>();
                
                // Cấu hình camera index và code
                camPoint.cameraIndex = i;
                camPoint.cameraCode = $"CAM {(i + 1):D2}";
                
                // Set room name dựa vào tên camera
                if (exactOrder[i].Contains("GEN_AUX")) camPoint.roomName = "Generator Auxiliary";
                else if (exactOrder[i].Contains("MEDICAL")) camPoint.roomName = "Medical Bay";
                else if (exactOrder[i].Contains("STORAGE")) camPoint.roomName = "Storage Room";
                else if (exactOrder[i].Contains("POI_ALPHA")) camPoint.roomName = "Alpha Corridor";
                else if (exactOrder[i].Contains("BIOLOGY")) camPoint.roomName = "Biology Lab";
                else if (exactOrder[i].Contains("SECRET_LAB")) camPoint.roomName = "Secret Lab";
                
                orderedCameras.Add(camPoint);
                Debug.Log($"[SecurityCameraManager] Mapped {camPoint.cameraCode} ({camPoint.roomName}) -> {exactOrder[i]}");
            }
            else
            {
                Debug.LogWarning($"[SecurityCameraManager] Không tìm thấy camera: {exactOrder[i]}");
            }
        }

        if (orderedCameras.Count > 0)
        {
            cameras = orderedCameras.ToArray();
        }
        else
        {
            // Fallback: tìm tất cả camera trong scene
            var rootCams = GameObject.Find("SECURITY_CAMERAS");
            if (rootCams != null)
            {
                cameras = rootCams.GetComponentsInChildren<SecurityCameraPoint>(true);
            }
            else
            {
                cameras = FindObjectsByType<SecurityCameraPoint>(FindObjectsSortMode.None);
            }

            if (cameras != null && cameras.Length > 0)
            {
                System.Array.Sort(cameras, (a, b) => a.cameraIndex.CompareTo(b.cameraIndex));
            }
        }

        InitializeTVScreens();

        Debug.Log($"[SecurityCameraManager] Đã tự động gán toàn bộ tham chiếu (Auto Assign All References) thành công 100%! Tìm thấy {cameras?.Length ?? 0} camera.");
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    #endregion

    #region MG4 Morse Reference Chart Toggle (Phím M)

    /// <summary>
    /// Bật/Tắt bảng tra cứu mã Morse (0 - 9) cho DCA khi đang xem Camera an ninh.
    /// </summary>
    public void ToggleMorseChart()
    {
        if (morseReferenceChartPanel == null && cctvCanvas != null)
        {
            morseReferenceChartPanel = CreateProceduralMorseChart();
        }

        if (morseReferenceChartPanel != null)
        {
            bool willActive = !morseReferenceChartPanel.activeSelf;
            morseReferenceChartPanel.SetActive(willActive);
            Debug.Log($"[SecurityCameraManager] Bảng tra Morse: {(willActive ? "HIỆN [M]" : "ẨN [M]")}");
        }
    }

    private GameObject CreateProceduralMorseChart()
    {
        if (cctvCanvas == null) return null;

        GameObject panelObj = new GameObject("Panel_MorseReferenceChart");
        panelObj.transform.SetParent(cctvCanvas.transform, false);

        var rect = panelObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(25f, 0f);
        rect.sizeDelta = new Vector2(340f, 420f);

        var bg = panelObj.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.08f, 0.12f, 0.94f); // Tối bán trong suốt

        // Outline
        var outline = panelObj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0.8f, 0.9f, 0.8f);
        outline.effectDistance = new Vector2(2f, -2f);

        // Header Title
        GameObject titleObj = new GameObject("Txt_Title");
        titleObj.transform.SetParent(panelObj.transform, false);
        var titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -12f);
        titleRect.sizeDelta = new Vector2(0f, 40f);

        var titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
        titleTmp.text = "BẢNG TRA CỨU MÃ MORSE\n<size=12><color=#94A3B8>(Phím [M] để Ẩn/Hiện)</color></size>";
        titleTmp.fontSize = 16;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = new Color(0f, 0.95f, 1f);

        // Morse Content
        GameObject contentObj = new GameObject("Txt_MorseList");
        contentObj.transform.SetParent(panelObj.transform, false);
        var contentRect = contentObj.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 0f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 0.5f);
        contentRect.offsetMin = new Vector2(20f, 20f);
        contentRect.offsetMax = new Vector2(-20f, -60f);

        var contentTmp = contentObj.AddComponent<TextMeshProUGUI>();
        contentTmp.text =
            "<color=#FBBF24><b>0</b></color> :  - - - - -\n" +
            "<color=#FBBF24><b>1</b></color> :  • - - - -\n" +
            "<color=#FBBF24><b>2</b></color> :  • • - - -\n" +
            "<color=#FBBF24><b>3</b></color> :  • • • - -\n" +
            "<color=#FBBF24><b>4</b></color> :  • • • • -\n" +
            "<color=#FBBF24><b>5</b></color> :  • • • • •\n" +
            "<color=#FBBF24><b>6</b></color> :  - • • • •\n" +
            "<color=#FBBF24><b>7</b></color> :  - - • • •\n" +
            "<color=#FBBF24><b>8</b></color> :  - - - • •\n" +
            "<color=#FBBF24><b>9</b></color> :  - - - - •\n\n" +
            "<size=12><color=#CBD5E1>• Ngắn (0.3s) | - Dài (0.9s)\nNghỉ giữa số: 1.5s</color></size>";
        contentTmp.fontSize = 16;
        contentTmp.lineSpacing = 18f;
        contentTmp.alignment = TextAlignmentOptions.TopLeft;
        contentTmp.color = Color.white;

        return panelObj;
    }

    #endregion
}
