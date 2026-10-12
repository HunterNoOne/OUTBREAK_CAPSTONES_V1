using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using OUTBREAK.Core;
using OUTBREAK.Game;
using Outbreak.Infected;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Quản lý DCA Tactical Dashboard Canvas (Duy nhất 1 Panel chính).
    /// Bấm phím 'F' để Bật / Tắt Dashboard.
    /// Tích hợp Camera An Ninh, Mini Map điều khiển Cửa/Điện, và Xem Trạng Thái Máy Móc.
    /// Bổ sung GDD 6.0: Bio-Radar 40m & Radar Vật Phẩm (Nhiên liệu/Than).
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

        [Header("GDD 6.0: Bio-Radar 40m & Fuel Radar")]
        [Tooltip("Nút bấm kích hoạt Bio-Radar trên Dashboard")]
        [SerializeField] private Button btnBioRadar;
        [Tooltip("Nút chuyển đổi tâm quét giữa Máy Phát và Phòng DCA")]
        [SerializeField] private Button btnToggleRadarCenter;
        [Tooltip("Text hiển thị tâm quét hiện tại (MÁY PHÁT / PHÒNG DCA)")]
        [SerializeField] private TextMeshProUGUI textRadarCenterMode;
        [Tooltip("Text hiển thị thời gian hồi chiêu Bio-Radar")]
        [SerializeField] private TextMeshProUGUI textBioRadarCooldown;
        [Tooltip("Nút quét và ping vị trí Than (Nhiên liệu) cho đội")]
        [SerializeField] private Button btnItemRadar;

        [Header("Bio-Radar Settings")]
        [SerializeField] private float bioRadarRadius = 40f;
        [SerializeField] private float bioRadarCooldown = 25f;
        [SerializeField] private float bioRadarPingDuration = 3f;
        [SerializeField] private float dcaRoomRadius = 15f;

        [Header("Map References (Tự tìm nếu để trống)")]
        [SerializeField] private Transform dcaRoomTransform;
        [SerializeField] private Transform generatorTransform;
        [SerializeField] private DCAMiniMapController dcaMiniMapController;

        public enum BioRadarCenterMode
        {
            DCARoom,
            Generator
        }

        private BioRadarCenterMode currentRadarCenter = BioRadarCenterMode.DCARoom;
        private float currentBioRadarCooldown = 0f;

        [Header("Sub-Views (Nằm bên trong Single Panel, không tạo thêm Panel ngoài)")]
        [SerializeField] private GameObject viewMiniMap;
        [SerializeField] private GameObject viewGeneratorStatus;
        [Tooltip("Màn hình Radar (View_Radar) trong DCA Dashboard")]
        [SerializeField] private GameObject viewRadar;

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

            // Gán sự kiện Bio-Radar và Fuel Radar (GDD 6.0)
            if (btnBioRadar != null)
                btnBioRadar.onClick.AddListener(OnBtnBioRadarClicked);

            if (btnToggleRadarCenter != null)
                btnToggleRadarCenter.onClick.AddListener(ToggleBioRadarCenter);

            if (btnItemRadar != null)
                btnItemRadar.onClick.AddListener(OnBtnItemRadarClicked);

            UpdateRadarCenterUI();

            if (textRoleBadge != null)
                textRoleBadge.text = "ROLE: DCA OPERATOR";

            // Mặc định hiển thị tab MiniMap khi mở dashboard
            ShowView(true);
        }

        private void Update()
        {
            // 1. Kiểm tra quyền hạn Role DCA
            if (!IsLocalPlayerDCA()) return;

            // 2. Cập nhật Cooldown chống spam chung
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

            // Cập nhật hồi chiêu Bio-Radar (25s)
            if (currentBioRadarCooldown > 0f)
            {
                currentBioRadarCooldown -= Time.deltaTime;
                if (textBioRadarCooldown != null)
                {
                    textBioRadarCooldown.text = $"BIO-RADAR: {currentBioRadarCooldown:F0}s";
                }
                if (btnBioRadar != null)
                {
                    btnBioRadar.interactable = false;
                }
            }
            else
            {
                if (btnBioRadar != null)
                {
                    btnBioRadar.interactable = true;
                }
                if (textBioRadarCooldown != null)
                {
                    textBioRadarCooldown.text = "BIO-RADAR: SẴN SÀNG";
                }
            }

            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            // 3. Phím C: Bật / Tắt Dashboard
            if (keyboard.cKey.wasPressedThisFrame)
            {
                // Nếu đang soi camera an ninh hoặc vừa đóng camera trong frame này thì không toggle dashboard
                if (SecurityCameraManager.Instance != null)
                {
                    if (SecurityCameraManager.Instance.isViewingCamera)
                    {
                        SecurityCameraManager.Instance.CloseSecurityCamera();
                        return;
                    }
                    if (SecurityCameraManager.Instance.JustClosedCameraThisFrame)
                    {
                        return;
                    }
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
            if (singleDashboardPanel == null) return;

            FindLocalPlayerComponents();

            // Mở Panel
            singleDashboardPanel.SetActive(true);

            // Mở khóa chuột để DCA thao tác UI
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // Vô hiệu hóa xoay camera người chơi khi đang mở bảng điều khiển
            if (localPlayerCamera != null) localPlayerCamera.enabled = false;

            // Đảm bảo camera thực tế của người chơi vẫn hoạt động để render background
            if (localPlayerActualCamera != null)
            {
                localPlayerActualCamera.gameObject.SetActive(true);
                localPlayerActualCamera.enabled = true;
            }

            Debug.Log("[DCADashboard] Đã mở DCA Tactical Dashboard (Phím C).");
        }

        public void CloseDashboard()
        {
            if (singleDashboardPanel == null) return;

            FindLocalPlayerComponents();

            singleDashboardPanel.SetActive(false);

            // Khóa lại con trỏ chuột và bật lại camera nhân vật
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (localPlayerCamera != null) localPlayerCamera.enabled = true;
            if (localPlayerActualCamera != null)
            {
                localPlayerActualCamera.gameObject.SetActive(true);
                localPlayerActualCamera.enabled = true;
            }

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
            ShowSubView(SubViewType.MiniMap);
        }

        private void OnBtnGeneratorStatusClicked()
        {
            ShowSubView(SubViewType.GeneratorStatus);
        }

        public void ShowRadarView()
        {
            ShowSubView(SubViewType.Radar);
        }

        public enum SubViewType
        {
            MiniMap,
            GeneratorStatus,
            Radar
        }

        public void ShowSubView(SubViewType viewType)
        {
            if (viewMiniMap != null) viewMiniMap.SetActive(viewType == SubViewType.MiniMap);
            if (viewGeneratorStatus != null) viewGeneratorStatus.SetActive(viewType == SubViewType.GeneratorStatus);
            if (viewRadar != null) viewRadar.SetActive(viewType == SubViewType.Radar);
        }

        private void ShowView(bool isMiniMap)
        {
            ShowSubView(isMiniMap ? SubViewType.MiniMap : SubViewType.GeneratorStatus);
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

            if (localPlayerCamera != null)
            {
                localPlayerActualCamera = localPlayerCamera.Camera;
                if (localPlayerActualCamera == null)
                    localPlayerActualCamera = localPlayerCamera.GetComponentInChildren<Camera>(true);
            }
            if (localPlayerActualCamera == null && Camera.main != null)
            {
                localPlayerActualCamera = Camera.main;
            }
        }

        #endregion

        #region Bio-Radar 40m & Fuel Radar Logic (GDD 6.0)

        /// <summary>
        /// Chuyển đổi tâm quét giữa Phòng DCA và Máy Phát Điện.
        /// </summary>
        public void ToggleBioRadarCenter()
        {
            currentRadarCenter = currentRadarCenter == BioRadarCenterMode.DCARoom
                ? BioRadarCenterMode.Generator
                : BioRadarCenterMode.DCARoom;
            UpdateRadarCenterUI();
        }

        private void UpdateRadarCenterUI()
        {
            string centerText = currentRadarCenter == BioRadarCenterMode.Generator ? "TÂM: MÁY PHÁT" : "TÂM: PHÒNG DCA";
            if (textRadarCenterMode != null)
            {
                textRadarCenterMode.text = centerText;
            }
        }

        /// <summary>
        /// Kiểm tra xem DCA có đang đứng bên trong phòng DCA hay không.
        /// Đặc tả: "Không có DCA trong phòng thì tính năng không hoạt động".
        /// </summary>
        public bool IsDCAInRoom()
        {
            Vector3 roomPos = GetDCARoomPosition();
            FindLocalPlayerComponents();
            Vector3 dcaPos = localPlayerCamera != null ? localPlayerCamera.transform.position : transform.position;

            Vector2 dcaPos2D = new Vector2(dcaPos.x, dcaPos.z);
            Vector2 roomPos2D = new Vector2(roomPos.x, roomPos.z);

            return Vector2.Distance(dcaPos2D, roomPos2D) <= dcaRoomRadius;
        }

        public Vector3 GetDCARoomPosition()
        {
            if (dcaRoomTransform != null) return dcaRoomTransform.position;

            var spawnPoints = FindObjectsByType<RoleSpawnPoint>(FindObjectsSortMode.None);
            foreach (var sp in spawnPoints)
            {
                if (sp.TargetRole == PlayerRole.DCA)
                    return sp.Position;
            }

            GameObject roomObj = GameObject.Find("SpawnPoint_DCA") ?? GameObject.Find("DCA_Room") ?? GameObject.Find("Room_DCA");
            if (roomObj != null) return roomObj.transform.position;

            return new Vector3(0f, 1.2f, 40f);
        }

        public Vector3 GetGeneratorPosition()
        {
            if (generatorTransform != null) return generatorTransform.position;

            var fuelGen = FindFirstObjectByType<Outbreak.Interaction.FuelGeneratorInteractable>();
            if (fuelGen != null) return fuelGen.transform.position;

            var puzzleGen = FindFirstObjectByType<Outbreak.Interaction.GeneratorPuzzle.GeneratorPuzzleInteractable>();
            if (puzzleGen != null) return puzzleGen.transform.position;

            GameObject genObj = GameObject.Find("FuelGenerator") ?? GameObject.Find("Generator") ?? GameObject.Find("Generator_Main");
            if (genObj != null) return genObj.transform.position;

            return Vector3.zero;
        }

        public Vector3 GetCurrentScanCenterPosition()
        {
            return currentRadarCenter == BioRadarCenterMode.Generator
                ? GetGeneratorPosition()
                : GetDCARoomPosition();
        }

        /// <summary>
        /// Kích hoạt Bio-Radar 40m quanh tâm đã chọn (Máy phát hoặc Phòng DCA).
        /// Hồi chiêu 25s, hiện chấm đỏ 3s trên minimap DCA.
        /// Phản đòn Infected: Đi chậm (slow walk) thì không bị phát hiện.
        /// </summary>
        public void OnBtnBioRadarClicked()
        {
            if (!IsLocalPlayerDCA())
            {
                ShowAlert("BẠN KHÔNG PHẢI LÀ DCA! HÀNH ĐỘNG BỊ TỪ CHỐI.");
                return;
            }

            if (currentBioRadarCooldown > 0f)
            {
                ShowAlert($"BIO-RADAR ĐANG HỒI CHIÊU! Chờ {currentBioRadarCooldown:F1}s.");
                return;
            }

            // Kiểm tra điều kiện bắt buộc: Không có DCA trong phòng thì tính năng không hoạt động
            if (!IsDCAInRoom())
            {
                ShowAlert("KHÔNG CÓ DCA TRONG PHÒNG! Tính năng Bio-Radar bị vô hiệu hóa.");
                return;
            }

            currentBioRadarCooldown = bioRadarCooldown;

            if (viewRadar != null)
            {
                ShowRadarView();
            }

            Vector3 centerPos = GetCurrentScanCenterPosition();
            string centerName = currentRadarCenter == BioRadarCenterMode.Generator ? "Máy Phát Điện" : "Phòng DCA";
            Debug.Log($"[Bio-Radar] Bắt đầu quét 40m quanh {centerName} tại {centerPos}");

            List<Vector3> detectedInfectedPositions = new List<Vector3>();

            // Quét qua các InfectedController
            var infectedList = FindObjectsByType<InfectedController>(FindObjectsSortMode.None);
            foreach (var inf in infectedList)
            {
                if (inf == null || !inf.gameObject.activeInHierarchy) continue;

                Vector3 infPos = inf.transform.position;
                Vector2 center2D = new Vector2(centerPos.x, centerPos.z);
                Vector2 inf2D = new Vector2(infPos.x, infPos.z);
                float dist = Vector2.Distance(center2D, inf2D);

                if (dist > bioRadarRadius) continue;

                // Phản đòn: Đi chậm (slow walk) thì không bị phát hiện
                bool isSlowWalking = inf.IsSlowWalking;
                if (!isSlowWalking)
                {
                    var stamina = inf.GetComponent<PlayerStamina>();
                    if (stamina != null && stamina.State == MovementState.SlowWalking)
                        isSlowWalking = true;
                }

                if (isSlowWalking)
                {
                    Debug.Log($"[Bio-Radar] Infected {inf.name} đang đi chậm (Slow Walk) -> Không bị phát hiện!");
                    continue;
                }

                detectedInfectedPositions.Add(infPos);
            }

            // Quét qua PlayerState có Role là Infected
            var playerStates = FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
            foreach (var ps in playerStates)
            {
                if (ps == null || !ps.gameObject.activeInHierarchy) continue;
                if (ps.CurrentRole != PlayerRole.Infected) continue;
                if (ps.GetComponent<InfectedController>() != null) continue; // Tránh trùng

                Vector3 infPos = ps.transform.position;
                Vector2 center2D = new Vector2(centerPos.x, centerPos.z);
                Vector2 inf2D = new Vector2(infPos.x, infPos.z);
                float dist = Vector2.Distance(center2D, inf2D);

                if (dist > bioRadarRadius) continue;

                if (ps.IsSlowWalking)
                {
                    Debug.Log($"[Bio-Radar] Infected {ps.name} đang đi chậm -> Không bị phát hiện!");
                    continue;
                }

                detectedInfectedPositions.Add(infPos);
            }

            // Phản hồi kết quả
            if (detectedInfectedPositions.Count > 0)
            {
                ShowAlert($"BIO-RADAR CẢNH BÁO: Phát hiện {detectedInfectedPositions.Count} Infected quanh {centerName}!");
            }
            else
            {
                ShowAlert($"BIO-RADAR HOÀN TẤT: Vùng 40m quanh {centerName} an toàn (không có Infected chạy nhanh).");
            }

            // Gửi vị trí hiển thị chấm đỏ lên Minimap DCA trong 3 giây
            if (dcaMiniMapController == null)
            {
                dcaMiniMapController = GetComponentInChildren<DCAMiniMapController>(true);
            }
            if (dcaMiniMapController != null && dcaMiniMapController.gameObject.activeInHierarchy)
            {
                dcaMiniMapController.ShowInfectedDots(detectedInfectedPositions, bioRadarPingDuration);
            }
        }

        /// <summary>
        /// Kích hoạt Radar Vật Phẩm dành cho DCA: Ping vị trí Than (Nhiên Liệu) cho đội.
        /// </summary>
        public void OnBtnItemRadarClicked()
        {
            if (!IsLocalPlayerDCA())
            {
                ShowAlert("BẠN KHÔNG PHẢI LÀ DCA! HÀNH ĐỘNG BỊ TỪ CHỐI.");
                return;
            }

            if (viewRadar != null)
            {
                ShowRadarView();
            }

            var scanner = OUTBREAK.UI.ItemRadarScanner.Instance;
            if (scanner == null)
            {
                scanner = FindFirstObjectByType<OUTBREAK.UI.ItemRadarScanner>();
            }

            if (scanner != null)
            {
                scanner.SetupForDCA(pingFuelOnly: false);
                scanner.SetRadarActive(true);

                int count = scanner.PingFuelPositions(out _);
                string msg = $"[DCA RADAR] Đã ping {count} vị trí Nhiên Liệu (Than) cho đội!";
                ShowAlert(msg);
                Outbreak.UI.ItemToastNotificationUI.ShowNotification(msg);
            }
            else
            {
                ShowAlert("Không tìm thấy hệ thống ItemRadarScanner trong Scene!");
            }
        }

        #endregion
    }
}
