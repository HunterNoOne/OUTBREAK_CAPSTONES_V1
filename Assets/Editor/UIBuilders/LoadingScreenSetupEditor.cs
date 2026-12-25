#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using OUTBREAK.Game;

public class LoadingScreenSetupEditor
{
    [MenuItem("Outbreak/UI Builders/Setup Loading Screen UI", false, 20)]
    public static void CreateLoadingScreen()
    {
        // 1. Tạo Canvas
        GameObject canvasObj = new GameObject("LoadingScreenCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999; // Đảm bảo luôn nằm trên cùng

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        
        canvasObj.AddComponent<GraphicRaycaster>();

        // 2. Thêm CanvasGroup để Fade
        CanvasGroup canvasGroup = canvasObj.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f; // Ẩn mặc định
        canvasGroup.blocksRaycasts = false;

        // 3. Tạo hình nền (Background)
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.05f, 0.05f, 0.08f, 1f); // Màu tối
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        // 4. Tạo chữ "Đang tải..."
        GameObject textObj = new GameObject("txtTitle");
        textObj.transform.SetParent(bgObj.transform, false);
        TextMeshProUGUI txt = textObj.AddComponent<TextMeshProUGUI>();
        txt.text = "ĐANG TẢI...";
        txt.fontSize = 50;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = new Vector2(0, 50);
        textRect.sizeDelta = new Vector2(800, 100);

        // 5. Tạo mô tả nhỏ
        GameObject descObj = new GameObject("txtDesc");
        descObj.transform.SetParent(bgObj.transform, false);
        TextMeshProUGUI desc = descObj.AddComponent<TextMeshProUGUI>();
        desc.text = "Vui lòng chờ giây lát...";
        desc.fontSize = 24;
        desc.alignment = TextAlignmentOptions.Center;
        desc.color = new Color(0.7f, 0.7f, 0.7f, 1f);
        RectTransform descRect = descObj.GetComponent<RectTransform>();
        descRect.anchorMin = new Vector2(0.5f, 0.5f);
        descRect.anchorMax = new Vector2(0.5f, 0.5f);
        descRect.anchoredPosition = new Vector2(0, -20);
        descRect.sizeDelta = new Vector2(800, 50);

        // 6. Gắn Script Manager
        LoadingScreenManager manager = canvasObj.AddComponent<LoadingScreenManager>();
        
        // Dùng reflection hoặc gán bằng property nếu biến private/serialize field.
        // Thay vì gán từng cái, ta dùng SerializedObject để gán private field
        SerializedObject serializedManager = new SerializedObject(manager);
        serializedManager.FindProperty("canvasGroup").objectReferenceValue = canvasGroup;
        serializedManager.FindProperty("txtMapTitle").objectReferenceValue = txt;
        serializedManager.FindProperty("txtMapDescription").objectReferenceValue = desc;
        serializedManager.ApplyModifiedProperties();

        // Đánh dấu scene đã thay đổi để lưu
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        
        Debug.Log("<color=green>Đã tạo thành công Loading Screen Canvas! Hãy kiểm tra Hierarchy.</color>");
    }

    [MenuItem("Outbreak/UI Builders/Save Loading Screen Prefab (Resources)", false, 21)]
    public static void SaveLoadingScreenPrefab()
    {
        var manager = Object.FindFirstObjectByType<LoadingScreenManager>(FindObjectsInactive.Include);
        if (manager == null)
        {
            Debug.LogWarning("[LoadingScreenSetupEditor] Không tìm thấy LoadingScreenManager trong Scene hiện tại. Hãy mở Trieu_Lobby_V3 hoặc chạy 'Setup Loading Screen UI' trước.");
            return;
        }

        const string folder = "Assets/Resources/UI";
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Resources", "UI");

        string prefabPath = $"{folder}/LoadingScreenCanvas.prefab";
        PrefabUtility.SaveAsPrefabAsset(manager.gameObject, prefabPath);
        AssetDatabase.SaveAssets();
        Debug.Log($"<color=#00FFA3>[LoadingScreenSetupEditor] Đã lưu Prefab chuẩn tại: {prefabPath}</color>");
    }
}
#endif
