using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

/// <summary>
/// Custom Inspector cho SecurityCameraManager.
/// Thêm các nút tiện lợi để setup camera nhanh trong Unity Editor.
/// </summary>
[CustomEditor(typeof(SecurityCameraManager))]
public class SecurityCameraManagerEditor : Editor
{
    private bool _showCameraList = true;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var manager = (SecurityCameraManager)target;

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("─── Quick Setup ───", EditorStyles.boldLabel);

        GUI.backgroundColor = new Color(0.4f, 0.8f, 1f);
        if (GUILayout.Button("⚡ Auto Assign All References", GUILayout.Height(35)))
        {
            manager.AutoAssignAllReferences();
            EditorUtility.SetDirty(manager);
        }

        GUI.backgroundColor = new Color(0.4f, 1f, 0.6f);
        if (GUILayout.Button("🔍 Find All Cameras In Scene", GUILayout.Height(30)))
        {
            FindAndAssignAllCameras(manager);
        }

        GUI.backgroundColor = new Color(1f, 0.85f, 0.4f);
        if (GUILayout.Button("📺 Create World TV Canvas (Selected GameObject)", GUILayout.Height(30)))
        {
            CreateWorldTVCanvas();
        }

        GUI.backgroundColor = new Color(1f, 0.5f, 0.5f);
        if (GUILayout.Button("🔎 Diagnose Camera Setup", GUILayout.Height(30)))
        {
            DiagnoseCameraSetup(manager);
        }

        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space(5);
        EditorGUILayout.HelpBox(
            "⚡ Auto Assign: Tự động gán toàn bộ tham chiếu UI.\n" +
            "🔍 Find Cameras: Tìm và sắp xếp tất cả SecurityCameraPoint trong scene.\n" +
            "📺 Create World TV Canvas: Tạo World Space Canvas gắn vào GameObject đang chọn.\n" +
            "🔎 Diagnose: Kiểm tra và in ra Console danh sách camera + cảnh báo lỗi.",
            MessageType.Info);

