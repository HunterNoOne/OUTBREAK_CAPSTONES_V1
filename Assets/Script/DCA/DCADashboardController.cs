using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using OUTBREAK.Core;
using OUTBREAK.Game;
using Outbreak.Infected;
using OUTBREAK.UI;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Quản lý DCA Tactical Dashboard Canvas (Duy nhất 1 Panel chính).
    /// Bấm phím 'C' để Bật / Tắt Dashboard.
    /// Tích hợp Camera An Ninh, Mini Map điều khiển Cửa/Điện, Xem Trạng Thái Máy Móc, và Bio-Radar 40m.
    /// </summary>
    public class DCADashboardController : MonoBehaviour
    {
        public static DCADashboardController Instance { get; private set; }

        public enum DashboardView
        {
            MiniMap,
            GeneratorStatus,
            Radar
        }

        [Header("Canvas & Single Panel Setup (BẮT BUỘC CHỈ 1 PANEL)")]
        [Tooltip("Panel DUY NHẤT chứa toàn bộ giao diện DCA Dashboard")]
        [SerializeField] private GameObject singleDashboardPanel;

        [Header("Top / Tab Navigation Buttons")]
        [SerializeField] private Button btnSecurityCamera;
        [SerializeField] private Button btnMiniMap;
        [SerializeField] private Button btnGeneratorStatus;
        [SerializeField] private Button btnCloseDashboard;

        [Header("Bio-Radar 40m Navigation & Cooldown")]
        [Tooltip("Nút chuyển sang View_Radar và kích hoạt Bio-Radar trên Dashboard")]
        [SerializeField] private Button btnBioRadar;
        [Tooltip("Text hiển thị thời gian hồi chiêu Bio-Radar")]
        [SerializeField] private TextMeshProUGUI textBioRadarCooldown;

        [Header("Bio-Radar Settings")]
        [SerializeField] private float bioRadarRadius = 40f;
        [SerializeField] private float bioRadarCooldown = 25f;
        [SerializeField] private float bioRadarPingDuration = 3f;
        [SerializeField] private float dcaRoomRadius = 15f;

        [Header("Map References (Tự tìm nếu để trống)")]
        [SerializeField] private Transform dcaRoomTransform;
        [SerializeField] private Transform generatorTransform;
        [SerializeField] private DCAMiniMapController dcaMiniMapController;

        private float currentBioRadarCooldown = 0f;

        [Header("Sub-Views (Nằm bên trong Single Panel, không tạo thêm Panel ngoài)")]
        [SerializeField] private GameObject viewMiniMap;
        [SerializeField] private GameObject viewGeneratorStatus;
        [SerializeField] private GameObject viewRadar;

        private DashboardView currentView = DashboardView.MiniMap;

        [Header("General UI Status")]
        [SerializeField] private TextMeshProUGUI textRoleBadge;
        [SerializeField] private TextMeshProUGUI textGlobalCooldown;
        [SerializeField] private TextMeshProUGUI textAlertMessage;

        [Header("Anti-Spam & Balance Settings (STT 15)")]
        [SerializeField] private float globalActionCooldown = 3.0f;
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
            AutoAssignReferences();

            // Ban đầu ẩn Dashboard Panel
            if (singleDashboardPanel != null)
            {
                singleDashboardPanel.SetActive(false);
            }

            // Thiết lập sự kiện cho các nút bấm
            if (btnSecurityCamera != null)
            {
                btnSecurityCamera.onClick.RemoveListener(OnBtnSecurityCameraClicked);
                btnSecurityCamera.onClick.AddListener(OnBtnSecurityCameraClicked);
                btnSecurityCamera.onClick.AddListener(PlayBeep);
            }

            if (btnMiniMap != null)
            {
                btnMiniMap.onClick.RemoveListener(OnBtnMiniMapClicked);
                btnMiniMap.onClick.AddListener(OnBtnMiniMapClicked);
                btnMiniMap.onClick.AddListener(PlayBeep);
            }

            if (btnGeneratorStatus != null)
            {
                btnGeneratorStatus.onClick.RemoveListener(OnBtnGeneratorStatusClicked);
                btnGeneratorStatus.onClick.AddListener(OnBtnGeneratorStatusClicked);
                btnGeneratorStatus.onClick.AddListener(PlayBeep);
            }

            if (btnCloseDashboard != null)
            {
                btnCloseDashboard.onClick.RemoveListener(CloseDashboard);
                btnCloseDashboard.onClick.AddListener(CloseDashboard);
                btnCloseDashboard.onClick.AddListener(PlayBeep);
            }

            if (btnBioRadar != null)
            {
                btnBioRadar.onClick.RemoveListener(OnBtnBioRadarClicked);
                btnBioRadar.onClick.AddListener(OnBtnBioRadarClicked);
                btnBioRadar.onClick.AddListener(PlayBeep);
            }

            if (textRoleBadge != null)
                textRoleBadge.text = "ROLE: DCA OPERATOR";

            // Mặc định hiển thị tab MiniMap khi mở dashboard
            ShowView(DashboardView.MiniMap);
            EnsureTabletAudio();
        }

        private void AutoAssignReferences()
        {
            if (singleDashboardPanel == null)
            {
                var panel = transform.Find("DCA_Dashboard_Canvas/Main_Dashboard_Panel")
                         ?? transform.Find("Main_Dashboard_Panel");
                if (panel != null) singleDashboardPanel = panel.gameObject;
            }

            Transform root = singleDashboardPanel != null ? singleDashboardPanel.transform : transform;

            if (btnSecurityCamera == null)
                btnSecurityCamera = FindChildComponent<Button>(root, "Btn_SecurityCamera");

            if (btnMiniMap == null)
                btnMiniMap = FindChildComponent<Button>(root, "Btn_MiniMap");

            if (btnGeneratorStatus == null)
                btnGeneratorStatus = FindChildComponent<Button>(root, "Btn_GeneratorStatus");

            if (btnCloseDashboard == null)
                btnCloseDashboard = FindChildComponent<Button>(root, "Btn_CloseDashboard");

            if (btnBioRadar == null)
                btnBioRadar = FindChildComponent<Button>(root, "Btn_BioRadar");

            if (textBioRadarCooldown == null)
                textBioRadarCooldown = FindChildComponent<TextMeshProUGUI>(root, "Txt_BioRadarCooldown");

            if (viewMiniMap == null)
                viewMiniMap = FindChildGameObject(root, "View_Minimap") ?? FindChildGameObject(root, "View_MiniMap");

            if (viewGeneratorStatus == null)
                viewGeneratorStatus = FindChildGameObject(root, "View_GeneratorStatus");

            if (viewRadar == null)
                viewRadar = FindChildGameObject(root, "View_Radar");

            if (dcaMiniMapController == null)
                dcaMiniMapController = GetComponentInChildren<DCAMiniMapController>(true);
        }

        private static T FindChildComponent<T>(Transform parent, string childName) where T : Component
        {
            if (parent == null) return null;
            var all = parent.GetComponentsInChildren<T>(true);
            foreach (var item in all)
            {
                if (item.gameObject.name.Equals(childName, System.StringComparison.OrdinalIgnoreCase))
                    return item;
            }
            return null;
        }

        private static GameObject FindChildGameObject(Transform parent, string childName)
        {
            if (parent == null) return null;
            var all = parent.GetComponentsInChildren<Transform>(true);
            foreach (var t in all)
            {
                if (t.gameObject.name.Equals(childName, System.StringComparison.OrdinalIgnoreCase))
                    return t.gameObject;
            }
            return null;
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

            // 3. Cập nhật hồi chiêu Bio-Radar (25s)
            if (currentBioRadarCooldown > 0f)
            {
                currentBioRadarCooldown -= Time.deltaTime;
                if (textBioRadarCooldown != null)
                {
                    textBioRadarCooldown.text = $"BIO-RADAR: {currentBioRadarCooldown:F0}s";
                }
            }
            else
            {
                if (textBioRadarCooldown != null)
                {
                    textBioRadarCooldown.text = "BIO-RADAR: READY";
                }
            }

            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            // 4. Phím C: Đã bỏ tính năng mở menu DCA_Dashboard_Canvas toàn màn hình vì vướng.
            // Mọi thao tác chiến thuật được thực hiện trực tiếp trên màn hình máy tính bảng (DCA Tablet).
            // Nếu đang xem Camera An Ninh, bấm C hoặc ESC vẫn hỗ trợ thoát nhanh camera.
            if (keyboard.cKey.wasPressedThisFrame)
            {
                if (SecurityCameraManager.Instance != null && SecurityCameraManager.Instance.isViewingCamera)
                {
                    SecurityCameraManager.Instance.CloseSecurityCamera();
                    return;
                }
            }
        }

        private Outbreak.Inventory.InventoryManager localInventoryManager;

        /// <summary>
        /// Kiểm tra xem DCA đã nhặt Máy Tính Bảng (item_dca_tablet) hay chưa.
        /// </summary>
        public bool HasDCATablet()
        {
            if (localInventoryManager == null)
            {
                var allInvs = FindObjectsByType<Outbreak.Inventory.InventoryManager>(FindObjectsSortMode.None);
                foreach (var inv in allInvs)
                {
                    if (inv.HasInputAuthority)
                    {
                        localInventoryManager = inv;
                        break;
                    }
                }
                if (localInventoryManager == null && allInvs.Length > 0)
                {
                    localInventoryManager = allInvs[0];
                }
            }

            if (localInventoryManager != null)
            {
                return localInventoryManager.HasItem("item_dca_tablet");
            }

            return false;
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

            // Mở Panel và giải phóng con trỏ chuột để click trực tiếp nút cửa / UI
            singleDashboardPanel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (localPlayerCamera != null) localPlayerCamera.enabled = true;

            // Đảm bảo camera thực tế của người chơi vẫn hoạt động để render background
            if (localPlayerActualCamera != null)
            {
                localPlayerActualCamera.gameObject.SetActive(true);
                localPlayerActualCamera.enabled = true;
            }

            ShowAlert("DCA DASHBOARD: Click any door or tab to interact.");
            PlayConfirm();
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

        #region Tablet Audio
        [Header("Tablet Audio")]
        [SerializeField] private AudioSource tabletAudioSource;
        [SerializeField] private AudioClip beepClip;
        [SerializeField] private AudioClip confirmClip;

        private void EnsureTabletAudio()
        {
            if (tabletAudioSource == null)
            {
                tabletAudioSource = GetComponent<AudioSource>();
                if (tabletAudioSource == null)
                {
                    tabletAudioSource = gameObject.AddComponent<AudioSource>();
                    tabletAudioSource.playOnAwake = false;
                    tabletAudioSource.spatialBlend = 0f;
                }
            }
        }

        public void PlayBeep()
        {
            EnsureTabletAudio();
            if (tabletAudioSource != null && beepClip != null)
                tabletAudioSource.PlayOneShot(beepClip);
        }

        public void PlayConfirm()
        {
            EnsureTabletAudio();
            if (tabletAudioSource != null && confirmClip != null)
                tabletAudioSource.PlayOneShot(confirmClip);
        }
        #endregion

        #region Navigation Buttons & Sub-Views

        private void OnBtnSecurityCameraClicked()
        {
            if (SecurityCameraManager.Instance != null)
            {
                if (singleDashboardPanel != null) singleDashboardPanel.SetActive(false);
                SecurityCameraManager.Instance.OpenSecurityCamera();
            }
            else
            {
                ShowAlert("SecurityCameraManager not found in Scene!");
            }
        }

        private void OnBtnMiniMapClicked()
        {
            ShowView(DashboardView.MiniMap);
        }

        private void OnBtnGeneratorStatusClicked()
        {
            ShowView(DashboardView.GeneratorStatus);
        }

        /// <summary>
        /// Chuyển đổi giữa các view: View_Minimap, View_GeneratorStatus, và View_Radar.
        /// </summary>
        public void ShowView(DashboardView view)
        {
            currentView = view;
            if (viewMiniMap != null) viewMiniMap.SetActive(view == DashboardView.MiniMap);
            if (viewGeneratorStatus != null) viewGeneratorStatus.SetActive(view == DashboardView.GeneratorStatus);
            if (viewRadar != null)
            {
                viewRadar.SetActive(view == DashboardView.Radar);
                if (view == DashboardView.Radar)
                {
                    var scanner = viewRadar.GetComponentInChildren<ItemRadarScanner>(true);
                    if (scanner != null)
                    {
                        scanner.SetRadarActive(true);
                    }
                }
            }
        }

        public void ShowView(bool isMiniMap)
        {
            ShowView(isMiniMap ? DashboardView.MiniMap : DashboardView.GeneratorStatus);
        }

        #endregion

        #region Authority & Anti-Spam (STT 13, 15)

        public bool TryPerformDCAAction(string actionName)
        {
            if (!IsLocalPlayerDCA())
            {
                ShowAlert("ACCESS DENIED: DCA ROLE REQUIRED.");
                return false;
            }

            if (currentGlobalCooldown > 0f)
            {
                ShowAlert($"SYSTEM COOLDOWN ACTIVE! Wait {currentGlobalCooldown:F1}s.");
                return false;
            }

            currentGlobalCooldown = globalActionCooldown;
            ShowAlert($"Action: {actionName} executed successfully.");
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
            // Nếu người chơi đang cầm Máy tính bảng DCA trên tay, luôn có quyền điều khiển
            if (DCATabletScreenController.Instance != null && DCATabletScreenController.Instance.IsHeldByLocalPlayer)
            {
                return true;
            }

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
                    localPlayerActualCamera = localPlayerCamera.GetComponentInChildren<Camera>(true);
            }
            if (localPlayerActualCamera == null && Camera.main != null)
            {
                localPlayerActualCamera = Camera.main;
            }
        }

        #endregion

        #region Bio-Radar 40m Logic (GDD 6.0)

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

        /// <summary>
        /// Bấm nút Btn_BioRadar:
        /// 1. Hiện hình ảnh radar (View_Radar).
        /// 2. Kích hoạt quét Bio-Radar 40m và tính hồi chiêu 25s.
        /// </summary>
        public void OnBtnBioRadarClicked()
        {
            if (!IsLocalPlayerDCA())
            {
                ShowAlert("ACCESS DENIED: DCA ROLE REQUIRED.");
                return;
            }

            // Hiện hình ảnh radar (View_Radar)
            ShowView(DashboardView.Radar);

            if (currentBioRadarCooldown > 0f)
            {
                ShowAlert($"BIO-RADAR ON COOLDOWN! Wait {currentBioRadarCooldown:F0}s.");
                return;
            }

            // Kiểm tra điều kiện bắt buộc: Không có DCA trong phòng thì tính năng không hoạt động
            if (!IsDCAInRoom())
            {
                ShowAlert("NO DCA IN ROOM! Bio-Radar feature disabled.");
                return;
            }

            currentBioRadarCooldown = bioRadarCooldown;

            Vector3 centerPos = GetDCARoomPosition();
            Debug.Log($"[Bio-Radar] Bắt đầu quét 10m quanh Phòng DCA tại {centerPos}");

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
                if (ps.GetComponent<InfectedController>() != null) continue;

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
                ShowAlert($"BIO-RADAR ALERT: Detected {detectedInfectedPositions.Count} Infected within 40m!");
            }
            else
            {
                ShowAlert("BIO-RADAR SCAN COMPLETE: 40m zone secure (no sprinting Infected).");
            }

            // Hiển thị chấm đỏ lên Minimap DCA trong 3 giây nếu có
            if (dcaMiniMapController == null)
            {
                dcaMiniMapController = GetComponentInChildren<DCAMiniMapController>(true);
            }
            if (dcaMiniMapController != null && dcaMiniMapController.gameObject.activeInHierarchy)
            {
                dcaMiniMapController.ShowInfectedDots(detectedInfectedPositions, bioRadarPingDuration);
            }

            // Kích hoạt radar quét View_Radar
            var scanner = viewRadar != null ? viewRadar.GetComponentInChildren<ItemRadarScanner>(true) : ItemRadarScanner.Instance;
            if (scanner != null)
            {
                scanner.SetRadarActive(true);
            }
        }

        #endregion
    }
}
