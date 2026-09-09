using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;
using OUTBREAK.Core;   // Enum PlayerRole (DCA, Survivor, Infected)
using OUTBREAK.Game;   // PlayerRoleRegistry quản lý Role phân bổ
using OUTBREAK.Lobby;  // MapDatabase, MapInfo (Sáng rõ 100%)

public class SecurityCameraManager : MonoBehaviour
{
    public static SecurityCameraManager Instance { get; private set; }

    [Header("Cameras Setup")]
    [SerializeField] private SecurityCameraPoint[] cameras;
    private int currentCamIndex = 0;

    [Header("UI References")]
    [SerializeField] private GameObject cctvCanvas;
    [SerializeField] private TextMeshProUGUI textCamName;
    [SerializeField] private TextMeshProUGUI textMapName;
    [SerializeField] private TextMeshProUGUI textRecStatus;
    [Tooltip("Nút [C] Quay về Dashboard trên CCTV Canvas")]
    [SerializeField] private UnityEngine.UI.Button btnReturnDashboard;

    [Header("State")]
    public bool isViewingCamera = false;

    private PlayerCamera localPlayerCamera;
    private Camera localPlayerActualCamera;
    private Camera sceneFallbackCamera; // Camera dự phòng chống lỗi 'No cameras rendering'
    private PlayerController localPlayerController;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        // 1. Tự động tìm kiếm nếu chưa kéo thả danh sách camera vào Inspector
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