        EditorGUILayout.Space(8);
        DrawCameraOverview(manager);
    }

    private void DrawCameraOverview(SecurityCameraManager manager)
    {
        var so = new SerializedObject(manager);
        var camerasProperty = so.FindProperty("cameras");

        _showCameraList = EditorGUILayout.BeginFoldoutHeaderGroup(_showCameraList, $"📋 Danh sách Camera ({camerasProperty.arraySize} cái)");
        if (_showCameraList)
        {
            if (camerasProperty.arraySize == 0)
            {
                EditorGUILayout.HelpBox("Chưa có camera nào. Bấm '🔍 Find All Cameras' để tìm.", MessageType.Warning);
            }
            else
            {
                // Header
                EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
                EditorGUILayout.LabelField("#", GUILayout.Width(22));
                EditorGUILayout.LabelField("Code", GUILayout.Width(70));
                EditorGUILayout.LabelField("Phòng", GUILayout.MinWidth(80));
                EditorGUILayout.LabelField("Loại", GUILayout.Width(80));
                EditorGUILayout.LabelField("World TV Target", GUILayout.MinWidth(100));
                EditorGUILayout.EndHorizontal();

                for (int i = 0; i < camerasProperty.arraySize; i++)
                {
                    var camPoint = camerasProperty.GetArrayElementAtIndex(i).objectReferenceValue as SecurityCameraPoint;
                    if (camPoint == null)
                    {
                        EditorGUILayout.BeginHorizontal();
                        GUI.color = Color.red;
                        EditorGUILayout.LabelField($"[{i}]", GUILayout.Width(22));
                        EditorGUILayout.LabelField("❌ NULL", GUILayout.MinWidth(80));
                        GUI.color = Color.white;
                        EditorGUILayout.EndHorizontal();
                        continue;
                    }

                    bool isWorldTV = camPoint.IsWorldTV;
                    GUI.backgroundColor = isWorldTV
                        ? new Color(1f, 0.95f, 0.6f)   // vàng nhạt cho World TV
                        : new Color(0.85f, 0.92f, 1f);  // xanh nhạt cho DCA

                    EditorGUILayout.BeginHorizontal("box");
                    GUI.backgroundColor = Color.white;

                    EditorGUILayout.LabelField($"{i}", GUILayout.Width(22));
                    EditorGUILayout.LabelField(camPoint.cameraCode, GUILayout.Width(70));
                    EditorGUILayout.LabelField(camPoint.roomName, GUILayout.MinWidth(80));

                    if (isWorldTV)
                    {
                        GUI.color = new Color(1f, 0.7f, 0f);
                        EditorGUILayout.LabelField("📺 World TV", GUILayout.Width(80));
                        GUI.color = Color.white;
                        EditorGUILayout.LabelField(camPoint.worldTVTarget.gameObject.name, GUILayout.MinWidth(90));
                        if (GUILayout.Button("Ping", GUILayout.Width(40)))
                        {
                            EditorGUIUtility.PingObject(camPoint.worldTVTarget.gameObject);
                            Selection.activeGameObject = camPoint.worldTVTarget.gameObject;
                        }
                    }
                    else
                    {
                        GUI.color = new Color(0.6f, 0.8f, 1f);
                        EditorGUILayout.LabelField("🖥️ DCA Only", GUILayout.Width(80));
                        GUI.color = Color.gray;
                        EditorGUILayout.LabelField("—", GUILayout.MinWidth(100));
                        GUI.color = Color.white;
                    }

                    if (GUILayout.Button("Sel", GUILayout.Width(35)))
                    {
                        Selection.activeGameObject = camPoint.gameObject;
                        EditorGUIUtility.PingObject(camPoint.gameObject);
                    }

                    EditorGUILayout.EndHorizontal();
                }
            }
        }
        EditorGUILayout.EndFoldoutHeaderGroup();
    }


    private void FindAndAssignAllCameras(SecurityCameraManager manager)
    {
        var camPoints = FindObjectsByType<SecurityCameraPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (camPoints.Length == 0)
        {
            Debug.LogWarning("[Setup] Không tìm thấy SecurityCameraPoint nào trong Scene!");
            return;
        }

        System.Array.Sort(camPoints, (a, b) => a.cameraIndex.CompareTo(b.cameraIndex));

        var so = new SerializedObject(manager);
        var camerasProperty = so.FindProperty("cameras");
        camerasProperty.arraySize = camPoints.Length;
        for (int i = 0; i < camPoints.Length; i++)
            camerasProperty.GetArrayElementAtIndex(i).objectReferenceValue = camPoints[i];
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(manager);
        Debug.Log($"[Setup] Đã tìm và gán {camPoints.Length} camera vào SecurityCameraManager.");
    }

    private void CreateWorldTVCanvas()
    {
        GameObject selected = Selection.activeGameObject;
        if (selected == null)
        {
            EditorUtility.DisplayDialog("Chưa chọn GameObject",
                "Hãy chọn một GameObject làm màn hình TV 3D trong Hierarchy trước khi nhấn nút này.", "OK");
            return;
        }

        // Tạo Canvas World Space
        GameObject canvasObj = new GameObject("WorldTV_Canvas");
        Undo.RegisterCreatedObjectUndo(canvasObj, "Create WorldTV Canvas");
        canvasObj.transform.SetParent(selected.transform, false);

        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasObj.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 100;
        canvasObj.AddComponent<GraphicRaycaster>();

        var rect = canvasObj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(960, 540);
        rect.localScale = new Vector3(0.002f, 0.002f, 0.002f);
        rect.localPosition = Vector3.zero;
        rect.localRotation = Quaternion.identity;

        // Tạo RawImage để chiếu camera
        GameObject rawImageObj = new GameObject("TV_RawImage");
        Undo.RegisterCreatedObjectUndo(rawImageObj, "Create TV RawImage");
        rawImageObj.transform.SetParent(canvasObj.transform, false);

        var rawImage = rawImageObj.AddComponent<RawImage>();
        rawImage.color = Color.white;

        var rawRect = rawImageObj.GetComponent<RectTransform>();
        rawRect.anchorMin = Vector2.zero;
        rawRect.anchorMax = Vector2.one;
        rawRect.offsetMin = rawRect.offsetMax = Vector2.zero;

        Selection.activeGameObject = rawImageObj;
        EditorUtility.SetDirty(selected);

        EditorUtility.DisplayDialog("Tạo thành công!",
            $"Đã tạo WorldTV Canvas trên '{selected.name}'.\n\n" +
            "Bước tiếp theo:\n" +
            "1. Tìm SecurityCameraPoint tương ứng trong Hierarchy.\n" +
            "2. Kéo RawImage vừa tạo (đang được chọn) vào ô 'World TV Target'.\n" +
            "3. Điều chỉnh vị trí/scale của Canvas cho vừa màn hình TV.", "OK");
    }

    private void DiagnoseCameraSetup(SecurityCameraManager manager)
    {
        var so = new SerializedObject(manager);
        var camerasProperty = so.FindProperty("cameras");

        if (camerasProperty.arraySize == 0)
        {
            Debug.LogWarning("[Diagnose] ❌ Không có camera nào được gán vào SecurityCameraManager!");
            return;
        }

        int worldTVCount = 0, dcaCount = 0;
        Debug.Log($"[Diagnose] ─────────────── Tổng: {camerasProperty.arraySize} camera ───────────────");

        for (int i = 0; i < camerasProperty.arraySize; i++)
        {
            var camPoint = camerasProperty.GetArrayElementAtIndex(i).objectReferenceValue as SecurityCameraPoint;
            if (camPoint == null)
            {
                Debug.LogWarning($"[Diagnose] ⚠️ Slot [{i}] là null!");
                continue;
            }

            bool hasCamera = camPoint.CamComponent != null;
            string type = camPoint.IsWorldTV ? "📺 World TV" : "🖥️ DCA Only";
            string tvInfo = camPoint.IsWorldTV ? $" → '{camPoint.worldTVTarget.gameObject.name}'" : "";

            if (!hasCamera)
                Debug.LogError($"[Diagnose] ❌ [{i}] {type} | {camPoint.cameraCode} | {camPoint.roomName} | THIẾU CAMERA COMPONENT!");
            else
                Debug.Log($"[Diagnose] ✅ [{i}] {type} | {camPoint.cameraCode} | {camPoint.roomName}{tvInfo}");

            if (camPoint.IsWorldTV) worldTVCount++;
            else dcaCount++;
        }

        Debug.Log($"[Diagnose] ─── 📺 World TV: {worldTVCount} | 🖥️ DCA Only: {dcaCount} ───────────────");
    }
}

