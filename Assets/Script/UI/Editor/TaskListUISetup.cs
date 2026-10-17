using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using Outbreak.UI;
using System.IO;

namespace Outbreak.EditorTools
{
    public class TaskListUISetup
    {
        [MenuItem("Outbreak/UI/Tạo TaskListUI Tự Động")]
        public static void CreateTaskListUI()
        {
            // 1. Tìm hoặc tạo Canvas
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasGO = new GameObject("Canvas");
                canvas = canvasGO.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasGO.AddComponent<CanvasScaler>();
                canvasGO.AddComponent<GraphicRaycaster>();
            }

            // 2. Tạo Prefab cho TaskEntryUI trước
            GameObject taskEntryPrefab = CreateTaskEntryPrefab();

            // 3. Tạo TaskListUI object
            GameObject taskListGO = new GameObject("TaskListUI_ScrollView");
            taskListGO.transform.SetParent(canvas.transform, false);
            
            RectTransform taskListRect = taskListGO.AddComponent<RectTransform>();
            taskListRect.anchorMin = new Vector2(0, 1);
            taskListRect.anchorMax = new Vector2(0, 1);
            taskListRect.pivot = new Vector2(0, 1);
            taskListRect.anchoredPosition = new Vector2(20, -20);
            taskListRect.sizeDelta = new Vector2(350, 400);

            // Thêm background mờ
            Image bg = taskListGO.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.5f);

            TaskListUI taskListScript = taskListGO.AddComponent<TaskListUI>();

            // 4. Tạo Tiêu Đề Hồi (ActTitleHeader)
            GameObject actHeaderGO = new GameObject("ActTitleHeader", typeof(RectTransform));
            actHeaderGO.transform.SetParent(taskListGO.transform, false);
            RectTransform actHeaderRect = actHeaderGO.GetComponent<RectTransform>();
            actHeaderRect.anchorMin = new Vector2(0, 1);
            actHeaderRect.anchorMax = new Vector2(1, 1);
            actHeaderRect.pivot = new Vector2(0.5f, 1);
            actHeaderRect.anchoredPosition = new Vector2(0, 0);
            actHeaderRect.sizeDelta = new Vector2(0, 30);

            TextMeshProUGUI actTitleTmp = actHeaderGO.AddComponent<TextMeshProUGUI>();
            actTitleTmp.text = "[ HỒI 1: KHÔI PHỤC LƯỚI ĐIỆN ]";
            actTitleTmp.fontSize = 17;
            actTitleTmp.fontStyle = FontStyles.Bold;
            actTitleTmp.alignment = TextAlignmentOptions.Center;
            actTitleTmp.color = new Color(0.2f, 1f, 0.85f); // Cyan neon

            // 4.1 Tạo Đồng Hồ Đếm Ngược (MatchTimerText)
            GameObject timerGO = new GameObject("MatchTimerText", typeof(RectTransform));
            timerGO.transform.SetParent(taskListGO.transform, false);
            RectTransform timerRect = timerGO.GetComponent<RectTransform>();
            timerRect.anchorMin = new Vector2(0, 1);
            timerRect.anchorMax = new Vector2(1, 1);
            timerRect.pivot = new Vector2(0.5f, 1);
            timerRect.anchoredPosition = new Vector2(0, -30);
            timerRect.sizeDelta = new Vector2(0, 24);

            TextMeshProUGUI timerTmp = timerGO.AddComponent<TextMeshProUGUI>();
            timerTmp.text = "⏱️ THỜI GIAN CÒN LẠI: 25:00";
            timerTmp.fontSize = 14;
            timerTmp.fontStyle = FontStyles.Bold;
            timerTmp.alignment = TextAlignmentOptions.Center;
            timerTmp.color = new Color(1f, 0.9f, 0.4f); // Vàng ấm