        // Đảm bảo các camera an ninh xuất ra đúng Display 1
        if (cameras != null)
        {
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] != null && cameras[i].CamComponent != null)
                {
                    cameras[i].CamComponent.targetDisplay = 0; // Display 1
                    cameras[i].CamComponent.gameObject.SetActive(false);
                }
            }
        }

        // 2. Gắn sự kiện cho nút Quay về Dashboard trên CCTV Canvas
        if (btnReturnDashboard != null)
        {
            btnReturnDashboard.onClick.RemoveAllListeners();
            btnReturnDashboard.onClick.AddListener(CloseSecurityCamera);
        }

        if (cctvCanvas != null)
            cctvCanvas.SetActive(false);

        // Lưu camera chính hiện tại làm fallback dự phòng
        CacheSceneFallbackCamera();

        // Sử dụng OUTBREAK.Lobby để hiển thị tên map
        if (textMapName != null)
        {
            var mapInfo = MapDatabase.GetMap(0);
            if (mapInfo != null)
                textMapName.text = $"SECTOR: {mapInfo.MapName.ToUpper()}";
        }
    }

    private void Update()
    {
        // Chỉ người chơi mang Role DCA mới có quyền truy cập hệ thống camera
        if (!IsLocalPlayerDCA()) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        // Khi đang soi camera:
        if (isViewingCamera)
        {
            // 1. Bấm Q và E để đổi góc nhìn camera
            if (cameras != null && cameras.Length > 0)
            {
                if (keyboard.eKey.wasPressedThisFrame)
                {
                    SwitchCamera((currentCamIndex + 1) % cameras.Length);
                }
                else if (keyboard.qKey.wasPressedThisFrame)
                {
                    SwitchCamera((currentCamIndex - 1 + cameras.Length) % cameras.Length);
                }
            }

            // 2. Bấm phím C (hoặc F, Escape) để quay về Dashboard ngay lập tức
            if (keyboard.cKey.wasPressedThisFrame || keyboard.fKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
            {
                CloseSecurityCamera();
            }
        }
    }

    /// <summary>
    /// Mở chế độ xem CCTV từ Dashboard.
    /// Có cơ chế phòng chống triệt để lỗi "Display 1 No cameras rendering".
    /// </summary>
    public void OpenSecurityCamera()
    {
        if (cameras == null || cameras.Length == 0)
        {
            Debug.LogWarning("[SecurityCameraManager] Chưa có Camera nào được thiết lập trong Scene!");
            return;
        }

        FindLocalPlayerComponents();
        CacheSceneFallbackCamera();

        // Kiểm tra xem camera an ninh mục tiêu có sẵn sàng không trước khi tắt camera người chơi
        currentCamIndex = Mathf.Clamp(currentCamIndex, 0, cameras.Length - 1);
        Camera targetCctvCam = (cameras[currentCamIndex] != null) ? cameras[currentCamIndex].CamComponent : null;

        if (targetCctvCam == null)
        {
            Debug.LogError($"[SecurityCameraManager] Camera tại index {currentCamIndex} bị thiếu Component Camera! Hủy thao tác để tránh lỗi No cameras rendering.");
            return;
        }

        isViewingCamera = true;

        // 1. Bật camera an ninh lên TRƯỚC
        targetCctvCam.gameObject.SetActive(true);
        targetCctvCam.enabled = true;
        targetCctvCam.targetDisplay = 0; // Display 1

        // 2. Tắt camera người chơi SAU KHI camera an ninh đã chạy an toàn
        if (localPlayerCamera != null) localPlayerCamera.enabled = false;
        if (localPlayerActualCamera != null) localPlayerActualCamera.enabled = false;
        if (sceneFallbackCamera != null && sceneFallbackCamera != targetCctvCam) sceneFallbackCamera.enabled = false;

        // 3. Bật Canvas CCTV
        if (cctvCanvas != null) cctvCanvas.SetActive(true);

        // Cập nhật thông tin UI
        UpdateCameraUI(currentCamIndex);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    /// <summary>
    /// Đóng camera an ninh và quay về Dashboard.
    /// Đảm bảo luôn bật lại Camera người chơi/Fallback TRƯỚC KHI tắt camera an ninh.
    /// </summary>
    public void CloseSecurityCamera()
    {
        if (!isViewingCamera) return;

        isViewingCamera = false;

        // 1. TÌM VÀ BẬT LẠI CAMERA NGƯỜI CHƠI / SCENE TRƯỚC TIÊN (Chống lỗi No cameras rendering)
        FindLocalPlayerComponents();
        bool restoredAnyCam = false;

        if (localPlayerActualCamera != null)
        {
            localPlayerActualCamera.enabled = true;
            localPlayerActualCamera.gameObject.SetActive(true);
            restoredAnyCam = true;
        }
        if (localPlayerCamera != null)
        {
            localPlayerCamera.enabled = true;
            restoredAnyCam = true;
        }

        // Nếu không có camera người chơi (ví dụ đang test scene lẻ trong Editor), bật Scene Fallback Camera
        if (!restoredAnyCam)
        {
            if (sceneFallbackCamera == null) CacheSceneFallbackCamera();
            if (sceneFallbackCamera != null)
            {
                sceneFallbackCamera.enabled = true;
                sceneFallbackCamera.gameObject.SetActive(true);
                restoredAnyCam = true;
            }
            else
            {
                // Tìm bất kỳ camera nào còn lại trong scene để cứu màn hình không bị đen
                var anyCam = FindAnyObjectByType<Camera>(FindObjectsInactive.Include);
                if (anyCam != null)
                {
                    anyCam.gameObject.SetActive(true);
                    anyCam.enabled = true;
                    restoredAnyCam = true;
                }
            }
        }

        // 2. TẮT CAMERA AN NINH SAU KHI ĐÃ CÓ CAMERA KHÁC HOẠT ĐỘNG
        if (cameras != null && currentCamIndex >= 0 && currentCamIndex < cameras.Length && cameras[currentCamIndex] != null)
        {
            if (cameras[currentCamIndex].CamComponent != null)
                cameras[currentCamIndex].CamComponent.gameObject.SetActive(false);
        }

        // 3. Ẩn Canvas CCTV
        if (cctvCanvas != null) cctvCanvas.SetActive(false);

        // 4. QUAY VỀ DASHBOARD: Mở lại Panel Dashboard và giữ chuột tự do
        if (OUTBREAK.DCA.DCADashboardController.Instance != null)
        {
            OUTBREAK.DCA.DCADashboardController.Instance.OpenDashboard();
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        Debug.Log("[SecurityCameraManager] Đã thoát Camera an ninh ➔ Quay về Dashboard thành công.");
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
                    // Tránh lấy nhầm camera của SecurityCameraPoint
                    if (c.GetComponentInParent<SecurityCameraPoint>() == null)
                    {
                        sceneFallbackCamera = c;
                        break;
                    }
                }
            }
        }
    }

    public void ToggleSecurityCamera()
    {
        if (isViewingCamera)
        {
            CloseSecurityCamera();
        }
        else
        {
            OpenSecurityCamera();
        }
    }

    private void SwitchCamera(int newIndex)
    {
        if (cameras == null || cameras.Length == 0) return;

        int oldIndex = currentCamIndex;
        currentCamIndex = Mathf.Clamp(newIndex, 0, cameras.Length - 1);

        Camera targetCam = (cameras[currentCamIndex] != null) ? cameras[currentCamIndex].CamComponent : null;
        if (targetCam == null)
        {
            Debug.LogWarning($"[SecurityCameraManager] Không thể chuyển tới Cam #{currentCamIndex} vì thiếu Component Camera!");
            return;
        }

        // Bật camera mới lên trước
        targetCam.gameObject.SetActive(true);
        targetCam.enabled = true;
        targetCam.targetDisplay = 0;

        // Tắt camera cũ nếu khác camera mới
        if (oldIndex != currentCamIndex && cameras[oldIndex] != null && cameras[oldIndex].CamComponent != null)
        {
            cameras[oldIndex].CamComponent.gameObject.SetActive(false);
        }

        UpdateCameraUI(currentCamIndex);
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
        // Cho phép test tự do khi chạy Play trực tiếp trong Scene Editor (không qua Lobby)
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
}
