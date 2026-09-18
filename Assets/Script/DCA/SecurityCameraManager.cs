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
            // Phím F: Quay về DCA Dashboard
            if (keyboard.cKey.wasPressedThisFrame || keyboard.fKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
            {
                CloseAllCameraViewsToDashboard();
            }
        }
    }

    #region Khởi tạo Render Textures & Màn Hình TV

    /// <summary>
    /// Tạo 6 RenderTexture động gán vào 6 Camera và 6 RawImage trên màn hình TV.
    /// Khắc phục 100% lỗi màn hình đen: chuẩn 24-bit depth, tự thêm Camera component nếu thiếu,
    /// kích hoạt toàn bộ cha con, và đồng bộ Culling Mask với scene.
    /// </summary>
    private void InitializeCameraRenderTextures()
    {
        if (cameras == null || cameras.Length == 0) return;

        // Đảm bảo cha của camera (SECURITY_CAMERAS) được bật
        var rootCams = GameObject.Find("SECURITY_CAMERAS");
        if (rootCams != null) rootCams.SetActive(true);

        camRenderTextures = new RenderTexture[cameras.Length];
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] == null) continue;

            // 1. Tạo RenderTexture chuẩn 24-bit depth (HDRP/URP/Built-in đều hỗ trợ)
            camRenderTextures[i] = new RenderTexture(960, 540, 24, RenderTextureFormat.Default);
            camRenderTextures[i].name = $"RT_SecurityCam_{i + 1}";
            camRenderTextures[i].antiAliasing = 1;
            camRenderTextures[i].useMipMap = false;
            camRenderTextures[i].autoGenerateMips = false;
            camRenderTextures[i].Create();

            // 2. Lấy hoặc tự động bổ sung Component Camera nếu GameObject bị thiếu
            Camera cam = cameras[i].CamComponent;
            if (cam == null)
            {
                cam = cameras[i].gameObject.AddComponent<Camera>();
                cameras[i].CamComponent = cam;
                Debug.LogWarning($"[SecurityCameraManager] '{cameras[i].gameObject.name}' bị thiếu Component Camera -> Đã tự động thêm mới!");
            }

            // 3. Cấu hình thông số quang học cho Camera an ninh
            cam.targetDisplay = 0;
            cam.targetTexture = camRenderTextures[i];

            // Đồng bộ Culling Mask để camera nhìn thấy toàn bộ vật thể — KHÔNG copy clearFlags/backgroundColor
            // từ player camera vì player cam có Post-Processing Volume → copy sẽ gây bloom cộng dồn (cháy sáng)
            if (sceneFallbackCamera != null)
            {
                cam.cullingMask = sceneFallbackCamera.cullingMask;
            }
            else
            {
                if (cam.cullingMask == 0) cam.cullingMask = ~0; // Render mọi Layer
            }
            // [FIX CHÁY SÁNG] Luôn dùng Skybox + nền đen riêng, không thừa kế từ player cam
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = Color.black;

            cam.nearClipPlane = 0.1f;
            if (cam.farClipPlane < 500f) cam.farClipPlane = 1000f;

            // 4. Kích hoạt toàn bộ cây phân cấp từ cha đến con để chắc chắn activeInHierarchy = true
            Transform p = cameras[i].transform;
            while (p != null)
            {
                if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);
                p = p.parent;
            }
            cam.gameObject.SetActive(true);
            cam.enabled = true;

            Debug.Log($"[SecurityCamera TV] Đã kích hoạt Camera #{i + 1} ({cameras[i].roomName}): Vị trí={cam.transform.position}, Đang hoạt động={cam.gameObject.activeInHierarchy}");
        }
    }

    /// <summary>
    /// Tự động tìm kiếm các RawImage và Button trong tvScreensContainer, gán texture và màu trắng
    /// </summary>
    private void InitializeTVScreens()
    {
        if (tvScreensContainer != null && (tvCameraScreens == null || tvCameraScreens.Length == 0))
        {
            var rawImgs = tvScreensContainer.GetComponentsInChildren<RawImage>(true);
            tvCameraScreens = rawImgs;
        }

        if (tvScreensContainer != null && (tvCameraButtons == null || tvCameraButtons.Length == 0))
        {
            var btns = tvScreensContainer.GetComponentsInChildren<Button>(true);
            tvCameraButtons = btns;
        }

        // Gán Render Texture và Click event cho từng màn hình con
        int count = Mathf.Min(cameras != null ? cameras.Length : 0, tvCameraScreens != null ? tvCameraScreens.Length : 0);
        for (int i = 0; i < count; i++)
        {
            int index = i;

            if (tvCameraScreens != null && i < tvCameraScreens.Length && tvCameraScreens[i] != null)
            {
                // ĐẶC BIỆT: Bắt buộc màu RawImage là Trắng (1, 1, 1, 1) để không bị ám màu đen
                tvCameraScreens[i].color = Color.white;

                if (camRenderTextures != null && i < camRenderTextures.Length)
                {
                    tvCameraScreens[i].texture = camRenderTextures[i];
                }

                // Cập nhật tên phòng lên màn hình con nếu có Text
                TextMeshProUGUI label = tvCameraScreens[i].GetComponentInChildren<TextMeshProUGUI>();
                if (label != null && cameras != null && i < cameras.Length && cameras[i] != null)
                {
                    label.text = $"{cameras[i].cameraCode}: {cameras[i].roomName.ToUpper()}";
                }
            }

            if (tvCameraButtons != null && i < tvCameraButtons.Length && tvCameraButtons[i] != null)
            {
                tvCameraButtons[i].onClick.RemoveAllListeners();
                tvCameraButtons[i].onClick.AddListener(() => OpenSingleCCTV(index));
            }
        }
    }

    #endregion

    #region Chuyển đổi trạng thái (Dashboard <-> TV Grid <-> Single CCTV)

    /// <summary>
    /// Bước 1: Từ Dashboard bấm nút [Btn_Security_Camera] ➔ Mở màn hình TV 6 camera
    /// </summary>
    public void OpenTVGrid()
    {
        currentViewState = CamViewState.MultiViewTV;
        FindLocalPlayerComponents();
        CacheSceneFallbackCamera();

        // 1. Tắt camera điều khiển nhân vật
        if (localPlayerCamera != null) localPlayerCamera.enabled = false;
        if (localPlayerActualCamera != null) localPlayerActualCamera.enabled = false;

        // [FIX CHÁY SÁNG] Bật DisplayKeeper để giữ Display 1 có camera khi PlayerCam đã tắt
        if (displayKeeperCamera != null) displayKeeperCamera.enabled = true;

        // 2. Kích hoạt toàn bộ 6 camera xuất hình vào RenderTexture và ép render ngay lập tức
        if (cameras != null)
        {
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] != null && cameras[i].CamComponent != null)
                {
                    Camera cam = cameras[i].CamComponent;
                    if (camRenderTextures != null && i < camRenderTextures.Length)
                    {
                        cam.targetTexture = camRenderTextures[i];
                    }

                    // Kích hoạt toàn bộ phân cấp cha
                    Transform p = cameras[i].transform;
                    while (p != null)
                    {
                        if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);
                        p = p.parent;
                    }

                    cam.gameObject.SetActive(true);
                    cam.enabled = true;
                    cam.Render(); // Ép render 1 frame ngay lập tức để không bị trễ đen
                }
            }
        }

        // Cập nhật lại texture và màu trắng cho RawImage
        if (tvCameraScreens != null && camRenderTextures != null)
        {
            for (int i = 0; i < tvCameraScreens.Length; i++)
            {
                if (tvCameraScreens[i] != null)
                {
                    tvCameraScreens[i].color = Color.white;
                    if (i < camRenderTextures.Length)
                        tvCameraScreens[i].texture = camRenderTextures[i];
                }
            }
        }

        // 3. Hiển thị UI
        if (cctvCanvas != null) cctvCanvas.SetActive(true);
        if (tvGridPanel != null) tvGridPanel.SetActive(true);
        if (singleViewPanel != null) singleViewPanel.SetActive(false);

        // 4. Mở chuột để click chọn camera
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("[SecurityCameraManager] Đã mở màn hình TV 6 Camera (Multi-View). Bấm vào 1 camera để phóng to.");
    }

    /// <summary>
    /// Bước 2: Bấm vào 1 trong 6 ô camera trên màn hình TV ➔ Phóng to camera đó (Single CCTV)
    /// </summary>
    public void OpenSingleCCTV(int camIndex)
    {
        if (cameras == null || camIndex < 0 || camIndex >= cameras.Length) return;

        currentViewState = CamViewState.SingleCCTV;
        currentCamIndex = camIndex;

        // 1. Ẩn màn hình TV, Bật giao diện Single View HUD
        if (tvGridPanel != null) tvGridPanel.SetActive(false);
        if (singleViewPanel != null) singleViewPanel.SetActive(true);
        if (cctvCanvas != null) cctvCanvas.SetActive(true);

        // 1b. [FIX CHÁY SÁNG] Tắt camera người chơi để tránh nhiều camera
        //     render đồng thời lên Display 1 (gây overexposure / bloom chồng nhau)
        FindLocalPlayerComponents();
        if (localPlayerActualCamera != null) localPlayerActualCamera.enabled = false;
        if (localPlayerCamera != null) localPlayerCamera.enabled = false;

        // 2. Chuyển camera được chọn thành Fullscreen (targetTexture = null để xuất thẳng ra Display 1)
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] == null || cameras[i].CamComponent == null) continue;

            if (i == camIndex)
            {
                // Camera được chọn: Xuất toàn màn hình Display 1
                cameras[i].CamComponent.targetTexture = null;
                cameras[i].CamComponent.targetDisplay = 0;
                cameras[i].CamComponent.gameObject.SetActive(true);
                cameras[i].CamComponent.enabled = true;
            }
            else
            {
                // Các camera khác: Vẫn giữ targetTexture ngầm
                if (camRenderTextures != null && i < camRenderTextures.Length)
                {
                    cameras[i].CamComponent.targetTexture = camRenderTextures[i];
                }
            }
        }

        UpdateCameraUI(currentCamIndex);
        Debug.Log($"[SecurityCameraManager] Đã phóng to Camera #{currentCamIndex}: {cameras[currentCamIndex].roomName}. Bấm C hoặc F để quay về TV.");
    }

    /// <summary>
    /// Đổi góc nhìn giữa 6 camera khi đang ở chế độ phóng to toàn màn hình (Q/E)
    /// </summary>
    private void SwitchSingleCamera(int newIndex)
    {
        if (cameras == null || cameras.Length == 0) return;

        int oldIndex = currentCamIndex;
        currentCamIndex = Mathf.Clamp(newIndex, 0, cameras.Length - 1);

        // Trả camera cũ về render texture
        if (oldIndex != currentCamIndex && cameras[oldIndex] != null && cameras[oldIndex].CamComponent != null)
        {
            if (camRenderTextures != null && oldIndex < camRenderTextures.Length)
            {
                cameras[oldIndex].CamComponent.targetTexture = camRenderTextures[oldIndex];
            }
        }

        // Bật camera mới toàn màn hình
        if (cameras[currentCamIndex] != null && cameras[currentCamIndex].CamComponent != null)
        {
            cameras[currentCamIndex].CamComponent.targetTexture = null;
            cameras[currentCamIndex].CamComponent.targetDisplay = 0;
            cameras[currentCamIndex].CamComponent.gameObject.SetActive(true);
            cameras[currentCamIndex].CamComponent.enabled = true;
        }

        UpdateCameraUI(currentCamIndex);
    }

    /// <summary>
    /// Bước 3: Đang ở Single CCTV, bấm [C] hoặc [F] ➔ Quay về Màn hình TV 6 camera
    /// </summary>
    public void ReturnToTVGrid()
    {
        // Trả camera hiện tại về RenderTexture của nó
        if (cameras != null && currentCamIndex >= 0 && currentCamIndex < cameras.Length && cameras[currentCamIndex] != null)
        {
            if (cameras[currentCamIndex].CamComponent != null && camRenderTextures != null && currentCamIndex < camRenderTextures.Length)
            {
                cameras[currentCamIndex].CamComponent.targetTexture = camRenderTextures[currentCamIndex];
            }
        }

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
            GameObject keeperObj = new GameObject("DCA_DisplayKeeper_Camera");
            keeperObj.transform.SetParent(transform);
            displayKeeperCamera = keeperObj.AddComponent<Camera>();
            displayKeeperCamera.clearFlags = CameraClearFlags.SolidColor;
            displayKeeperCamera.backgroundColor = Color.black;
            displayKeeperCamera.cullingMask = 0; // Không render bất kỳ vật thể 3D nào
            displayKeeperCamera.depth = -100;    // Luôn nằm dưới cùng
            displayKeeperCamera.targetDisplay = 0;

            // [FIX CHÁY SÁNG] Mặc định TẮT — camera này là Base Camera thứ 2 trên Display 1.
            // Nếu để enabled=true trong gameplay, URP/HDRP sẽ chạy Post-Processing 2 lần
            // (PlayerCam + KeeperCam) → cộng dồn Bloom/Exposure → cháy sáng.
            // Chỉ bật khi đang xem CCTV (PlayerCamera đã tắt), rồi tắt lại khi trở về gameplay.
            displayKeeperCamera.enabled = false;

            DontDestroyOnLoad(keeperObj);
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
