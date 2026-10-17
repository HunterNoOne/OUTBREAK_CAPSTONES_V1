using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Outbreak.Game;
using Outbreak.Interaction;
using Outbreak.UI;
using Outbreak.WireTask;
using Outbreak.PasswordDoor;
using OUTBREAK.DCA;

namespace Outbreak.Editor
{
    public class PowerAndActsSetupWizard : EditorWindow
    {
        private Vector2 _scrollPos;

        [MenuItem("Outbreak/⚡ Lưới Điện & 4 Hồi/Thiết Lập Hệ Thống (Setup Wizard)", false, 10)]
        public static void OpenWindow()
        {
            var window = GetWindow<PowerAndActsSetupWizard>("Cấu Hình Lưới Điện & 4 Hồi");
            window.minSize = new Vector2(500, 650);
            window.Show();
        }

        private void OnGUI()
        {
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
            try
            {
                DrawContent();
            }
            finally
            {
                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawContent()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUI.contentColor = Color.cyan;
            EditorGUILayout.LabelField("⚡ WIZARD THIẾT LẬP LƯỚI ĐIỆN & TIẾN TRÌNH 4 HỒI", EditorStyles.boldLabel);
            GUI.contentColor = Color.white;
            EditorGUILayout.LabelField("Công cụ tự động hóa việc khởi tạo, liên kết và kiểm tra hệ thống theo chuẩn GDD 7.0.", EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(10);

            // ── NÚT TỔNG: 1-CLICK SETUP TOÀN BỘ ───────────────────────────────────
            GUI.backgroundColor = new Color(0.3f, 1f, 0.5f);
            if (GUILayout.Button("🚀 [1-CLICK] TỰ ĐỘNG THIẾT LẬP TOÀN BỘ HỆ THỐNG TRONG SCENE", GUILayout.Height(40)))
            {
                try
                {
                    RunFullSetup();
                }
                catch (System.Exception ex)
                {
                    Debug.LogException(ex);
                    EditorUtility.DisplayDialog("Lỗi Thiết Lập", ex.Message, "OK");
                }
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.Space(15);
            EditorGUILayout.LabelField("🛠️ CÁC BƯỚC THIẾT LẬP CHI TIẾT (TÙY CHỈNH TỪNG PHẦN)", EditorStyles.boldLabel);

            // ── BƯỚC 1: POWER GRID MANAGER ──
            DrawStepBox("Bước 1: Quản Lý Nguồn Điện Chính (PowerGridManager)",
                "Tạo hoặc kiểm tra [PowerGridManager] trong Scene để quản lý Máy phát điện chính, Máy biến áp chính và Biến áp phụ.",
                "⚡ Thiết Lập PowerGridManager", () => SetupPowerGridManager());

            // ── BƯỚC 2: TASKLIST UI (HEADER & TIMER) ──
            DrawStepBox("Bước 2: Bảng Nhiệm Vụ & Đồng Hồ (TaskListUI)",
                "Tự động thêm tiêu đề Hồi (e.g. HỒI 1: KHÔI PHỤC LƯỚI ĐIỆN) và đồng hồ đếm ngược 25:00 vào TaskListUI trên Canvas.",
                "📋 Nâng Cấp TaskListUI (Header + Timer)", () => UpgradeTaskListUI());

            // ── BƯỚC 3: CÁC PHÒNG ĐIỆN (ROOM POWER ZONES) ──
            DrawStepBox("Bước 3: Vùng Điện Từng Phòng (RoomPowerZones)",
                "Tạo các vùng quản lý điện cho 3 phòng trọng tâm: Phòng Đông Lạnh, Phòng Kỹ Thuật (yêu cầu biến áp phụ) và Phòng Pha Chế.",
                "🏢 Tạo Các RoomPowerZone Trọng Tâm", () => SetupKeyRoomPowerZones());

            // ── BƯỚC 4: GẮN NHÃN HỒI (AUTO-TAG TASKS) ──
            DrawStepBox("Bước 4: Gắn Nhãn Hồi Cho Mọi Nhiệm Vụ (Auto-Tag Tasks)",
                "Tự động gán assignedAct (Hồi 1, Hồi 2, Hồi 3, Sơ tán) và category (Mục tiêu chính / Hạ tầng E-Box) vào Inspector của toàn bộ GameTaskObjects trong Scene để mở rộng dễ dàng.",
                "🏷️ Tự Động Gắn Nhãn Tasks Theo Hồi", () => AutoTagAllTasksInScene());

            EditorGUILayout.Space(15);

            // ── DIAGNOSTICS & STATUS ─────────────────────────────────────────────
            EditorGUILayout.LabelField("🔍 KIỂM TRA TRẠNG THÁI HIỆN TẠI TRONG SCENE", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            DrawDiagnostics();
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(10);
        }

        private void DrawStepBox(string title, string description, string buttonText, System.Action onAction)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(description, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(3);

            GUI.backgroundColor = new Color(0.9f, 0.95f, 1f);
            if (GUILayout.Button(buttonText, GUILayout.Height(28)))
            {
                try
                {
                    onAction?.Invoke();
                }
                catch (System.Exception ex)
                {
                    Debug.LogException(ex);
                    EditorUtility.DisplayDialog("Lỗi Thiết Lập", ex.Message, "OK");
                }
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(5);
        }

        // ──────────────────────────────────────────────────────────────────────────
        // 1. RUN FULL SETUP
        // ──────────────────────────────────────────────────────────────────────────
        public static void RunFullSetup()
        {
            SetupPowerGridManager();
            UpgradeTaskListUI();
            SetupKeyRoomPowerZones();
            AutoTagAllTasksInScene();

            EditorUtility.DisplayDialog(
                "Thiết Lập Thành Công!",
                "Đã hoàn thành thiết lập tự động trong Scene:\n\n" +
                "1. PowerGridManager đã sẵn sàng & liên kết nguồn điện.\n" +
                "2. TaskListUI đã có Tiêu Đề Hồi và Đồng Hồ 25:00.\n" +
                "3. 3 Phòng điện chính (Đông Lạnh, Kỹ Thuật, Pha Chế) đã được khởi tạo.\n" +
                "4. Toàn bộ GameTaskObjects trong Scene đã được gán nhãn Hồi & Phân Loại chuẩn xác.\n\n" +
                "💡 Tiếp theo: Bạn chỉ cần chọn đèn của từng phòng trong Hierarchy rồi bấm nút 'Gán Các Đèn Đang Chọn' trên Inspector của RoomPowerZone!",
                "Tuyệt vời");
        }

        // ──────────────────────────────────────────────────────────────────────────
        // 2. SETUP POWER GRID MANAGER
        // ──────────────────────────────────────────────────────────────────────────
        public static PowerGridManager SetupPowerGridManager()
        {
            var pgm = Object.FindFirstObjectByType<PowerGridManager>();
            if (pgm == null)
            {
                var go = new GameObject("[PowerGridManager]");
                pgm = go.AddComponent<PowerGridManager>();
                Undo.RegisterCreatedObjectUndo(go, "Create PowerGridManager");
                Debug.Log("<color=#00FFA3>[Setup] Đã tạo mới [PowerGridManager] trong Scene!</color>");
            }
            else
            {
                Debug.Log("<color=#FFFF55>[Setup] PowerGridManager đã tồn tại trong Scene.</color>");
            }

            // Tự động tìm và serialize các liên kết
            SerializedObject so = new SerializedObject(pgm);
            var mainGenProp = so.FindProperty("mainGenerator");
            var mainTransProp = so.FindProperty("mainTransformer");
            var mainTransformersProp = so.FindProperty("mainTransformers");
            var secRegProp = so.FindProperty("secondaryRegulator");

            // 1. Máy cấp điện (FuelGeneratorInteractable)
            var fuelGen = Object.FindFirstObjectByType<FuelGeneratorInteractable>(FindObjectsInactive.Include);
            if (fuelGen != null)
            {
                mainGenProp.objectReferenceValue = fuelGen;
                var gto = fuelGen.GetComponent<GameTaskObject>();
                if (gto != null)
                {
                    SerializedObject gtoSo = new SerializedObject(gto);
                    var dispProp = gtoSo.FindProperty("displayName");
                    if (dispProp != null && string.IsNullOrEmpty(dispProp.stringValue))
                        dispProp.stringValue = "Máy cấp điện";
                    var mandProp = gtoSo.FindProperty("isMandatory");
                    if (mandProp != null) mandProp.boolValue = true;
                    gtoSo.ApplyModifiedProperties();
                }
            }

            // 2. Các máy biến áp / máy phát Hồi 1 (Máy 1 & Máy 2)
            var allTasks = Object.FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var puzzles = Object.FindObjectsByType<Outbreak.Interaction.GeneratorPuzzle.GeneratorPuzzleInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            if (mainTransformersProp != null)
            {
                mainTransformersProp.ClearArray();
                foreach (var pz in puzzles)
                {
                    string pzName = pz.gameObject.name.ToLower();
                    if (!pzName.Contains("số 3") && !pzName.Contains("điều áp") && !pzName.Contains("regulator"))
                    {
                        var taskObj = pz.GetComponent<GameTaskObject>();
                        if (taskObj != null)
                        {
                            int idx = mainTransformersProp.arraySize;
                            mainTransformersProp.InsertArrayElementAtIndex(idx);
                            mainTransformersProp.GetArrayElementAtIndex(idx).objectReferenceValue = taskObj;

                            if (mainTransProp.objectReferenceValue == null)
                                mainTransProp.objectReferenceValue = taskObj;
                        }
                    }
                }
            }

            // 3. Máy Điều Áp (Phòng Kỹ Thuật - Hồi 2): Tìm Máy 3 hoặc máy điều áp
            GameTaskObject regObj = null;
            foreach (var t in allTasks)
            {
                string n = (t.displayName + " " + t.gameObject.name).ToLower();
                if (n.Contains("điều áp") || n.Contains("regulator") || n.Contains("số 3"))
                {
                    regObj = t;
                    break;
                }
            }

            if (regObj == null)
            {
                foreach (var pz in puzzles)
                {
                    if (pz.gameObject.name.ToLower().Contains("số 3"))
                    {
                        regObj = pz.GetComponent<GameTaskObject>();
                        break;
                    }
                }
            }

            if (regObj != null)
            {
                regObj.gameObject.SetActive(true);
                SerializedObject regSo = new SerializedObject(regObj);
                var dispProp = regSo.FindProperty("displayName");
                if (dispProp != null && (string.IsNullOrEmpty(dispProp.stringValue) || dispProp.stringValue.Contains("số 3")))
                    dispProp.stringValue = "Máy Điều Áp (Phòng Kỹ Thuật)";
                var mandProp = regSo.FindProperty("isMandatory");
                if (mandProp != null) mandProp.boolValue = true;
                regSo.ApplyModifiedProperties();

                var pzComp = regObj.GetComponent<Outbreak.Interaction.GeneratorPuzzle.GeneratorPuzzleInteractable>();
                if (pzComp != null) pzComp.enabled = true;

                secRegProp.objectReferenceValue = regObj;
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(pgm);
            Debug.Log("<color=#00FFA3>[Setup] Đã liên kết chuỗi nguồn điện: Máy cấp điện -> Biến áp Hồi 1 -> Máy điều áp Kỹ Thuật!</color>");

            Selection.activeGameObject = pgm.gameObject;
            return pgm;
        }

        // ──────────────────────────────────────────────────────────────────────────
        // 3. UPGRADE TASKLIST UI
        // ──────────────────────────────────────────────────────────────────────────
        public static void UpgradeTaskListUI()
        {
            var taskList = Object.FindFirstObjectByType<TaskListUI>();
            if (taskList == null)
            {
                Debug.LogWarning("[Setup] Không tìm thấy TaskListUI trong Scene. Hãy tạo TaskListUI trước (Outbreak/UI/Tạo TaskListUI Tự Động).");
                return;
            }

            SerializedObject so = new SerializedObject(taskList);
            var actTitleProp = so.FindProperty("actTitleText");
            var timerProp = so.FindProperty("timerText");

            Transform rootT = taskList.transform;

            // 1. Tìm hoặc tạo ActTitleText
            Transform actTitleT = rootT.Find("ActTitleHeader");
            TextMeshProUGUI actTmp = null;
            if (actTitleT != null)
            {
                actTmp = actTitleT.GetComponent<TextMeshProUGUI>();
                if (actTmp == null)
                    actTmp = actTitleT.gameObject.AddComponent<TextMeshProUGUI>();
            }
            else
            {
                GameObject actGo = new GameObject("ActTitleHeader", typeof(RectTransform), typeof(TextMeshProUGUI));
                Undo.RegisterCreatedObjectUndo(actGo, "Create Act Title Header");
                actGo.transform.SetParent(rootT, false);

                RectTransform rt = actGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(1, 1);
                rt.pivot = new Vector2(0.5f, 1);
                rt.anchoredPosition = new Vector2(0, 0);
                rt.sizeDelta = new Vector2(0, 32);

                actTmp = actGo.GetComponent<TextMeshProUGUI>();
                actTmp.text = "[ HỒI 1: KHÔI PHỤC LƯỚI ĐIỆN ]";
                actTmp.fontSize = 17;
                actTmp.fontStyle = FontStyles.Bold;
                actTmp.alignment = TextAlignmentOptions.Center;
                actTmp.color = new Color(0.2f, 1f, 0.8f); // Cyan neon
            }
            actTitleProp.objectReferenceValue = actTmp;

            // 2. Tìm hoặc tạo TimerText
            Transform timerT = rootT.Find("MatchTimerText");
            TextMeshProUGUI timerTmp = null;
            if (timerT != null)
            {
                timerTmp = timerT.GetComponent<TextMeshProUGUI>();
                if (timerTmp == null)
                    timerTmp = timerT.gameObject.AddComponent<TextMeshProUGUI>();
            }
            else
            {
                GameObject timerGo = new GameObject("MatchTimerText", typeof(RectTransform), typeof(TextMeshProUGUI));
                Undo.RegisterCreatedObjectUndo(timerGo, "Create Match Timer Header");
                timerGo.transform.SetParent(rootT, false);

                RectTransform rt = timerGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(1, 1);
                rt.pivot = new Vector2(0.5f, 1);
                rt.anchoredPosition = new Vector2(0, -32);
                rt.sizeDelta = new Vector2(0, 24);

                timerTmp = timerGo.GetComponent<TextMeshProUGUI>();
                timerTmp.text = "⏱️ THỜI GIAN CÒN LẠI: 25:00";
                timerTmp.fontSize = 14;
                timerTmp.fontStyle = FontStyles.Bold;
                timerTmp.alignment = TextAlignmentOptions.Center;
                timerTmp.color = new Color(1f, 0.9f, 0.4f); // Vàng ấm
            }
            timerProp.objectReferenceValue = timerTmp;

            // Đẩy phần ScrollView xuống để không bị header đè lên
            Transform scrollT = rootT.Find("Scroll View");
            if (scrollT != null)
            {
                RectTransform srt = scrollT.GetComponent<RectTransform>();
                if (srt != null)
                {
                    srt.offsetMax = new Vector2(0, -60); // Chừa 60px cho 2 dòng header
                }
            }

            so.ApplyModifiedProperties();
            if (PrefabUtility.IsPartOfPrefabInstance(taskList.gameObject))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(taskList);
            }
            EditorUtility.SetDirty(taskList);
            Debug.Log("<color=#00FFA3>[Setup] Đã nâng cấp TaskListUI với Tiêu Đề Hồi và Đồng Hồ 25:00!</color>");
        }

        // ──────────────────────────────────────────────────────────────────────────
        // 4. SETUP KEY ROOM POWER ZONES
        // ──────────────────────────────────────────────────────────────────────────
        public static void SetupKeyRoomPowerZones()
        {
            // Tạo thư mục cha để gọn gàng Hierarchy
            var root = GameObject.Find("--- [ROOM POWER ZONES] ---");
            if (root == null)
            {
                root = new GameObject("--- [ROOM POWER ZONES] ---");
                Undo.RegisterCreatedObjectUndo(root, "Create Room Power Zones Root");
            }

            CreateOrUpdateZone(root.transform, "RoomPowerZone_ColdStorage", "Phòng Đông Lạnh (Cold Storage)", false, RoomPowerZone.OutageEffect.TurnOff);
            CreateOrUpdateZone(root.transform, "RoomPowerZone_TechRoom", "Phòng Kỹ Thuật (Tech Room)", true, RoomPowerZone.OutageEffect.TurnOff);
            CreateOrUpdateZone(root.transform, "RoomPowerZone_VaccineLab", "Phòng Pha Chế (Vaccine Lab)", false, RoomPowerZone.OutageEffect.TurnOff);

            Debug.Log("<color=#00FFA3>[Setup] Đã khởi tạo xong các RoomPowerZone cho 3 phòng trọng tâm!</color>");
        }

        private static void CreateOrUpdateZone(Transform parent, string goName, string displayName, bool reqSecondary, RoomPowerZone.OutageEffect effect)
        {
            var existing = GameObject.Find(goName);
            RoomPowerZone zone;
            if (existing == null)
            {
                var go = new GameObject(goName);
                go.transform.SetParent(parent);
                zone = go.AddComponent<RoomPowerZone>();
                Undo.RegisterCreatedObjectUndo(go, $"Create {goName}");
            }
            else
            {
                zone = existing.GetComponent<RoomPowerZone>() ?? existing.AddComponent<RoomPowerZone>();
            }

            SerializedObject so = new SerializedObject(zone);
            var roomDisplayProp = so.FindProperty("roomDisplayName");
            if (roomDisplayProp != null) roomDisplayProp.stringValue = displayName;

            var roomIDProp = so.FindProperty("roomID");
            if (roomIDProp != null) roomIDProp.stringValue = goName.Replace("RoomPowerZone_", "");

            var reqProp = so.FindProperty("requiresSecondaryRegulator");
            if (reqProp != null) reqProp.boolValue = reqSecondary;

            var unpoweredProp = so.FindProperty("whenUnpowered");
            if (unpoweredProp != null) unpoweredProp.enumValueIndex = (int)effect;

            // Tự động tìm 2 E-Box gần nhất nếu chưa gán
            var eBox1Prop = so.FindProperty("eBox1");
            var eBox2Prop = so.FindProperty("eBox2");
            if (eBox1Prop != null && eBox2Prop != null)
            {
                if (eBox1Prop.objectReferenceValue == null || eBox2Prop.objectReferenceValue == null)
                {
                    var allEBoxes = Object.FindObjectsByType<EBoxInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    if (allEBoxes.Length > 0)
                    {
                        System.Array.Sort(allEBoxes, (a, b) =>
                            Vector3.Distance(zone.transform.position, a.transform.position)
                            .CompareTo(Vector3.Distance(zone.transform.position, b.transform.position)));

                        if (eBox1Prop.objectReferenceValue == null && allEBoxes.Length > 0)
                            eBox1Prop.objectReferenceValue = allEBoxes[0];
                        if (eBox2Prop.objectReferenceValue == null && allEBoxes.Length > 1)
                            eBox2Prop.objectReferenceValue = allEBoxes[1];
                    }
                }
            }

            // Tự động tìm Cửa và Bảng mã nếu chưa gán
            var allDoors = Object.FindObjectsByType<BioAutoDoorController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var doorsList = zone.RoomDoors;
            if (doorsList != null && allDoors.Length > 0)
            {
                foreach (var d in allDoors)
                {
                    if (Vector3.Distance(zone.transform.position, d.transform.position) <= 20f)
                    {
                        if (!doorsList.Contains(d)) doorsList.Add(d);
                    }
                }
            }

            var roomDoorProp = so.FindProperty("roomDoor");
            if (roomDoorProp != null && roomDoorProp.objectReferenceValue == null && allDoors.Length > 0)
            {
                System.Array.Sort(allDoors, (a, b) =>
                    Vector3.Distance(zone.transform.position, a.transform.position)
                    .CompareTo(Vector3.Distance(zone.transform.position, b.transform.position)));
                roomDoorProp.objectReferenceValue = allDoors[0];
                if (doorsList != null && !doorsList.Contains(allDoors[0])) doorsList.Add(allDoors[0]);
            }

            var passwordBoardProp = so.FindProperty("passwordBoard");
            if (reqSecondary && passwordBoardProp != null && passwordBoardProp.objectReferenceValue == null)
            {
                var allBoards = Object.FindObjectsByType<DoorPasswordBoard>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (allBoards.Length > 0)
                {
                    System.Array.Sort(allBoards, (a, b) =>
                        Vector3.Distance(zone.transform.position, a.transform.position)
                        .CompareTo(Vector3.Distance(zone.transform.position, b.transform.position)));
                    passwordBoardProp.objectReferenceValue = allBoards[0];
                }
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(zone);
        }

        // ──────────────────────────────────────────────────────────────────────────
        // 5. AUTO-TAG ALL TASKS IN SCENE
        // ──────────────────────────────────────────────────────────────────────────
        public static void AutoTagAllTasksInScene()
        {
            var allTasks = Object.FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int count = 0;

            foreach (var t in allTasks)
            {
                if (t == null) continue;
                SerializedObject so = new SerializedObject(t);
                var catProp = so.FindProperty("category");
                var actProp = so.FindProperty("assignedAct");

                string n = (t.displayName + " " + t.gameObject.name).ToLower();

                // 1. Hạ tầng E-Box
                if (n.Contains("e-box") || n.Contains("ebox") || n.Contains("dây điện") || n.Contains("hộp điện") || t.GetComponent<Outbreak.WireTask.EBoxInteraction>() != null)
                {
                    if (catProp != null) catProp.enumValueIndex = (int)TaskCategory.RoomInfrastructure;
                    if (actProp != null) actProp.enumValueIndex = (int)MatchAct.All;
                }
                else
                {
                    if (catProp != null) catProp.enumValueIndex = (int)TaskCategory.MainObjective;

                    if (n.Contains("cấp điện") || n.Contains("phát điện") || n.Contains("biến áp") || n.Contains("fuel") || n.Contains("transformer") || n.Contains("generator"))
                    {
                        if (n.Contains("số 3") || n.Contains("điều áp") || n.Contains("regulator"))
                        {
                            if (actProp != null) actProp.enumValueIndex = (int)MatchAct.Act2_Labs;
                        }
                        else
                        {
                            if (actProp != null) actProp.enumValueIndex = (int)MatchAct.Act1_Power;
                        }
                    }
                    else if (n.Contains("đông lạnh") || n.Contains("kỹ thuật") || n.Contains("điều áp") || n.Contains("regulator") || n.Contains("phân tích") || n.Contains("mật khẩu") || n.Contains("tài liệu") || n.Contains("số 3"))
                    {
                        if (actProp != null) actProp.enumValueIndex = (int)MatchAct.Act2_Labs;
                    }
                    else if (n.Contains("pha chế") || n.Contains("vaccine") || n.Contains("tổng hợp"))
                    {
                        if (actProp != null) actProp.enumValueIndex = (int)MatchAct.Act3_Vaccine;
                    }
                    else if (n.Contains("sơ tán") || n.Contains("bãi đáp") || n.Contains("helipad"))
                    {
                        if (actProp != null) actProp.enumValueIndex = (int)MatchAct.Evacuation;
                    }
                }

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(t);
                count++;
            }

            Debug.Log($"<color=#00FFA3>[Setup] Đã tự động gắn nhãn (Auto-Tag) cho {count} GameTaskObject trong Scene!</color>");
        }

        // ──────────────────────────────────────────────────────────────────────────
        // 6. DIAGNOSTICS & SYSTEM VALIDATION
        // ──────────────────────────────────────────────────────────────────────────
        private void DrawDiagnostics()
        {
            // 1. PowerGridManager
            var pgm = Object.FindFirstObjectByType<PowerGridManager>();
            DrawStatusRow("PowerGridManager", pgm != null, pgm != null ? "Sẵn sàng" : "Chưa có trong Scene! (Bấm Bước 1)");

            // 2. TaskListUI
            var taskList = Object.FindFirstObjectByType<TaskListUI>();
            bool taskListReady = false;
            string taskListMsg = "Chưa có TaskListUI";
            if (taskList != null)
            {
                SerializedObject so = new SerializedObject(taskList);
                bool hasAct = so.FindProperty("actTitleText").objectReferenceValue != null;
                bool hasTimer = so.FindProperty("timerText").objectReferenceValue != null;
                taskListReady = hasAct && hasTimer;
                taskListMsg = taskListReady ? "Đầy đủ Header & Timer" : "Thiếu Header hoặc Timer! (Bấm Bước 2)";
            }
            DrawStatusRow("TaskListUI", taskListReady, taskListMsg);

            // 3. RoomPowerZones
            var zones = Object.FindObjectsByType<RoomPowerZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            bool zonesOk = zones.Length > 0;
            DrawStatusRow("RoomPowerZones", zonesOk, zonesOk ? $"Đã tạo {zones.Length} phòng" : "Chưa có phòng nào (Bấm Bước 3)");

            foreach (var z in zones)
            {
                int lightCount = z.RoomLights?.Count ?? 0;
                int doorCount = z.RoomDoors?.Count ?? 0;
                string lightStatus = lightCount > 0 ? $"{lightCount} đèn" : "<color=#FF8800>0 đèn</color>";
                string doorStatus = doorCount > 0 ? $"{doorCount} cửa" : "<color=#FF8800>0 cửa</color>";
                EditorGUILayout.LabelField($"   • {z.RoomDisplayName}: {lightStatus}, {doorStatus}", EditorStyles.miniLabel);
            }

            // 4. TaskManager
            var tm = Object.FindFirstObjectByType<TaskManager>();
            DrawStatusRow("TaskManager", tm != null, tm != null ? "Sẵn sàng (NetworkBehaviour)" : "Chưa có trong Scene (Thường được NetworkRunner spawn)");
        }

        private void DrawStatusRow(string label, bool ok, string detail)
        {
            EditorGUILayout.BeginHorizontal();
            string icon = ok ? "✅" : "⚠️";
            EditorGUILayout.LabelField($"{icon} {label}:", GUILayout.Width(170));
            GUI.contentColor = ok ? Color.green : new Color(1f, 0.6f, 0.2f);
            EditorGUILayout.LabelField(detail);
            GUI.contentColor = Color.white;
            EditorGUILayout.EndHorizontal();
        }
    }
}
