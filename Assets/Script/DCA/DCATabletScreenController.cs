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
            GeneratorStatus = 3,
            RobotControl = 4
        }

        [Header("Menu Items (Cột bên trái)")]
        [SerializeField] private Button btnMiniMap;
        [SerializeField] private Button btnSecurityCamera;
        [SerializeField] private Button btnBioRadar;
        [SerializeField] private Button btnGeneratorStatus;
        [SerializeField] private Button btnRobotControl;

        [Header("Sub-Views (Khung bên phải)")]
        [SerializeField] private GameObject viewMiniMap;
        [SerializeField] private GameObject viewRadar;
        [SerializeField] private GameObject viewGeneratorStatus;
        [SerializeField] private GameObject viewRobotControl;
        [SerializeField] private TextMeshProUGUI textRobotControlStatus;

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
        private readonly Dictionary<Button, Vector3> originalDoorScales = new Dictionary<Button, Vector3>();

        [Header("Evacuation Selection (Bãi Đáp Trực Thăng)")]
        [SerializeField] private GameObject panelEvacChoice;
        [SerializeField] private Button btnHelipadAlpha;
        [SerializeField] private Button btnHelipadBeta;
        [SerializeField] private TextMeshProUGUI textEvacTimer;

        public bool IsHeldByLocalPlayer => isHeldByLocalPlayer;

        /// <summary>
        /// Người chơi đang cầm máy tính bảng trên tay và đang ở tab Tổng quan bản đồ cửa
        /// </summary>
        public bool IsBrowsingDoors => isHeldByLocalPlayer && currentView == TabletView.MiniMap;

        private void Start()
        {
            AutoBindReferences();
            SetupMenuLists();
            RefreshDoorButtons();
            SetView(TabletView.MiniMap);
            UpdateSelectionHighlight();
            LogMessage("Menu: [Z]/[X]  |  Bản đồ cửa: [Q]/[E] chọn  |  [SPACE]: Đóng/Khóa  |  [ESC]: Thoát");

            if (btnHelipadAlpha != null)
                btnHelipadAlpha.onClick.AddListener(() => OnSelectHelipadClicked(0));
            if (btnHelipadBeta != null)
                btnHelipadBeta.onClick.AddListener(() => OnSelectHelipadClicked(1));
        }

        private void OnDisable()
        {
            if (Instance == this)
                Instance = null;

            if (doorButtons != null)
            {
                foreach (var btn in doorButtons)
                {
                    if (btn != null && originalDoorScales.TryGetValue(btn, out Vector3 baseScale))
                    {
                        btn.transform.localScale = baseScale;
                    }
                }
            }
        }

        private void AutoBindReferences()
        {
            Transform root = transform;

            if (btnMiniMap == null) btnMiniMap = FindChildComponent<Button>(root, "Btn_MiniMap");
            if (btnSecurityCamera == null) btnSecurityCamera = FindChildComponent<Button>(root, "Btn_SecurityCamera");
            if (btnBioRadar == null) btnBioRadar = FindChildComponent<Button>(root, "Btn_BioRadar");
            if (btnGeneratorStatus == null) btnGeneratorStatus = FindChildComponent<Button>(root, "Btn_GeneratorStatus");
            if (btnRobotControl == null) btnRobotControl = FindChildComponent<Button>(root, "Btn_RobotControl") ?? FindChildComponent<Button>(root, "btn_RobotControl");

            if (viewMiniMap == null) viewMiniMap = FindChildGameObject(root, "View_Minimap") ?? FindChildGameObject(root, "View_MiniMap");
            if (viewRadar == null) viewRadar = FindChildGameObject(root, "View_Radar");
            if (viewGeneratorStatus == null) viewGeneratorStatus = FindChildGameObject(root, "View_GeneratorStatus");
            if (viewRobotControl == null) viewRobotControl = FindChildGameObject(root, "View_RobotControl");

            if (textRobotControlStatus == null && viewRobotControl != null)
                textRobotControlStatus = viewRobotControl.GetComponentInChildren<TextMeshProUGUI>(true);

            if (textSystemLog == null) textSystemLog = FindChildComponent<TextMeshProUGUI>(root, "Text_AlertMessage");
            if (textCurrentMode == null) textCurrentMode = FindChildComponent<TextMeshProUGUI>(root, "Text_RoleBadge");

            // Tự động tìm Panel chọn bãi đáp sơ tán (nếu có trong prefab)
            if (panelEvacChoice == null) panelEvacChoice = FindChildGameObject(root, "Panel_EvacChoice");
            if (btnHelipadAlpha == null) btnHelipadAlpha = FindChildComponent<Button>(root, "Btn_Helipad_Alpha");
            if (btnHelipadBeta == null) btnHelipadBeta = FindChildComponent<Button>(root, "Btn_Helipad_Beta");
            if (textEvacTimer == null) textEvacTimer = FindChildComponent<TextMeshProUGUI>(root, "Text_EvacChoiceTimer");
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
            AddMenuItem(btnRobotControl);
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
            if (isHeldByLocalPlayer)
                Instance = this;
            else if (Instance == this)
                Instance = null;

            // Cập nhật trạng thái hiển thị Popup chọn bãi đáp sơ tán
            UpdateEvacChoiceState();

            if (!isHeldByLocalPlayer) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            // Xử lý phím tắt chọn bãi đáp sơ tán [1] cho Alpha, [2] cho Beta khi đang mở popup
            var tm = Outbreak.Game.TaskManager.Instance;
            if (tm != null && tm.CurrentAct == Outbreak.Game.MatchAct.Evacuation &&
                tm.CurrentEvacState == Outbreak.Game.EvacSubState.ChoosingHelipad &&
                tm.SelectedHelipadIndex == -1)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame)
                {
                    OnSelectHelipadClicked(0);
                    return;
                }
                if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame)
                {
                    OnSelectHelipadClicked(1);
                    return;
                }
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

            // 5. Điều khiển chọn Robot và Path khi ở màn hình RobotControl
            if (currentView == TabletView.RobotControl)
            {
                HandleRobotControlInput(kb);
            }
        }

        private int _lastDisplayedEvacTimer = -1;

        private void UpdateEvacChoiceState()
        {
            var tm = Outbreak.Game.TaskManager.Instance;
            if (tm == null)
            {
                if (panelEvacChoice != null && panelEvacChoice.activeSelf)
                    panelEvacChoice.SetActive(false);
                return;
            }

            bool shouldShow = (tm.CurrentAct == Outbreak.Game.MatchAct.Evacuation) &&
                              (tm.CurrentEvacState == Outbreak.Game.EvacSubState.ChoosingHelipad) &&
                              (tm.SelectedHelipadIndex == -1);

            if (panelEvacChoice != null && panelEvacChoice.activeSelf != shouldShow)
            {
                panelEvacChoice.SetActive(shouldShow);
            }

            if (shouldShow)
            {
                int remaining = Mathf.CeilToInt(tm.EvacChoiceTimer);
                if (textEvacTimer != null)
                {
                    textEvacTimer.text = $"DCA CHỈ ĐỊNH ĐIỂM ĐÁP: {remaining}s\n<size=75%>Phím [1]: Bãi Alpha | Phím [2]: Bãi Beta</size>";
                }
                if (textSystemLog != null && _lastDisplayedEvacTimer != remaining)
                {
                    _lastDisplayedEvacTimer = remaining;
                    textSystemLog.text = $"[CHỈ ĐỊNH BÃI ĐÁP] Bấm [1]: BÃI ALPHA (Cổng Tây) | [2]: BÃI BETA (Cổng Đông) ({remaining}s)";
                    textSystemLog.color = new Color(0f, 0.95f, 1f, 1f);
                }
            }
        }

        public void OnSelectHelipadClicked(int index)
        {
            var tm = Outbreak.Game.TaskManager.Instance;
            if (tm != null)
            {
                tm.SetSelectedHelipad(index);
                string padName = index == 0 ? "BÃI ĐÁP ALPHA (CỔNG TÂY)" : "BÃI ĐÁP BETA (CỔNG ĐÔNG)";
                LogMessage($"[DCA] Đã chỉ định bãi đáp trực thăng: {padName}!");
            }

            if (panelEvacChoice != null)
            {
                panelEvacChoice.SetActive(false);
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

                case 4: // Điều khiển Robot
                    SetView(TabletView.RobotControl);
                    LogMessage("LOGGED: HỆ THỐNG ĐIỀU KHIỂN NPC ROBOT ([Q]/[E]: Đổi Robot | [J]/[L]: Chọn Tuyến | [SPACE]: Xác nhận)");
                    break;
            }
        }

        /// <summary>
        /// Bấm phím ESC: Trở về màn hình bản đồ mặc định hoặc thoát camera
        /// </summary>
        public void HandleEscape()
        {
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
            if (viewRobotControl != null) viewRobotControl.SetActive(view == TabletView.RobotControl);

            if (view == TabletView.RobotControl)
            {
                UpdateRobotControlDisplay();
            }

            if (view == TabletView.MiniMap)
            {
                RefreshDoorButtons();
                UpdateDoorSelectionHighlight();
            }
            else
            {
                foreach (var btn in doorButtons)
                {
                    if (btn != null)
                    {
                        var outline = btn.GetComponent<Outline>();
                        if (outline != null) outline.enabled = false;

                        if (originalDoorScales.TryGetValue(btn, out Vector3 baseScale))
                        {
                            btn.transform.localScale = baseScale;
                        }
                    }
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
                    case TabletView.RobotControl:
                        textCurrentMode.text = "MODE: ĐIỀU KHIỂN ROBOT";
                        break;
                }
            }
        }

        public void SetSystemLog(string message)
        {
            if (textSystemLog != null)
            {
                textSystemLog.text = message;
            }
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

            foreach (var btn in doorButtons)
            {
                if (btn != null && !originalDoorScales.ContainsKey(btn))
                {
                    originalDoorScales[btn] = btn.transform.localScale;
                }
            }

            if (doorButtons.Count > 0)
            {
                selectedDoorIndex = Mathf.Clamp(selectedDoorIndex, 0, doorButtons.Count - 1);
            }
        }

        private void UpdateDoorSelectionHighlight()
        {
            if (doorButtons.Count == 0)
            {
                RefreshDoorButtons();
                if (doorButtons.Count == 0) return;
            }

            for (int i = 0; i < doorButtons.Count; i++)
            {
                var btn = doorButtons[i];
                if (btn == null) continue;

                bool isSelected = (i == selectedDoorIndex);

                if (!originalDoorScales.TryGetValue(btn, out Vector3 baseScale))
                {
                    baseScale = btn.transform.localScale;
                    originalDoorScales[btn] = baseScale;
                }

                // Tăng nhẹ kích cỡ (+0.08f) khi được chọn để viền xanh nổi bật, dễ nhìn thấy; trả về kích thước gốc khi không chọn
                btn.transform.localScale = isSelected
                    ? new Vector3(baseScale.x + 0.08f, baseScale.y + 0.08f, baseScale.z)
                    : baseScale;

                // Điều khiển viền xanh hiển thị chính xác theo hình dạng sprite của nút
                var outline = btn.GetComponent<Outline>();
                if (outline == null)
                {
                    outline = btn.gameObject.AddComponent<Outline>();
                }
                if (outline != null)
                {
                    outline.enabled = isSelected;
                    outline.effectColor = new Color(0f, 0.95f, 1f, 1f); // Neon Cyan phát sáng
                    outline.effectDistance = new Vector2(2f, 2f);
                }

                if (isSelected)
                {
                    btn.Select();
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

                // Hiệu ứng nháy đổi màu viền sang xanh lá báo hoàn tất thao tác
                var outline = targetBtn.GetComponent<Outline>();
                if (outline != null)
                {
                    outline.effectColor = new Color(0.2f, 1f, 0.4f, 1f);
                    CancelInvoke(nameof(ResetSelectedOutlineColor));
                    Invoke(nameof(ResetSelectedOutlineColor), 0.25f);
                }
            }
        }

        private void ResetSelectedOutlineColor()
        {
            if (doorButtons.Count > 0 && selectedDoorIndex >= 0 && selectedDoorIndex < doorButtons.Count)
            {
                var currentBtn = doorButtons[selectedDoorIndex];
                if (currentBtn != null)
                {
                    var outline = currentBtn.GetComponent<Outline>();
                    if (outline != null)
                    {
                        outline.effectColor = new Color(0f, 0.95f, 1f, 1f);
                    }
                }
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
                case 4: return "ĐIỀU KHIỂN ROBOT";
                default: return "MENU";
            }
        }

        #region Robot Control Navigation

        private int _selectedRobotIndex = 0;
        private int _selectedAvailablePathIndex = 0;
        private float _nextRobotDisplayRefreshTime = 0f;

        private NPCRobotManager GetRobotManager()
        {
            var mgr = NPCRobotManager.Instance;
            if (mgr == null)
            {
                mgr = Object.FindAnyObjectByType<NPCRobotManager>();
            }
            return mgr;
        }

        private List<NPCRobot> GetRobotsList(NPCRobotManager mgr)
        {
            if (mgr != null)
            {
                if (mgr.Robots == null || mgr.Robots.Count == 0)
                {
                    mgr.RefreshAllLists();
                }
                if (mgr.Robots != null && mgr.Robots.Count > 0)
                {
                    return new List<NPCRobot>(mgr.Robots);
                }
            }

            var sceneRobots = Object.FindObjectsByType<NPCRobot>(FindObjectsSortMode.None);
            return sceneRobots != null ? new List<NPCRobot>(sceneRobots) : new List<NPCRobot>();
        }

        private List<NPCRobotPath> GetAvailablePaths(NPCRobot robot, NPCRobotManager mgr)
        {
            if (robot == null) return new List<NPCRobotPath>();
            if (mgr != null)
            {
                return mgr.GetAvailablePathsForRobot(robot);
            }

            var allPaths = Object.FindObjectsByType<NPCRobotPath>(FindObjectsSortMode.None);
            var list = new List<NPCRobotPath>();
            if (allPaths != null)
            {
                foreach (var p in allPaths)
                {
                    if (p != null && p != robot.CurrentPath)
                    {
                        list.Add(p);
                    }
                }
            }
            return list;
        }

        private void HandleRobotControlInput(Keyboard kb)
        {
            var mgr = GetRobotManager();
            var robots = GetRobotsList(mgr);

            if (robots == null || robots.Count == 0)
            {
                if (Time.time >= _nextRobotDisplayRefreshTime)
                {
                    _nextRobotDisplayRefreshTime = Time.time + 1.0f;
                    UpdateRobotControlDisplay();
                }
                return;
            }

            // [Q] / [E]: Chuyển đổi chọn Robot
            if (kb.qKey.wasPressedThisFrame)
            {
                _selectedRobotIndex = (_selectedRobotIndex - 1 + robots.Count) % robots.Count;
                _selectedAvailablePathIndex = 0;
                UpdateRobotControlDisplay();
            }
            else if (kb.eKey.wasPressedThisFrame)
            {
                _selectedRobotIndex = (_selectedRobotIndex + 1) % robots.Count;
                _selectedAvailablePathIndex = 0;
                UpdateRobotControlDisplay();
            }

            _selectedRobotIndex = Mathf.Clamp(_selectedRobotIndex, 0, robots.Count - 1);
            var currentRobot = robots[_selectedRobotIndex];
            var availablePaths = GetAvailablePaths(currentRobot, mgr);

            // [J] / [L]: Chọn chuyển đổi tuyến đường khả dụng
            if (availablePaths.Count > 0)
            {
                if (kb.jKey.wasPressedThisFrame)
                {
                    _selectedAvailablePathIndex = (_selectedAvailablePathIndex - 1 + availablePaths.Count) % availablePaths.Count;
                    UpdateRobotControlDisplay();
                }
                else if (kb.lKey.wasPressedThisFrame)
                {
                    _selectedAvailablePathIndex = (_selectedAvailablePathIndex + 1) % availablePaths.Count;
                    UpdateRobotControlDisplay();
                }
                else if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                {
                    SelectAndDispatchPath(_selectedAvailablePathIndex);
                }
            }

            if (Time.time >= _nextRobotDisplayRefreshTime)
            {
                _nextRobotDisplayRefreshTime = Time.time + 0.5f;
                UpdateRobotControlDisplay();
            }
        }

        private void SelectAndDispatchPath(int candidateIndex)
        {
            var mgr = GetRobotManager();
            var robots = GetRobotsList(mgr);
            if (robots == null || robots.Count == 0) return;

            _selectedRobotIndex = Mathf.Clamp(_selectedRobotIndex, 0, robots.Count - 1);
            var currentRobot = robots[_selectedRobotIndex];
            var availablePaths = GetAvailablePaths(currentRobot, mgr);

            if (candidateIndex < 0 || candidateIndex >= availablePaths.Count) return;

            _selectedAvailablePathIndex = candidateIndex;
            var targetPath = availablePaths[candidateIndex];

            // Gửi lệnh điều động Robot chuyển sang path mới thông qua NPC_Finding_Path
            if (mgr != null)
            {
                mgr.RequestAssignRobotPath(_selectedRobotIndex, candidateIndex);
            }
            else
            {
                currentRobot.AssignNewPath(targetPath);
            }

            LogMessage($"[DCA] Đã điều động '{currentRobot.RobotName}' đi vào NPC_Finding_Path để đến '{targetPath.PathName}'!");
            UpdateRobotControlDisplay();
        }

        public void UpdateRobotControlDisplay()
        {
            var mgr = GetRobotManager();
            var robots = GetRobotsList(mgr);

            if (textRobotControlStatus == null && viewRobotControl != null)
            {
                textRobotControlStatus = viewRobotControl.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            if (textRobotControlStatus == null) return;

            if (robots == null || robots.Count == 0)
            {
                System.Text.StringBuilder sbEmpty = new System.Text.StringBuilder();
                sbEmpty.AppendLine("<size=120%><b><color=#00F0FF>=== BẢNG ĐIỀU ĐỘNG NPC_ROBOT CHIẾN THUẬT ===</color></b></size>");
                sbEmpty.AppendLine("<color=#88CCFF>[DCA TACTICAL COMMAND CONSOLE]</color>");
                sbEmpty.AppendLine("──────────────────────────────────────────");
                sbEmpty.AppendLine("<color=#FFCC00><b>[TRẠNG THÁI] CHƯA PHÁT HIỆN NPC_ROBOT TRONG KHU VỰC</b></color>");
                sbEmpty.AppendLine("<color=#D0D7DE>Hiện tại chưa có Robot tuần tra nào đang hoạt động trên bản đồ.</color>");
                sbEmpty.AppendLine("<color=#888888>(Các Robot tuần tra đang ở trạm sạc hoặc chưa được kích hoạt)</color>");
                sbEmpty.AppendLine("──────────────────────────────────────────");
                sbEmpty.AppendLine("<color=#00FF88><b>HƯỚNG DẪN THAO TÁC ĐIỀU KHIỂN:</b></color>");
                sbEmpty.AppendLine("• <b>[Q] / [E]</b>    : Chuyển đổi chọn Robot mục tiêu");
                sbEmpty.AppendLine("• <b>[J] / [L]</b>    : Chọn tuyến đường di chuyển đích");
                sbEmpty.AppendLine("• <b>[SPACE]</b>     : Phát lệnh Robot chuyển tuyến tuần tra");
                sbEmpty.AppendLine("──────────────────────────────────────────");
                sbEmpty.AppendLine("<size=80%><color=#6688AA>Hệ thống tự động đồng bộ khi Robot xuất hiện trong cơ sở.</color></size>");
                textRobotControlStatus.text = sbEmpty.ToString();
                return;
            }

            _selectedRobotIndex = Mathf.Clamp(_selectedRobotIndex, 0, robots.Count - 1);
            var robot = robots[_selectedRobotIndex];
            var availablePaths = GetAvailablePaths(robot, mgr);

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("<size=120%><b><color=#00F0FF>=== BẢNG ĐIỀU ĐỘNG NPC_ROBOT CHIẾN THUẬT ===</color></b></size>");
            sb.AppendLine("<color=#88CCFF>[DCA TACTICAL COMMAND CONSOLE]</color>");
            sb.AppendLine($"Robot [{_selectedRobotIndex + 1}/{robots.Count}]: <b><color=#FFFF00>{robot.RobotName}</color></b> (Bấm [Q]/[E] để đổi)");
            sb.AppendLine($"Trạng thái: <b>{robot.CurrentState}</b> | Hồi chiêu: <b>{(robot.IsInCooldown ? $"{Mathf.CeilToInt(robot.RemainingCooldown)}s" : "<color=#00FF88>SẴN SÀNG</color>")}</b>");
            sb.AppendLine($"Tuyến hiện tại: <b><color=#FF9900>{(robot.CurrentPath != null ? robot.CurrentPath.PathName : "Chưa có")}</color></b>");
            sb.AppendLine("──────────────────────────────────────────");
            sb.AppendLine("<color=#00FFFF>CHỌN TUYẾN ĐƯỜNG ĐIỀU ĐỘNG (ĐÃ LOẠI TRỪ TUYẾN ĐANG ĐỨNG):</color>");

            if (availablePaths.Count == 0)
            {
                sb.AppendLine("<color=#AAAAAA>(Không có tuyến đường thay thế khả dụng)</color>");
            }
            else
            {
                for (int i = 0; i < availablePaths.Count; i++)
                {
                    var p = availablePaths[i];
                    bool isCursor = (i == _selectedAvailablePathIndex);
                    string prefix = isCursor ? "► <color=#00FF88><b>" : "   <color=#FFFFFF>";
                    string suffix = isCursor ? "</b></color>" : "</color>";
                    float dist = Vector3.Distance(robot.transform.position, p.transform.position);
                    sb.AppendLine($"{prefix}Tuyến {i + 1}: {p.PathName} (~{dist:F0}m){suffix}");
                }
            }

            sb.AppendLine("──────────────────────────────────────────");
            sb.AppendLine("<size=85%><color=#88CCFF>[J]/[L]: Chọn tuyến đích → [SPACE]: Xác nhận điều động.</color></size>");

            textRobotControlStatus.text = sb.ToString();
        }

        #endregion

        private void LogMessage(string msg)
        {
            if (textSystemLog != null)
            {
                textSystemLog.text = msg;
                textSystemLog.gameObject.SetActive(true);
            }
        }
    }
}
