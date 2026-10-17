using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using OUTBREAK.UI;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Điều khiển giao diện hiển thị và thao tác phím (Z, X, ESC) trực tiếp trên màn hình máy tính bảng DCA.
    /// Cho phép thao tác trong tay (Diegetic UI) mà không cần phóng to toàn màn hình bằng phím C.
    /// </summary>
    public class DCATabletScreenController : MonoBehaviour
    {
        public static DCATabletScreenController Instance { get; private set; }

        public enum TabletView
        {
            MiniMap = 0,
            CCTV = 1,
            BioRadar = 2,
            GeneratorStatus = 3
        }

        [Header("Menu Items (Cột bên trái)")]
        [SerializeField] private Button btnMiniMap;
        [SerializeField] private Button btnSecurityCamera;
        [SerializeField] private Button btnBioRadar;
        [SerializeField] private Button btnGeneratorStatus;

        [Header("Sub-Views (Khung bên phải)")]
        [SerializeField] private GameObject viewMiniMap;
        [SerializeField] private GameObject viewRadar;
        [SerializeField] private GameObject viewGeneratorStatus;

        [Header("Visual Selection Colors")]
        [SerializeField] private Color selectedColor = new Color(0f, 0.94f, 1f, 1f); // Neon Cyan
        [SerializeField] private Color normalColor = new Color(0.1f, 0.16f, 0.22f, 0.95f); // Dark Slate

        [Header("Status & Log Display")]
        [SerializeField] private TextMeshProUGUI textSystemLog;
        [SerializeField] private TextMeshProUGUI textCurrentMode;

        private List<Button> menuButtons = new List<Button>();
        private List<TextMeshProUGUI> menuTexts = new List<TextMeshProUGUI>();
        private List<Image> menuBackgrounds = new List<Image>();

        private int currentSelectionIndex = 0;
        private TabletView currentView = TabletView.MiniMap;
        private bool isHeldByLocalPlayer = false;

        [Header("Door Buttons Navigation (Q, E, Space)")]
        private List<Button> doorButtons = new List<Button>();
        private int selectedDoorIndex = 0;
        private GameObject doorSelectionReticle;
        private Image reticleImage;

        [Header("NPC Robot Dispatch Navigation (R, 1-4, Q/E, Z/X, Space)")]
        private bool isRobotControlActive = false;
        private List<OUTBREAK.NPC.NPCRobot> activeRobots = new List<OUTBREAK.NPC.NPCRobot>();
        private List<OUTBREAK.NPC.NPCRobotPath> availableTargetPaths = new List<OUTBREAK.NPC.NPCRobotPath>();
        private int selectedRobotIndex = 0;
        private int selectedTargetPathIndex = 0;

        public bool IsHeldByLocalPlayer => isHeldByLocalPlayer;
        public bool IsControllingRobots => isRobotControlActive;

        /// <summary>
        /// Người chơi đang cầm máy tính bảng trên tay và đang ở tab Tổng quan bản đồ cửa
        /// </summary>
        public bool IsBrowsingDoors => isHeldByLocalPlayer && currentView == TabletView.MiniMap && !isRobotControlActive;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            AutoBindReferences();
            SetupMenuLists();
            RefreshDoorButtons();
            SetView(TabletView.MiniMap);
            UpdateSelectionHighlight();
            LogMessage("Menu: [Z]/[X] | Cửa: [Q]/[E], [SPACE] | [R]: Điều khiển Robot | [ESC]: Thoát");
        }

        private void AutoBindReferences()
        {
            Transform root = transform;

            if (btnMiniMap == null) btnMiniMap = FindChildComponent<Button>(root, "Btn_MiniMap");
            if (btnSecurityCamera == null) btnSecurityCamera = FindChildComponent<Button>(root, "Btn_SecurityCamera");
            if (btnBioRadar == null) btnBioRadar = FindChildComponent<Button>(root, "Btn_BioRadar");
            if (btnGeneratorStatus == null) btnGeneratorStatus = FindChildComponent<Button>(root, "Btn_GeneratorStatus");

            if (viewMiniMap == null) viewMiniMap = FindChildGameObject(root, "View_Minimap") ?? FindChildGameObject(root, "View_MiniMap");
            if (viewRadar == null) viewRadar = FindChildGameObject(root, "View_Radar");
            if (viewGeneratorStatus == null) viewGeneratorStatus = FindChildGameObject(root, "View_GeneratorStatus");

            if (textSystemLog == null) textSystemLog = FindChildComponent<TextMeshProUGUI>(root, "Text_AlertMessage");
            if (textCurrentMode == null) textCurrentMode = FindChildComponent<TextMeshProUGUI>(root, "Text_RoleBadge");

            ConfigureAlertMessageStyle();
        }

        private void ConfigureAlertMessageStyle()
        {
            if (textSystemLog != null)
            {
                // Đưa Text_AlertMessage lên làm lớp trên cùng của Main_Dashboard_Panel để không bao giờ bị View_Minimap hay View_GeneratorStatus che
                Transform mainPanel = viewMiniMap != null ? viewMiniMap.transform.parent : transform.Find("Main_Dashboard_Panel");
                if (mainPanel != null && textSystemLog.transform.parent != mainPanel)
                {
                    textSystemLog.transform.SetParent(mainPanel, false);
                }
                textSystemLog.transform.SetAsLastSibling();

                // Cách chữ bên phải giữa (Middle-Right) trong alert Message
                textSystemLog.horizontalAlignment = HorizontalAlignmentOptions.Right;
                textSystemLog.verticalAlignment = VerticalAlignmentOptions.Middle;
                textSystemLog.alignment = TextAlignmentOptions.MidlineRight;
                textSystemLog.enableWordWrapping = true;
                textSystemLog.overflowMode = TextOverflowModes.Overflow;
                textSystemLog.lineSpacing = 8f;

                RectTransform rt = textSystemLog.rectTransform;
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(1f, 0.5f);
                    rt.anchorMax = new Vector2(1f, 0.5f);
                    rt.pivot = new Vector2(1f, 0.5f);
                    rt.anchoredPosition = new Vector2(-40f, 0f);
                    rt.sizeDelta = new Vector2(500f, 380f);
                }
            }
        }

        private void SetupMenuLists()
        {
            menuButtons.Clear();
            menuTexts.Clear();
            menuBackgrounds.Clear();

            AddMenuItem(btnMiniMap);
            AddMenuItem(btnSecurityCamera);
            AddMenuItem(btnBioRadar);
            AddMenuItem(btnGeneratorStatus);
        }

        private void AddMenuItem(Button btn)
        {
            if (btn != null)
            {
                menuButtons.Add(btn);
                menuTexts.Add(btn.GetComponentInChildren<TextMeshProUGUI>(true));
                menuBackgrounds.Add(btn.GetComponent<Image>());
            }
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
            // Kiểm tra xem máy tính bảng này có đang được cầm trên tay người chơi hay không
            CheckIfHeld();

            if (!isHeldByLocalPlayer) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            // Xử lý riêng khi đang ở chế độ Điều khiển Robot
            if (isRobotControlActive)
            {
                // Phím [ESC] hoặc [R] (bấm [R] lần nữa): Thoát chế độ điều khiển Robot, quay về màn hình bình thường của Tablet
                if (kb.escapeKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame)
                {
                    ExitRobotControl();
                    return;
                }

                // Phím [Q] / [E]: Chọn Robot muốn điều chuyển (VD: Robot 1, Robot 2)
                if (kb.qKey.wasPressedThisFrame) SelectPreviousRobot();
                else if (kb.eKey.wasPressedThisFrame) SelectNextRobot();
                else if (kb.digit1Key.wasPressedThisFrame) SelectRobotByIndex(0);
                else if (kb.digit2Key.wasPressedThisFrame) SelectRobotByIndex(1);
                else if (kb.digit3Key.wasPressedThisFrame) SelectRobotByIndex(2);
                else if (kb.digit4Key.wasPressedThisFrame) SelectRobotByIndex(3);

                // Phím [Z] / [X]: Chọn NPC_Robot_Path đích
                if (kb.zKey.wasPressedThisFrame) SelectPreviousRobotPath();
                else if (kb.xKey.wasPressedThisFrame) SelectNextRobotPath();

                // Phím [SPACE] hoặc [ENTER]: Xác nhận phát lệnh điều chuyển Robot
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                {
                    ExecuteRobotDispatch();
                }
                return;
            }

            // 0. Bấm phím [R]: Bật chế độ điều khiển NPC Robot khi đang ở màn hình bình thường
            if (kb.rKey.wasPressedThisFrame)
            {
                EnterRobotControl();
                return;
            }

            // 1. Phím Z: Chuyển xuống khung tiếp theo trong Menu
            // (trừ khi đang nhắm camera bị che: lúc đó Z dùng để lau chất nhờn)
            if (kb.zKey.wasPressedThisFrame && !PlayerInteractionDetector.SlimeCleanKeyActive)
            {
                SelectNext();
            }

            // 2. Phím X: "Log vào" / Kích hoạt chức năng đang chọn
            if (kb.xKey.wasPressedThisFrame)
            {
                ExecuteSelection();
            }

            // 3. Phím ESC: Thoát / Trở về màn hình Bản đồ mặc định
            if (kb.escapeKey.wasPressedThisFrame)
            {
                HandleEscape();
            }

            // 4. Phím Q, E, Space: Điều khiển chọn và kích hoạt nút Cửa khi ở màn hình MiniMap
            if (currentView == TabletView.MiniMap)
            {
                if (kb.qKey.wasPressedThisFrame)
                {
                    SelectPreviousDoor();
                }
                else if (kb.eKey.wasPressedThisFrame)
                {
                    SelectNextDoor();
                }
                else if (kb.spaceKey.wasPressedThisFrame)
                {
                    ExecuteSelectedDoor();
                }
            }
        }

        private void CheckIfHeld()
        {
            // 1. Kiểm tra nếu là con của Player / Character
            var pc = GetComponentInParent<global::PlayerController>();
            if (pc != null)
            {
                isHeldByLocalPlayer = (pc.Object != null && pc.Object.IsValid) ? pc.HasInputAuthority : pc.HasInputAuthority;
                return;
            }

            // 2. Kiểm tra nếu nằm dưới cây phân cấp HeldItem / HoldPoint
            Transform current = transform.parent;
            while (current != null)
            {
                if (current.name.Contains("HeldItem") || current.name.Contains("HoldPoint") || current.name.Contains("Hand"))
                {
                    var parentPc = current.GetComponentInParent<global::PlayerController>();
                    if (parentPc != null)
                    {
                        isHeldByLocalPlayer = parentPc.HasInputAuthority;
                        return;
                    }
                    isHeldByLocalPlayer = true;
                    return;
                }
                current = current.parent;
            }

            isHeldByLocalPlayer = false;
        }

        /// <summary>
        /// Bấm phím Z: Chuyển xuống khung mục tiếp theo
        /// </summary>
        public void SelectNext()
        {
            if (menuButtons.Count == 0) return;

            currentSelectionIndex = (currentSelectionIndex + 1) % menuButtons.Count;
            UpdateSelectionHighlight();

            LogMessage($"[CHỌN MỤC {currentSelectionIndex + 1}/{menuButtons.Count}] Bấm [X] để kích hoạt");
        }

        /// <summary>
        /// Bấm phím X: Log vào mục đang chọn và kích hoạt chức năng
        /// </summary>
        public void ExecuteSelection()
        {
            switch (currentSelectionIndex)
            {
                case 0: // Bản đồ & Cửa
                    SetView(TabletView.MiniMap);
                    LogMessage("LOGGED: TỔNG QUAN BẢN ĐỒ & TRẠNG THÁI CỬA (DCA ONLINE)");
                    break;

                case 1: // Camera CCTV
                    SetView(TabletView.CCTV);
                    LogMessage("LOGGED: HỆ THỐNG CAMERA AN NINH (CCTV)");
                    if (global::SecurityCameraManager.Instance != null)
                    {
                        global::SecurityCameraManager.Instance.OpenSecurityCamera();
                    }
                    break;

                case 2: // Bio-Radar 40m
                    SetView(TabletView.BioRadar);
                    LogMessage("LOGGED: BIO-RADAR 40M (QUÉT SINH VẬT)");
                    if (viewRadar != null)
                    {
                        var scanner = viewRadar.GetComponentInChildren<ItemRadarScanner>(true);
                        if (scanner != null)
                        {
                            scanner.SetRadarActive(true);
                        }
                    }
                    break;

                case 3: // Trạng thái Máy phát điện
                    SetView(TabletView.GeneratorStatus);
                    LogMessage("LOGGED: TRẠNG THÁI LƯỚI ĐIỆN & 6 MÁY PHÁT");
                    break;
            }
        }

        /// <summary>
        /// Bấm phím ESC: Trở về màn hình bản đồ mặc định hoặc thoát camera
        /// </summary>
        public void HandleEscape()
        {
            if (isRobotControlActive)
            {
                ExitRobotControl();
                return;
            }

            if (global::SecurityCameraManager.Instance != null && global::SecurityCameraManager.Instance.isViewingCamera)
            {
                global::SecurityCameraManager.Instance.CloseAllCameraViewsToDashboard();
                SetView(TabletView.MiniMap);
                return;
            }

            if (currentView != TabletView.MiniMap)
            {
                SetView(TabletView.MiniMap);
                currentSelectionIndex = 0;
                UpdateSelectionHighlight();
                LogMessage("QUAY VỀ: BẢN ĐỒ CƠ SỞ (MINIMAP)");
            }
        }

        public void SetView(TabletView view)
        {
            currentView = view;

            // Đảm bảo không bị đè màn hình lên nhau: Chỉ bật đúng View được chọn!
            if (viewMiniMap != null) viewMiniMap.SetActive(view == TabletView.MiniMap);
            if (viewRadar != null) viewRadar.SetActive(view == TabletView.BioRadar);
            if (viewGeneratorStatus != null) viewGeneratorStatus.SetActive(view == TabletView.GeneratorStatus);

            if (view == TabletView.MiniMap)
            {
                RefreshDoorButtons();
                UpdateDoorSelectionHighlight();
            }
            else
            {
                if (doorSelectionReticle != null)
                {
                    doorSelectionReticle.SetActive(false);
                }
                foreach (var btn in doorButtons)
                {
                    if (btn != null) btn.transform.localScale = Vector3.one;
                }
            }

            if (textCurrentMode != null)
            {
                switch (view)
                {
                    case TabletView.MiniMap:
                        textCurrentMode.text = "MODE: BẢN ĐỒ & CỬA";
                        break;
                    case TabletView.CCTV:
                        textCurrentMode.text = "MODE: CAMERA AN NINH";
                        break;
                    case TabletView.BioRadar:
                        textCurrentMode.text = "MODE: BIO-RADAR 40M";
                        break;
                    case TabletView.GeneratorStatus:
                        textCurrentMode.text = "MODE: TRẠNG THÁI MÁY PHÁT";
                        break;
                }
            }
        }

        public void SetSystemLog(string message)
        {
            LogMessage(message);
        }
        #region Door Buttons Navigation (Q, E, Space)

        /// <summary>
        /// Tìm kiếm tất cả nút cửa trong View_Minimap (Door_Buttons_Container)
        /// </summary>
        public void RefreshDoorButtons()
        {
            doorButtons.Clear();
            if (viewMiniMap != null)
            {
                Transform container = viewMiniMap.transform.Find("Door_Buttons_Container");
                if (container == null)
                {
                    var allTrans = viewMiniMap.GetComponentsInChildren<Transform>(true);
                    foreach (var t in allTrans)
                    {
                        if (t.name.Equals("Door_Buttons_Container", System.StringComparison.OrdinalIgnoreCase))
                        {
                            container = t;
                            break;
                        }
                    }
                }

                if (container != null)
                {
                    for (int i = 0; i < container.childCount; i++)
                    {
                        var child = container.GetChild(i);
                        var btn = child.GetComponent<Button>();
                        if (btn != null && child.gameObject.activeSelf)
                        {
                            doorButtons.Add(btn);
                        }
                    }
                }

                // Fallback nếu không có container hoặc container rỗng
                if (doorButtons.Count == 0)
                {
                    var bioBtns = viewMiniMap.GetComponentsInChildren<BioAutoDoorButton>(true);
                    foreach (var b in bioBtns)
                    {
                        var btn = b.GetComponent<Button>();
                        if (btn != null && btn.gameObject.activeSelf && !doorButtons.Contains(btn))
                        {
                            doorButtons.Add(btn);
                        }
                    }
                }
            }

            if (doorButtons.Count > 0)
            {
                selectedDoorIndex = Mathf.Clamp(selectedDoorIndex, 0, doorButtons.Count - 1);
            }
        }

        private void EnsureSelectionReticle()
        {
            if (doorSelectionReticle != null) return;

            doorSelectionReticle = new GameObject("DoorSelectionReticle");
            doorSelectionReticle.layer = gameObject.layer;

            reticleImage = doorSelectionReticle.AddComponent<Image>();
            reticleImage.color = new Color(0f, 1f, 1f, 0.45f); // Neon Cyan
            reticleImage.raycastTarget = false;

            var outline = doorSelectionReticle.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 1f, 1f, 1f); // Neon Cyan phát sáng
            outline.effectDistance = new Vector2(3f, 3f);

            doorSelectionReticle.SetActive(false);
        }

        private void UpdateDoorSelectionHighlight()
        {
            if (doorButtons.Count == 0)
            {
                RefreshDoorButtons();
                if (doorButtons.Count == 0)
                {
                    if (doorSelectionReticle != null) doorSelectionReticle.SetActive(false);
                    return;
                }
            }

            EnsureSelectionReticle();

            for (int i = 0; i < doorButtons.Count; i++)
            {
                var btn = doorButtons[i];
                if (btn == null) continue;

                if (i == selectedDoorIndex)
                {
                    // Phóng to nhẹ để người chơi nhìn rõ từ góc nhìn FPV
                    btn.transform.localScale = Vector3.one * 1.3f;

                    if (doorSelectionReticle != null)
                    {
                        doorSelectionReticle.transform.SetParent(btn.transform, false);
                        doorSelectionReticle.transform.SetAsLastSibling();
                        var rt = doorSelectionReticle.GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            rt.anchorMin = Vector2.zero;
                            rt.anchorMax = Vector2.one;
                            rt.sizeDelta = new Vector2(10f, 10f);
                            rt.anchoredPosition = Vector2.zero;
                            rt.localScale = Vector3.one;
                            rt.localRotation = Quaternion.identity;
                        }
                        doorSelectionReticle.SetActive(true);
                    }

                    string doorName = GetDoorDisplayName(btn);
                    var bioBtn = btn.GetComponent<BioAutoDoorButton>();
                    if (bioBtn != null)
                    {
                        bioBtn.AutoBindDoorsIfEmpty();
                        if (bioBtn.AllAreClosed())
                        {
                            LogMessage($"[CỬA {selectedDoorIndex + 1}/{doorButtons.Count}] {doorName}: ĐANG KHÓA ({bioBtn.MaxRemainingLockdownTime():F0}s) | [Q/E]: Chuyển");
                        }
                        else if (bioBtn.AnyOnCooldown() && !bioBtn.AnyCanLockdown())
                        {
                            LogMessage($"[CỬA {selectedDoorIndex + 1}/{doorButtons.Count}] {doorName}: HỒI CHIÊU ({bioBtn.MaxRemainingCooldown():F0}s) | [Q/E]: Chuyển");
                        }
                        else
                        {
                            LogMessage($"[CỬA {selectedDoorIndex + 1}/{doorButtons.Count}] {doorName}: SẴN SÀNG | [SPACE]: Khóa 45s | [Q/E]: Chuyển");
                        }
                    }
                    else
                    {
                        LogMessage($"[CỬA {selectedDoorIndex + 1}/{doorButtons.Count}] {doorName} | [Q/E]: Chuyển | [SPACE]: Khóa/Mở");
                    }
                }
                else
                {
                    btn.transform.localScale = Vector3.one;
                }
            }
        }

        public void SelectPreviousDoor()
        {
            if (doorButtons.Count == 0) RefreshDoorButtons();
            if (doorButtons.Count == 0) return;

            selectedDoorIndex = (selectedDoorIndex - 1 + doorButtons.Count) % doorButtons.Count;
            UpdateDoorSelectionHighlight();
        }

        public void SelectNextDoor()
        {
            if (doorButtons.Count == 0) RefreshDoorButtons();
            if (doorButtons.Count == 0) return;

            selectedDoorIndex = (selectedDoorIndex + 1) % doorButtons.Count;
            UpdateDoorSelectionHighlight();
        }

        public void ExecuteSelectedDoor()
        {
            if (doorButtons.Count == 0) RefreshDoorButtons();
            if (doorButtons.Count == 0) return;

            var targetBtn = doorButtons[selectedDoorIndex];
            if (targetBtn != null)
            {
                var bioDoorBtn = targetBtn.GetComponent<BioAutoDoorButton>();
                if (bioDoorBtn != null)
                {
                    bioDoorBtn.AutoBindDoorsIfEmpty();
                    bioDoorBtn.OnButtonClicked();
                }
                else
                {
                    targetBtn.onClick.Invoke();
                }

                string doorName = GetDoorDisplayName(targetBtn);
                LogMessage($"► ĐÃ PHÁT LỆNH KHÓA CỬA 45S: {doorName}");

                // Hiệu ứng nháy đổi màu reticle sang xanh lá báo hoàn tất thao tác
                if (reticleImage != null)
                {
                    reticleImage.color = new Color(0.2f, 1f, 0.4f, 0.9f);
                    CancelInvoke(nameof(ResetReticleColor));
                    Invoke(nameof(ResetReticleColor), 0.25f);
                }
            }
        }

        private void ResetReticleColor()
        {
            if (reticleImage != null)
            {
                reticleImage.color = new Color(0f, 1f, 1f, 0.45f);
            }
        }

        private string GetDoorDisplayName(Button btn)
        {
            if (btn == null) return "CỬA";
            string rawName = btn.gameObject.name;
            if (rawName.StartsWith("Btn_BioDoor_", System.StringComparison.OrdinalIgnoreCase))
            {
                rawName = rawName.Substring("Btn_BioDoor_".Length);
            }
            else if (rawName.StartsWith("Btn_", System.StringComparison.OrdinalIgnoreCase))
            {
                rawName = rawName.Substring("Btn_".Length);
            }
            return rawName.Replace('_', ' ');
        }

        #endregion

        private void UpdateSelectionHighlight()
        {
            for (int i = 0; i < menuButtons.Count; i++)
            {
                bool isSelected = (i == currentSelectionIndex);

                // Đổi màu nền nút bấm
                if (menuBackgrounds[i] != null)
                {
                    menuBackgrounds[i].color = isSelected ? selectedColor : normalColor;
                }

                // Cập nhật chữ và ký hiệu mũi tên chọn
                if (menuTexts[i] != null)
                {
                    string baseName = GetCleanButtonText(i);
                    menuTexts[i].text = isSelected ? $"► [ {baseName} ]" : $"   {baseName}";
                    menuTexts[i].color = isSelected ? Color.black : Color.white;
                    menuTexts[i].fontStyle = isSelected ? FontStyles.Bold : FontStyles.Normal;
                }
            }
        }

        private string GetCleanButtonText(int index)
        {
            switch (index)
            {
                case 0: return "TỔNG QUAN BẢN ĐỒ & CỬA";
                case 1: return "CAMERA AN NINH (CCTV)";
                case 2: return "BIO-RADAR 40M";
                case 3: return "TRẠNG THÁI MÁY PHÁT";
                default: return "MENU";
            }
        }

        #region NPC Robot Dispatch Navigation

        public void ToggleRobotControl()
        {
            if (isRobotControlActive)
            {
                ExitRobotControl();
            }
            else
            {
                EnterRobotControl();
            }
        }

        public void EnterRobotControl()
        {
            isRobotControlActive = true;
            RefreshRobotList();
            RefreshAvailableTargetPaths();
            UpdateRobotControlDisplay();
        }

        public void ExitRobotControl()
        {
            isRobotControlActive = false;
            SetView(currentView);
            LogMessage("ĐÃ THOÁT ĐIỀU KHIỂN ROBOT | [R]: Bật lại | [Z]/[X]: Menu | [Q]/[E]: Cửa");
        }

        public void RefreshRobotList()
        {
            activeRobots.Clear();
            var all = FindObjectsByType<OUTBREAK.NPC.NPCRobot>(FindObjectsSortMode.None);
            if (all != null)
            {
                var sorted = new List<OUTBREAK.NPC.NPCRobot>(all);
                sorted.Sort((a, b) => string.Compare(a.gameObject.name, b.gameObject.name, System.StringComparison.OrdinalIgnoreCase));
                activeRobots.AddRange(sorted);
            }

            if (activeRobots.Count > 0)
            {
                selectedRobotIndex = Mathf.Clamp(selectedRobotIndex, 0, activeRobots.Count - 1);
            }
            else
            {
                selectedRobotIndex = 0;
            }
        }

        public void RefreshAvailableTargetPaths()
        {
            availableTargetPaths.Clear();
            var currentRobot = GetSelectedRobot();

            var allPaths = FindObjectsByType<OUTBREAK.NPC.NPCRobotPath>(FindObjectsSortMode.None);
            if (allPaths != null)
            {
                var sorted = new List<OUTBREAK.NPC.NPCRobotPath>(allPaths);
                sorted.Sort((a, b) => string.Compare(a.gameObject.name, b.gameObject.name, System.StringComparison.OrdinalIgnoreCase));

                foreach (var p in sorted)
                {
                    if (p == null) continue;
                    // BẮT BUỘC: Danh sách Path hiển thị để chọn sẽ tự động lọc bỏ và không bao giờ chọn lại chính Path mà Robot đó đang đứng
                    if (currentRobot != null && currentRobot.CurrentPatrolPath != null)
                    {
                        if (currentRobot.CurrentPatrolPath == p ||
                            string.Equals(currentRobot.CurrentPatrolPath.gameObject.name, p.gameObject.name, System.StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }
                    }
                    availableTargetPaths.Add(p);
                }
            }

            if (availableTargetPaths.Count > 0)
            {
                selectedTargetPathIndex = Mathf.Clamp(selectedTargetPathIndex, 0, availableTargetPaths.Count - 1);
            }
            else
            {
                selectedTargetPathIndex = 0;
            }
        }

        public OUTBREAK.NPC.NPCRobot GetSelectedRobot()
        {
            if (activeRobots.Count == 0) RefreshRobotList();
            if (activeRobots.Count == 0) return null;
            selectedRobotIndex = Mathf.Clamp(selectedRobotIndex, 0, activeRobots.Count - 1);
            return activeRobots[selectedRobotIndex];
        }

        public OUTBREAK.NPC.NPCRobotPath GetSelectedTargetPath()
        {
            if (availableTargetPaths.Count == 0) RefreshAvailableTargetPaths();
            if (availableTargetPaths.Count == 0) return null;
            selectedTargetPathIndex = Mathf.Clamp(selectedTargetPathIndex, 0, availableTargetPaths.Count - 1);
            return availableTargetPaths[selectedTargetPathIndex];
        }

        public void SelectNextRobot()
        {
            if (activeRobots.Count == 0) RefreshRobotList();
            if (activeRobots.Count == 0) return;

            selectedRobotIndex = (selectedRobotIndex + 1) % activeRobots.Count;
            RefreshAvailableTargetPaths();
            UpdateRobotControlDisplay();
        }

        public void SelectPreviousRobot()
        {
            if (activeRobots.Count == 0) RefreshRobotList();
            if (activeRobots.Count == 0) return;

            selectedRobotIndex = (selectedRobotIndex - 1 + activeRobots.Count) % activeRobots.Count;
            RefreshAvailableTargetPaths();
            UpdateRobotControlDisplay();
        }

        public void SelectRobotByIndex(int index)
        {
            if (activeRobots.Count == 0) RefreshRobotList();
            if (index >= 0 && index < activeRobots.Count)
            {
                selectedRobotIndex = index;
                RefreshAvailableTargetPaths();
                UpdateRobotControlDisplay();
            }
        }

        public void SelectNextRobotPath()
        {
            if (availableTargetPaths.Count == 0) RefreshAvailableTargetPaths();
            if (availableTargetPaths.Count == 0) return;

            selectedTargetPathIndex = (selectedTargetPathIndex + 1) % availableTargetPaths.Count;
            UpdateRobotControlDisplay();
        }

        public void SelectPreviousRobotPath()
        {
            if (availableTargetPaths.Count == 0) RefreshAvailableTargetPaths();
            if (availableTargetPaths.Count == 0) return;

            selectedTargetPathIndex = (selectedTargetPathIndex - 1 + availableTargetPaths.Count) % availableTargetPaths.Count;
            UpdateRobotControlDisplay();
        }

        private string GetRobotDisplayName(OUTBREAK.NPC.NPCRobot robot, int index)
        {
            if (robot == null) return $"Robot {index + 1}";
            string name = robot.RobotName;
            if (string.IsNullOrEmpty(name)) name = robot.gameObject.name;
            return name;
        }

        private string GetTargetPathDisplayName(OUTBREAK.NPC.NPCRobotPath path)
        {
            if (path == null) return "(Không còn path khác)";
            return path.gameObject.name;
        }

        public void ExecuteRobotDispatch()
        {
            var robot = GetSelectedRobot();
            if (robot == null)
            {
                LogMessage("⚠️ Không tìm thấy NPC_Robot nào trong khu vực!");
                return;
            }

            var targetPath = GetSelectedTargetPath();
            if (targetPath == null)
            {
                LogMessage("⚠️ Không có NPC_Robot_Path khả dụng khác để điều chuyển!");
                return;
            }

            string robotDisplayName = GetRobotDisplayName(robot, selectedRobotIndex);
            string targetPathName = GetTargetPathDisplayName(targetPath);

            // Gửi lệnh điều chuyển tới Robot (tự động qua RPC nếu trên client)
            bool success = robot.RequestChangePath(targetPath.gameObject.name);
            if (success)
            {
                LogMessage($"<b><color=#00FF66>► ĐÃ PHÁT LỆNH:</color></b>\n<color=#FFE600>{robotDisplayName}</color>\nĐích --> <color=#00FF66>{targetPathName}</color>");
                RefreshAvailableTargetPaths();
            }
            else
            {
                LogMessage($"<color=red>⚠️ Không thể điều chuyển\n[{robotDisplayName}] sang {targetPathName}!</color>");
            }
        }

        private void UpdateRobotControlDisplay()
        {
            if (textCurrentMode != null)
            {
                textCurrentMode.text = "MODE: ĐIỀU KHIỂN NPC ROBOT";
            }

            var robot = GetSelectedRobot();
            if (robot == null)
            {
                LogMessage("Chưa phát hiện NPC_Robot trong bản đồ.\nBấm [R] hoặc [ESC] để thoát.");
                return;
            }

            string robotDisplayName = GetRobotDisplayName(robot, selectedRobotIndex);
            string robotCurrentPathName = robot.CurrentPatrolPath != null ? robot.CurrentPatrolPath.gameObject.name : "Chưa gán Path";

            var targetPath = GetSelectedTargetPath();
            string targetPathName = GetTargetPathDisplayName(targetPath);

            string statusMsg = $"<b><color=#00F0FF>[ ĐIỀU KHIỂN ROBOT ]</color></b>\n" +
                               $"Robot: <color=#FFE600>{robotDisplayName}</color>\n" +
                               $"(Tại: {robotCurrentPathName})\n" +
                               $"Đích --> <color=#00FF66>{targetPathName}</color>\n\n" +
                               $"<size=15>[Q] / [E]: Chọn Robot\n" +
                               $"[Z] / [X]: Chọn Path\n" +
                               $"[SPACE]: Điều chuyển\n" +
                               $"[R] / [ESC]: Thoát</size>";

            LogMessage(statusMsg);
        }

        #endregion

        private void LogMessage(string msg)
        {
            if (textSystemLog != null)
            {
                textSystemLog.text = msg;
                // Đảm bảo chữ luôn căn lề bên phải giữa (Middle-Right) và nổi lên trên cùng
                textSystemLog.horizontalAlignment = HorizontalAlignmentOptions.Right;
                textSystemLog.verticalAlignment = VerticalAlignmentOptions.Middle;
                textSystemLog.alignment = TextAlignmentOptions.MidlineRight;
                textSystemLog.transform.SetAsLastSibling();
                textSystemLog.gameObject.SetActive(true);
            }
        }
    }
}
