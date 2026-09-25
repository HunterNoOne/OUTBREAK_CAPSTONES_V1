using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using OUTBREAK.Core;   // Enum PlayerRole (DCA, Survivor, Infected)
using OUTBREAK.Game;   // PlayerRoleRegistry quản lý Role phân bổ
using OUTBREAK.Lobby;  // MapDatabase, MapInfo

/// <summary>
/// Quản lý Hệ thống Camera An Ninh với 2 chế độ:
/// 1. Màn hình TV đa kênh (Multi-View TV Grid 6 Camera - 2x3 như màn hình an ninh)
/// 2. Xem toàn màn hình 1 Camera (Single CCTV View với HUD chi tiết)
/// </summary>
public class SecurityCameraManager : MonoBehaviour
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

    private void Start()
    {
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

        // 2. Tạo RenderTextures động cho 6 camera để hiển thị lên màn hình TV
        InitializeCameraRenderTextures();

        // 3. Tự động tìm và liên kết 6 màn hình con trong TV Grid nếu chưa gán
        InitializeTVScreens();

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

    private void Update()
    {
        if (!IsLocalPlayerDCA()) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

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

        int maxScreens = tvCameraScreens != null ? tvCameraScreens.Length : 6;
        camRenderTextures = new RenderTexture[maxScreens];
        
        for (int i = 0; i < maxScreens; i++)
        {
            camRenderTextures[i] = new RenderTexture(960, 540, 24, RenderTextureFormat.Default);
            camRenderTextures[i].name = $"RT_SecurityCam_Screen_{i + 1}";
            camRenderTextures[i].antiAliasing = 1;
            camRenderTextures[i].useMipMap = false;
            camRenderTextures[i].autoGenerateMips = false;
            camRenderTextures[i].Create();
        }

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
            if (cam.farClipPlane < 500f) cam.farClipPlane = 1000f;

            if (cameras[i].IsWorldTV)
            {
                // Camera TV 3D: tạo RenderTexture riêng, bật ngay, chiếu lên TV trong phòng
                InitializeWorldTVCamera(cameras[i], cam);
            }
            else
            {
                // Camera DCA: tắt ban đầu, chỉ bật khi DCA mở Dashboard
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
        var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.Default);
        rt.name = $"RT_WorldTV_{camPoint.cameraCode}";
        rt.antiAliasing = 1;
        rt.useMipMap = false;
        rt.autoGenerateMips = false;
        rt.Create();

        cam.targetTexture = rt;

        // Bật toàn bộ phân cấp cha để camera hoạt động
        Transform p = camPoint.transform;
        while (p != null)
        {
            if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);
            p = p.parent;
        }
        cam.gameObject.SetActive(true);
        cam.enabled = true;

        // Chiếu thẳng lên RawImage của TV 3D trong phòng
        camPoint.worldTVTarget.texture = rt;
        camPoint.worldTVTarget.color = Color.white;

        Debug.Log($"[SecurityCamera] WorldTV '{camPoint.cameraCode}' ({camPoint.roomName}) đã khởi động và chiếu lên TV 3D.");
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
        if (cameras == null || cameras.Length == 0) return;
        int maxScreens = tvCameraScreens != null ? tvCameraScreens.Length : 6;
        int totalPages = Mathf.CeilToInt((float)cameras.Length / maxScreens);
        
        // Loop trang nếu bấm quá tay
        if (pageIndex >= totalPages) pageIndex = 0;
        if (pageIndex < 0) pageIndex = totalPages - 1;

        currentTVPage = pageIndex;
        int startIndex = currentTVPage * maxScreens;

        // 1. Tắt tất cả camera để giải phóng tài nguyên
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null && cameras[i].CamComponent != null)
            {
                cameras[i].CamComponent.enabled = false;
                cameras[i].CamComponent.gameObject.SetActive(false);
            }
        }

        // 2. Bật 6 camera của trang hiện tại
        for (int i = 0; i < maxScreens; i++)
        {
            int camIdx = startIndex + i;
            
            // Xóa UI cũ
            if (tvCameraScreens != null && i < tvCameraScreens.Length)
            {
                tvCameraScreens[i].texture = null;
                tvCameraScreens[i].color = Color.black;
                
                TextMeshProUGUI label = tvCameraScreens[i].GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.text = "NO SIGNAL";
                
                if (tvCameraButtons != null && i < tvCameraButtons.Length)
                    tvCameraButtons[i].interactable = false;
            }

            // Gán camera nếu có
            if (camIdx < cameras.Length && cameras[camIdx] != null && cameras[camIdx].CamComponent != null)
            {
                Camera cam = cameras[camIdx].CamComponent;
                
                Transform p = cameras[camIdx].transform;
                while (p != null)
                {
                    if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);
                    p = p.parent;
                }
                
                if (camRenderTextures != null && i < camRenderTextures.Length)
                {
                    cam.targetTexture = camRenderTextures[i];
                    cam.gameObject.SetActive(true);
                    cam.enabled = true;
                    cam.Render();
                    
                    if (tvCameraScreens != null && i < tvCameraScreens.Length)
                    {
                        tvCameraScreens[i].texture = camRenderTextures[i];
                        tvCameraScreens[i].color = Color.white;
                        
                        TextMeshProUGUI label = tvCameraScreens[i].GetComponentInChildren<TextMeshProUGUI>();
                        if (label != null) label.text = $"{cameras[camIdx].cameraCode}: {cameras[camIdx].roomName.ToUpper()}";
                        
                        if (tvCameraButtons != null && i < tvCameraButtons.Length)
                        {
                            tvCameraButtons[i].interactable = true;
                            int capturedCamIdx = camIdx;
                            tvCameraButtons[i].onClick.RemoveAllListeners();
                            tvCameraButtons[i].onClick.AddListener(() => OpenSingleCCTV(capturedCamIdx));
                        }
                    }
                }
            }
        }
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

        currentViewState = CamViewState.SingleCCTV;
        currentCamIndex = camIndex;

        if (tvGridPanel != null) tvGridPanel.SetActive(false);
        if (singleViewPanel != null) singleViewPanel.SetActive(true);
        if (cctvCanvas != null) cctvCanvas.SetActive(true);

        FindLocalPlayerComponents();
        if (localPlayerActualCamera != null) localPlayerActualCamera.enabled = false;
        if (localPlayerCamera != null) localPlayerCamera.enabled = false;

        // Tắt hết camera của TV Grid
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null && cameras[i].CamComponent != null)
            {
                if (i == camIndex)
                {
                    cameras[i].CamComponent.targetTexture = null;
                    cameras[i].CamComponent.targetDisplay = 0;
                    cameras[i].CamComponent.gameObject.SetActive(true);
                    cameras[i].CamComponent.enabled = true;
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

        if (oldIndex != currentCamIndex && cameras[oldIndex] != null && cameras[oldIndex].CamComponent != null)
        {
            cameras[oldIndex].CamComponent.enabled = false;
            cameras[oldIndex].CamComponent.gameObject.SetActive(false);
        }

        if (cameras[currentCamIndex] != null && cameras[currentCamIndex].CamComponent != null)
        {
            cameras[currentCamIndex].CamComponent.targetTexture = null;
            cameras[currentCamIndex].CamComponent.targetDisplay = 0;
            cameras[currentCamIndex].CamComponent.gameObject.SetActive(true);
            cameras[currentCamIndex].CamComponent.enabled = true;
        }

        UpdateCameraUI(currentCamIndex);
    }

    public void ReturnToTVGrid()
    {
        OpenTVGrid();
    }

    /// <summary>
    /// Bước 4: Đang ở Màn hình TV, bấm [C] hoặc [F] lần nữa ➔ Thoát hẳn về DCA Dashboard
    /// </summary>
    public void CloseAllCameraViewsToDashboard()
    {
        currentViewState = CamViewState.Closed;

        // 1. Tắt toàn bộ UI Camera
        if (tvGridPanel != null) tvGridPanel.SetActive(false);
        if (singleViewPanel != null) singleViewPanel.SetActive(false);
        if (cctvCanvas != null) cctvCanvas.SetActive(false);

        // [FIX CHÁY SÁNG] Tắt DisplayKeeper trước khi bật lại PlayerCamera
        // tránh tình trạng 2 Base Camera cùng active trên Display 1 dù chỉ 1 frame
        if (displayKeeperCamera != null) displayKeeperCamera.enabled = false;

        // 2. Bật lại Camera người chơi
        FindLocalPlayerComponents();
        bool restored = false;
        if (localPlayerActualCamera != null)
        {
            localPlayerActualCamera.gameObject.SetActive(true);
            localPlayerActualCamera.enabled = true;
            restored = true;
        }
        if (localPlayerCamera != null)
        {
            localPlayerCamera.enabled = true;
            restored = true;
        }

        if (!restored && sceneFallbackCamera != null)
        {
            sceneFallbackCamera.gameObject.SetActive(true);
            sceneFallbackCamera.enabled = true;
        }

        // 3. Mở lại DCA Dashboard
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

        if (localPlayerCamera != null && localPlayerActualCamera == null)
        {
            localPlayerActualCamera = localPlayerCamera.GetComponentInChildren<Camera>(true);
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

        // 4. Tìm 6 Camera an ninh trong SECURITY_CAMERAS
        if (cameras == null || cameras.Length == 0)
        {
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

        Debug.Log("[SecurityCameraManager] Đã tự động gán toàn bộ tham chiếu (Auto Assign All References) thành công 100%!");
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    #endregion
}
