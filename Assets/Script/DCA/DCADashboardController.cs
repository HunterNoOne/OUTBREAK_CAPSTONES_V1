using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using OUTBREAK.Core;
using OUTBREAK.Game;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Quản lý DCA Tactical Dashboard Canvas (Duy nhất 1 Panel chính).
    /// Bấm phím 'F' để Bật / Tắt Dashboard.
    /// Tích hợp Camera An Ninh, Mini Map điều khiển Cửa/Điện, và Xem Trạng Thái Máy Móc.
    /// </summary>
    public class DCADashboardController : MonoBehaviour
    {
        public static DCADashboardController Instance { get; private set; }

        [Header("Canvas & Single Panel Setup (BẮT BUỘC CHỈ 1 PANEL)")]
        [Tooltip("Panel DUY NHẤT chứa toàn bộ giao diện DCA Dashboard")]
        [SerializeField] private GameObject singleDashboardPanel;

        [Header("Top / Tab Navigation Buttons")]
        [SerializeField] private Button btnSecurityCamera;
        [SerializeField] private Button btnMiniMap;
        [SerializeField] private Button btnGeneratorStatus;
        [SerializeField] private Button btnCloseDashboard;

        [Header("Sub-Views (Nằm bên trong Single Panel, không tạo thêm Panel ngoài)")]
        [SerializeField] private GameObject viewMiniMap;
        [SerializeField] private GameObject viewGeneratorStatus;

        [Header("General UI Status")]
        [SerializeField] private TextMeshProUGUI textRoleBadge;
        [SerializeField] private TextMeshProUGUI textGlobalCooldown;
        [SerializeField] private TextMeshProUGUI textAlertMessage;

        [Header("Anti-Spam & Balance Settings (STT 15)")]
        [SerializeField] private float globalActionCooldown = 3.0f; // Thời gian chống spam click liên tục giữa các lệnh
        private float currentGlobalCooldown = 0f;

        [Header("State")]
        public bool IsDashboardOpen => singleDashboardPanel != null && singleDashboardPanel.activeSelf;

        private PlayerCamera localPlayerCamera;
        private Camera localPlayerActualCamera;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            // Ban đầu ẩn Dashboard Panel
            EnsureDashboardPanelReference();
            if (singleDashboardPanel != null)
            {
                singleDashboardPanel.SetActive(false);
            }

            // Thiết lập sự kiện cho các nút bấm
            if (btnSecurityCamera != null)
                btnSecurityCamera.onClick.AddListener(OnBtnSecurityCameraClicked);

            if (btnMiniMap != null)
                btnMiniMap.onClick.AddListener(OnBtnMiniMapClicked);

            if (btnGeneratorStatus != null)
                btnGeneratorStatus.onClick.AddListener(OnBtnGeneratorStatusClicked);

            if (btnCloseDashboard != null)
                btnCloseDashboard.onClick.AddListener(CloseDashboard);

            if (textRoleBadge != null)
                textRoleBadge.text = "ROLE: DCA OPERATOR";

            // Mặc định hiển thị tab MiniMap khi mở dashboard
            ShowView(true);
        }

        private void EnsureDashboardPanelReference()
        {
            if (singleDashboardPanel == null)
            {
                var p = transform.Find("DCA_Dashboard_Canvas/Main_Dashboard_Panel");
                if (p != null) singleDashboardPanel = p.gameObject;
                if (singleDashboardPanel == null)
                {
                    var found = GameObject.Find("Main_Dashboard_Panel");
                    if (found != null) singleDashboardPanel = found;
                }
            }
        }

        private void Update()
        {
            // 1. Kiểm tra quyền hạn Role DCA
            if (!IsLocalPlayerDCA()) return;

            // 2. Cập nhật Cooldown chống spam
            if (currentGlobalCooldown > 0f)
            {
                currentGlobalCooldown -= Time.deltaTime;
                if (textGlobalCooldown != null)
                {
                    textGlobalCooldown.text = $"SYSTEM COOLDOWN: {currentGlobalCooldown:F1}s";
                    textGlobalCooldown.gameObject.SetActive(true);
                }
            }
            else
            {
                if (textGlobalCooldown != null && textGlobalCooldown.gameObject.activeSelf)
                {
                    textGlobalCooldown.gameObject.SetActive(false);
                }
            }

            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            // 3. Phím C: Bật / Tắt Dashboard
            if (keyboard.cKey.wasPressedThisFrame)
            {
                // Nếu đang soi camera an ninh thì nhường quyền xử lý cho SecurityCameraManager
                if (SecurityCameraManager.Instance != null && SecurityCameraManager.Instance.isViewingCamera)
                {
                    return;
                }

                ToggleDashboard();
            }
        }

        public void ToggleDashboard()
        {
            if (IsDashboardOpen)
            {
                CloseDashboard();
            }
            else
            {
                OpenDashboard();
            }
        }

        public void OpenDashboard()
        {
            EnsureDashboardPanelReference();
            if (singleDashboardPanel == null) return;

            FindLocalPlayerComponents();

            // Mở Panel
            singleDashboardPanel.SetActive(true);

            // Đảm bảo Camera thế giới vẫn đang render nền cho Dashboard
            if (localPlayerActualCamera != null)
            {
                localPlayerActualCamera.gameObject.SetActive(true);
                localPlayerActualCamera.enabled = true;
            }
            else if (Camera.main != null)
            {
                Camera.main.gameObject.SetActive(true);
                Camera.main.enabled = true;
            }

            // Mở khóa chuột để DCA thao tác UI
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // Vô hiệu hóa xoay camera người chơi khi đang mở bảng điều khiển
            if (localPlayerCamera != null) localPlayerCamera.enabled = false;

            Debug.Log("[DCADashboard] Đã mở DCA Tactical Dashboard (Phím C).");
        }

        public void CloseDashboard()
        {
            EnsureDashboardPanelReference();
            if (singleDashboardPanel != null)
            {
                singleDashboardPanel.SetActive(false);
            }

            // Khóa lại con trỏ chuột và bật lại camera nhân vật
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            FindLocalPlayerComponents();

            // Đảm bảo bật lại cả Camera component và PlayerCamera script
            if (localPlayerActualCamera != null)
            {
                localPlayerActualCamera.gameObject.SetActive(true);
                localPlayerActualCamera.enabled = true;
            }
            else if (Camera.main != null)
            {
                Camera.main.gameObject.SetActive(true);
                Camera.main.enabled = true;
            }

            if (localPlayerCamera != null) localPlayerCamera.enabled = true;

            Debug.Log("[DCADashboard] Đã đóng DCA Tactical Dashboard.");
        }

        public void ShowPanel(bool show)
        {
            if (singleDashboardPanel != null)
            {
                singleDashboardPanel.SetActive(show);
            }
        }

        #region Navigation Buttons

        private void OnBtnSecurityCameraClicked()
        {
            if (SecurityCameraManager.Instance != null)
            {
                // Tạm ẩn Dashboard Panel khi chuyển sang màn hình Camera an ninh
                if (singleDashboardPanel != null) singleDashboardPanel.SetActive(false);
                SecurityCameraManager.Instance.OpenSecurityCamera();
            }
            else
            {
                ShowAlert("Không tìm thấy SecurityCameraManager trong Scene!");
            }
        }

        private void OnBtnMiniMapClicked()
        {
            ShowView(isMiniMap: true);
        }

        private void OnBtnGeneratorStatusClicked()
        {
            ShowView(isMiniMap: false);
        }

        private void ShowView(bool isMiniMap)
        {
            if (viewMiniMap != null) viewMiniMap.SetActive(isMiniMap);
            if (viewGeneratorStatus != null) viewGeneratorStatus.SetActive(!isMiniMap);
        }

        #endregion

        #region Authority & Anti-Spam (STT 13, 15)

        public bool TryPerformDCAAction(string actionName)
        {
            if (!IsLocalPlayerDCA())
            {
                ShowAlert("BẠN KHÔNG PHẢI LÀ DCA! HÀNH ĐỘNG BỊ TỪ CHỐI.");
                return false;
            }

            if (currentGlobalCooldown > 0f)
            {
                ShowAlert($"HỆ THỐNG ĐANG HỒI CHIÊU! Chờ {currentGlobalCooldown:F1}s.");
                return false;
            }

            currentGlobalCooldown = globalActionCooldown;
            ShowAlert($"Thực hiện: {actionName} thành công.");
            return true;
        }

        public void ShowAlert(string msg)
        {
            if (textAlertMessage != null)
            {
                textAlertMessage.text = msg;
                CancelInvoke(nameof(ClearAlert));
                Invoke(nameof(ClearAlert), 3f);
            }
            Debug.Log($"[DCADashboard Alert] {msg}");
        }

        private void ClearAlert()
        {
            if (textAlertMessage != null) textAlertMessage.text = "";
        }

        public bool IsLocalPlayerDCA()
        {
            var net = NetWorkManager.Instance;
            if (net != null && net.runner != null && net.runner.IsRunning)
            {
                PlayerRole role = PlayerRoleRegistry.GetRole(net.runner.LocalPlayer);
                return role == PlayerRole.DCA;
            }
            // Cho phép test trong Unity Editor khi chạy Play trực tiếp không qua Lobby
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

            if (localPlayerCamera != null && (localPlayerActualCamera == null || !localPlayerActualCamera))
            {
                localPlayerActualCamera = localPlayerCamera.Camera;
                if (localPlayerActualCamera == null)
                {
                    localPlayerActualCamera = localPlayerCamera.GetComponentInChildren<Camera>(true);
                }
            }

            if ((localPlayerActualCamera == null || !localPlayerActualCamera) && Camera.main != null)
            {
                localPlayerActualCamera = Camera.main;
            }
        }

        #endregion
    }
}