            // 4.2 Tạo Header (Text tiến độ)
            GameObject headerGO = new GameObject("Header", typeof(RectTransform));
            headerGO.transform.SetParent(taskListGO.transform, false);
            RectTransform headerRect = headerGO.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0, 1);
            headerRect.anchorMax = new Vector2(1, 1);
            headerRect.pivot = new Vector2(0.5f, 1);
            headerRect.anchoredPosition = new Vector2(0, -54);
            headerRect.sizeDelta = new Vector2(0, 26);

            TextMeshProUGUI headerText = headerGO.AddComponent<TextMeshProUGUI>();
            headerText.text = "NHIỆM VỤ";
            headerText.fontSize = 16;
            headerText.fontStyle = FontStyles.Bold;
            headerText.alignment = TextAlignmentOptions.Center;
            headerText.color = Color.white;

            // 5. Tạo Scroll View
            GameObject scrollGO = new GameObject("Scroll View");
            scrollGO.transform.SetParent(taskListGO.transform, false);
            RectTransform scrollRectTransform = scrollGO.AddComponent<RectTransform>();
            scrollRectTransform.anchorMin = new Vector2(0, 0);
            scrollRectTransform.anchorMax = new Vector2(1, 1);
            scrollRectTransform.pivot = new Vector2(0.5f, 0.5f);
            scrollRectTransform.offsetMin = new Vector2(0, 0);
            scrollRectTransform.offsetMax = new Vector2(0, -84); // Cách cụm header 84px

            ScrollRect scrollRect = scrollGO.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 15f;

            // 6. Tạo Viewport
            GameObject viewportGO = new GameObject("Viewport");
            viewportGO.transform.SetParent(scrollGO.transform, false);
            RectTransform viewportRect = viewportGO.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.pivot = new Vector2(0.5f, 1f);
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            
            Image viewportImage = viewportGO.AddComponent<Image>();
            viewportImage.color = new Color(1,1,1,0.01f);
            Mask mask = viewportGO.AddComponent<Mask>();
            mask.showMaskGraphic = false;
            
            scrollRect.viewport = viewportRect;

            // 7. Tạo Content
            GameObject contentGO = new GameObject("Content");
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRect = contentGO.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.pivot = new Vector2(0.5f, 1);
            contentRect.sizeDelta = new Vector2(0, 0);
            contentRect.anchoredPosition = Vector2.zero;

            VerticalLayoutGroup vlg = contentGO.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 10, 10);
            vlg.spacing = 10;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;

            ContentSizeFitter csf = contentGO.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.content = contentRect;

            // Gán reference cho script TaskListUI
            SerializedObject serializedObj = new SerializedObject(taskListScript);
            serializedObj.FindProperty("actTitleText").objectReferenceValue = actTitleTmp;
            serializedObj.FindProperty("timerText").objectReferenceValue = timerTmp;
            serializedObj.FindProperty("counterText").objectReferenceValue = headerText;
            serializedObj.FindProperty("taskListContainer").objectReferenceValue = contentGO.transform;
            serializedObj.FindProperty("taskEntryPrefab").objectReferenceValue = taskEntryPrefab;
            serializedObj.ApplyModifiedProperties();

            Undo.RegisterCreatedObjectUndo(taskListGO, "Create TaskList UI");
            Selection.activeGameObject = taskListGO;
            Debug.Log("[Setup] Đã tạo thành công UI TaskList hỗ trợ Scroll cuộn!");
        }

        private static GameObject CreateTaskEntryPrefab()
        {
            string folderPath = "Assets/Prefabs/UI";
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            string prefabPath = folderPath + "/TaskEntryUI_Auto.prefab";
            GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (existingPrefab != null)
            {
                return existingPrefab; // Đã có rồi thì dùng lại
            }

            // Tạo cấu trúc TaskEntryUI
            GameObject entryGO = new GameObject("TaskEntryUI");
            RectTransform rect = entryGO.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(300, 40);

            HorizontalLayoutGroup hlg = entryGO.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(5, 5, 5, 5);
            hlg.spacing = 10;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlHeight = true;
            hlg.childControlWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childForceExpandWidth = false;

            TaskEntryUI entryScript = entryGO.AddComponent<TaskEntryUI>();

            // 1. Checkmark
            GameObject checkGO = new GameObject("Checkmark");
            checkGO.transform.SetParent(entryGO.transform, false);
            Image checkImg = checkGO.AddComponent<Image>();
            checkImg.color = Color.green; // Tạm dùng màu xanh lá làm dấu tích
            checkGO.GetComponent<RectTransform>().sizeDelta = new Vector2(25, 25);
            checkGO.SetActive(false); // Ẩn mặc định

            // 2. Icon
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(entryGO.transform, false);
            Image iconImg = iconGO.AddComponent<Image>();
            iconImg.color = Color.white;
            iconGO.GetComponent<RectTransform>().sizeDelta = new Vector2(30, 30);
            iconGO.SetActive(false);

            // 3. Name Text
            GameObject textGO = new GameObject("TaskName");
            textGO.transform.SetParent(entryGO.transform, false);
            TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
            tmp.text = "New Task";
            tmp.fontSize = 18;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.textWrappingMode = TMPro.TextWrappingModes.Normal;
            
            LayoutElement layoutElement = textGO.AddComponent<LayoutElement>();
            layoutElement.flexibleWidth = 1; // Để chữ giãn ra chiếm hết chiều ngang còn lại

            // Gán reference
            SerializedObject serializedEntry = new SerializedObject(entryScript);
            serializedEntry.FindProperty("iconImage").objectReferenceValue = iconImg;
            serializedEntry.FindProperty("taskNameText").objectReferenceValue = tmp;
            serializedEntry.FindProperty("checkmarkObject").objectReferenceValue = checkGO;
            serializedEntry.FindProperty("completedColor").colorValue = Color.gray;
            serializedEntry.ApplyModifiedProperties();

            // Lưu thành prefab
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(entryGO, prefabPath);
            Object.DestroyImmediate(entryGO); // Xóa bản gốc trên scene đi sau khi lưu
            
            Debug.Log("[Setup] Đã tạo Prefab TaskEntryUI tại: " + prefabPath);
            return savedPrefab;
        }
    }
}