/// <summary>
/// Custom Inspector cho SecurityCameraPoint.
/// </summary>
[CustomEditor(typeof(SecurityCameraPoint))]
public class SecurityCameraPointEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var camPoint = (SecurityCameraPoint)target;

        EditorGUILayout.Space(8);

        if (camPoint.IsWorldTV)
        {
            EditorGUILayout.HelpBox(
                $"📺 WORLD TV CAMERA\n" +
                $"Hình ảnh sẽ chiếu lên RawImage '{camPoint.worldTVTarget.gameObject.name}' ngay khi game bắt đầu.\n" +
                "Camera này chạy độc lập, không bị phân trang DCA ảnh hưởng.",
                MessageType.Info);

            GUI.backgroundColor = new Color(1f, 0.9f, 0.5f);
            if (GUILayout.Button("Ping RawImage đích trong Scene", GUILayout.Height(25)))
            {
                EditorGUIUtility.PingObject(camPoint.worldTVTarget.gameObject);
                Selection.activeGameObject = camPoint.worldTVTarget.gameObject;
            }
            GUI.backgroundColor = Color.white;
        }
        else
        {
            EditorGUILayout.HelpBox(
                "🖥️ DCA-ONLY CAMERA\n" +
                "Chỉ hiển thị trong DCA Dashboard. Kéo RawImage của TV 3D vào 'World TV Target' để hiển thị ngoài phòng.",
                MessageType.None);
        }

        EditorGUILayout.Space(5);
        GUI.backgroundColor = new Color(1f, 0.85f, 0.4f);
        if (GUILayout.Button("📺 Tạo World TV Canvas + Tự động gán", GUILayout.Height(30)))
        {
            CreateAndAssignWorldTVCanvas(camPoint);
        }
        GUI.backgroundColor = Color.white;
    }

    private void CreateAndAssignWorldTVCanvas(SecurityCameraPoint camPoint)
    {
        var existingCanvas = camPoint.GetComponentInChildren<Canvas>();
        if (existingCanvas != null)
        {
            if (!EditorUtility.DisplayDialog("Đã có Canvas con",
                $"'{camPoint.gameObject.name}' đã có Canvas con. Tạo thêm cái mới không?", "Tạo thêm", "Thôi"))
                return;
        }

        GameObject canvasObj = new GameObject("WorldTV_Canvas");
        Undo.RegisterCreatedObjectUndo(canvasObj, "Create WorldTV Canvas");
        canvasObj.transform.SetParent(camPoint.transform, false);

        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasObj.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 100;
        canvasObj.AddComponent<GraphicRaycaster>();

        var rect = canvasObj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(960, 540);
        rect.localScale = new Vector3(0.002f, 0.002f, 0.002f);
        rect.localPosition = Vector3.zero;

        GameObject rawImageObj = new GameObject("TV_RawImage");
        Undo.RegisterCreatedObjectUndo(rawImageObj, "Create TV RawImage");
        rawImageObj.transform.SetParent(canvasObj.transform, false);

        var rawImage = rawImageObj.AddComponent<RawImage>();
        rawImage.color = Color.white;

        var rawRect = rawImageObj.GetComponent<RectTransform>();
        rawRect.anchorMin = Vector2.zero;
        rawRect.anchorMax = Vector2.one;
        rawRect.offsetMin = rawRect.offsetMax = Vector2.zero;

        // Tự động gán WorldTVTarget
        Undo.RecordObject(camPoint, "Assign World TV Target");
        var so = new SerializedObject(camPoint);
        so.FindProperty("worldTVTarget").objectReferenceValue = rawImage;
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(camPoint);
        Debug.Log($"[Setup] Đã tạo WorldTV Canvas và tự động gán vào '{camPoint.gameObject.name}'.");

        EditorUtility.DisplayDialog("Hoàn tất!",
            $"Đã tạo Canvas + tự động gán vào '{camPoint.gameObject.name}'!\n\n" +
            "Hãy điều chỉnh vị trí và scale của 'WorldTV_Canvas' trong Scene để khớp với màn hình TV.", "OK");
    }
}
