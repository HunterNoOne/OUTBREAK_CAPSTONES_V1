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

    [Header("State")]
    public bool isViewingCamera = false;

    private PlayerCamera localPlayerCamera;
    private Camera localPlayerActualCamera;
    private PlayerController localPlayerController;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        // Tự động tìm kiếm nếu chưa kéo thả danh sách camera vào Inspector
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

        // Tắt toàn bộ camera an ninh ban đầu
        if (cameras != null)
        {
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] != null && cameras[i].CamComponent != null)
                    cameras[i].CamComponent.gameObject.SetActive(false);
            }
        }

        if (cctvCanvas != null)
            cctvCanvas.SetActive(false);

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
        // 1. Chỉ người chơi mang Role DCA mới có quyền truy cập hệ thống camera
        if (!IsLocalPlayerDCA()) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        // 2. Phím C: Bật / Tắt giao diện CCTV
        if (keyboard.cKey.wasPressedThisFrame)
        {
            ToggleSecurityCamera();
        }

        // 3. Khi đang soi camera: Bấm Q và E để đổi góc nhìn
        if (isViewingCamera && cameras != null && cameras.Length > 0)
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
    }

    public void ToggleSecurityCamera()
    {
        if (cameras == null || cameras.Length == 0)
        {
            Debug.LogWarning("[SecurityCameraManager] Chưa có Camera nào được thiết lập trong Scene!");
            return;
        }

        isViewingCamera = !isViewingCamera;
        FindLocalPlayerComponents();

        if (isViewingCamera)
        {
            // Tắt camera người chơi, bật Canvas CCTV
            if (localPlayerCamera != null) localPlayerCamera.enabled = false;
            if (localPlayerActualCamera != null) localPlayerActualCamera.enabled = false;
            if (cctvCanvas != null) cctvCanvas.SetActive(true);

            // Bật góc camera an ninh hiện tại
            SwitchCamera(currentCamIndex);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            // Tắt camera an ninh hiện tại an toàn tuyệt đối
            if (cameras != null && currentCamIndex >= 0 && currentCamIndex < cameras.Length && cameras[currentCamIndex] != null)
            {
                if (cameras[currentCamIndex].CamComponent != null)
                    cameras[currentCamIndex].CamComponent.gameObject.SetActive(false);
            }

            // Ẩn Canvas CCTV, bật lại camera người chơi
            if (cctvCanvas != null) cctvCanvas.SetActive(false);
            if (localPlayerCamera != null) localPlayerCamera.enabled = true;
            if (localPlayerActualCamera != null) localPlayerActualCamera.enabled = true;

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void SwitchCamera(int newIndex)
    {
        if (cameras == null || cameras.Length == 0) return;

        // Tắt camera cũ an toàn
        if (currentCamIndex >= 0 && currentCamIndex < cameras.Length && cameras[currentCamIndex] != null)
        {
            if (cameras[currentCamIndex].CamComponent != null)
                cameras[currentCamIndex].CamComponent.gameObject.SetActive(false);
        }

        // Chuyển sang camera mới
        currentCamIndex = Mathf.Clamp(newIndex, 0, cameras.Length - 1);
        if (cameras[currentCamIndex] != null)
        {
            if (cameras[currentCamIndex].CamComponent != null)
            {
                cameras[currentCamIndex].CamComponent.gameObject.SetActive(true);
            }

            if (textCamName != null)
            {
                textCamName.text = $"{cameras[currentCamIndex].cameraCode} - {cameras[currentCamIndex].roomName.ToUpper()}";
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
