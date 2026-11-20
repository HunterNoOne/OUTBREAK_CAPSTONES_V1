#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.Minimap;

namespace Outbreak.UI.Editor
{
    /// <summary>
    /// Công cụ 1-Click xây dựng trực tiếp Tactical Minimap Canvas & Sidebar vào Scene.
    /// Cho phép tạo thủ công hoặc 1-click từ menu:
    /// Menu: "Outbreak/UI/Build Tactical Minimap Canvas (1-Click)"
    /// Inspector: Nút "Bake Thủ Công Toàn Bộ 18 Phòng Vào Scene (1-Click)" trên MinimapTacticalSidebar component.
    /// </summary>
    public static class TacticalMinimapBuilderEditor
    {
        // 17 phòng chuẩn của Bio Lab theo đúng thứ tự đánh số (1) -> (17) (Đã loại bỏ phòng CHEMICAL không tồn tại)
        public static readonly (string id, string name)[] RoomDefs = new (string, string)[]
        {
            ("GEN_MAIN", "Máy Phát Điện Chính"),
            ("GEN_AUX", "Máy Phát Điện Phụ"),
            ("ARMORY", "Kho Vũ Khí (Armory)"),
            ("WORKSHOP", "Xưởng Kỹ Thuật (Workshop)"),
            ("POI_BETA", "Khu Thử Nghiệm Beta"),
            ("EQUIPMENT", "Phòng Thiết Bị (Equipment)"),
            ("SECURITY", "Phòng An Ninh (Security)"),
            ("QUARANTINE", "Khu Cách Ly (Quarantine)"),
            ("HUB", "Phòng Trung Tâm (HUB)"),
            ("STORAGE", "Kho Lưu Trữ (Storage)"),
            ("MAIN_RESEARCH", "Nghiên Cứu Chính"),
            ("MEDICAL", "Phòng Y Tế (Medical)"),
            ("POI_ALPHA", "Khu Thử Nghiệm Alpha"),
            ("SUPPLY", "Kho Tiếp Tế (Supply)"),
            ("TECHNOLOGY", "Phòng Kỹ Thuật"),
            ("BIOLOGY", "Phòng Sinh Học (Biology)"),
            ("SECRET_LAB", "Phòng Thí Nghiệm Bí Mật")
        };

        private static TMP_FontAsset GetDefaultFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/SVN-Avo_Bold_SDF.asset");
            if (font == null)
            {
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Nunito-VariableFont_wght SDF.asset");
            }
            return font;
        }

        [MenuItem("Outbreak/UI/Build Tactical Minimap Canvas (1-Click)", false, 20)]
        public static void BuildTacticalMinimapInCurrentScene()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            Debug.Log($"<color=#38BDF8>[TacticalMinimap] Bắt đầu xây dựng Canvas Minimap trong scene: {activeScene.name}...</color>");

            Undo.SetCurrentGroupName("Build Tactical Minimap Canvas");
            int undoGroup = Undo.GetCurrentGroup();

            // 1. Tìm Minimap_Canvas
            GameObject canvasObj = GameObject.Find("Minimap_Canvas");
            if (canvasObj == null)
            {
                Debug.LogError("<color=red>[TacticalMinimap] Không tìm thấy 'Minimap_Canvas' trong scene!</color>");
                return;
            }

            // 2. Chỉnh Dim_Background
            Transform dimBg = canvasObj.transform.Find("Dim_Background");
            if (dimBg != null)
            {
                Image bgImg = dimBg.GetComponent<Image>();
                if (bgImg != null)
                {
                    Undo.RecordObject(bgImg, "Update Dim Background Color");
                    bgImg.color = new Color(0.027f, 0.082f, 0.133f, 0.95f); // #071522, 95% alpha
                }
            }

            // 3. Tìm Map_Container và căn chỉnh Layout
            Transform mapContainer = canvasObj.transform.Find("Map_Container");
            if (mapContainer != null)
            {
                RectTransform mapRt = mapContainer.GetComponent<RectTransform>();
                if (mapRt != null)
                {
                    Undo.RecordObject(mapRt, "Update Map Container Layout");
                    mapRt.anchorMin = new Vector2(0.5f, 0.5f);
                    mapRt.anchorMax = new Vector2(0.5f, 0.5f);
                    mapRt.pivot = new Vector2(0.5f, 0.5f);
                    // Dịch trái -190px để nhường bên phải cho Sidebar
                    mapRt.anchoredPosition = new Vector2(-190f, 0f);
                    mapRt.sizeDelta = new Vector2(1040f, 909f);
                }

                // Gán số thứ tự badge (1) -> (18) lên từng phòng trên bản đồ
                ApplyRoomSlotBadges(mapContainer);
            }

            // 4. Tạo hoặc làm mới Tactical_OuterFrame
            BuildOuterFrame(canvasObj.transform);

            // 5. Tạo hoặc làm mới Sidebar_RoomList
            BuildSidebarList(canvasObj.transform);

            // 6. Cập nhật nút Đóng [M]
            Transform toggleBtn = canvasObj.transform.Find("ToggleMapButton");
            if (toggleBtn != null)
            {
                TextMeshProUGUI btnTxt = toggleBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnTxt != null)
                {
                    Undo.RecordObject(btnTxt, "Update Toggle Map Text");
                    btnTxt.text = "ĐÓNG BẢN ĐỒ <color=#38BDF8>[M]</color>";
                }
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(activeScene);
            Debug.Log("<color=#00FFA3>[TacticalMinimap] Hoàn tất 1-Click tạo Tactical Minimap Canvas thành công!</color>");
        }

        /// <summary>
        /// Tạo hoặc cập nhật badge số tròn chiến thuật (1) -> (18) trực tiếp trên từng Slot phòng của bản đồ
        /// theo đúng ảnh mẫu tham chiếu số 2!
        /// </summary>
        public static void ApplyRoomSlotBadges(Transform mapContainer)
        {
            var font = GetDefaultFont();

            // Lập từ điển roomId -> số thứ tự (index 1..18)
            var indexLookup = new Dictionary<string, int>();
            for (int i = 0; i < RoomDefs.Length; i++)
            {
                indexLookup[RoomDefs[i].id] = i + 1;
            }

            // Quét các Slot_ trong mapContainer
            for (int i = 0; i < mapContainer.childCount; i++)
            {
                Transform child = mapContainer.GetChild(i);
                if (!child.name.StartsWith("Slot_")) continue;

                // Xác định roomId của slot
                string roomId = child.name.Substring("Slot_".Length);
                MinimapRoomSlot slotComp = child.GetComponent<MinimapRoomSlot>();
                if (slotComp != null && !string.IsNullOrEmpty(slotComp.RoomId))
                {
                    roomId = slotComp.RoomId;
                }

                if (!indexLookup.TryGetValue(roomId, out int roomNumber))
                {
                    continue;
                }

                // 1. Tìm hoặc tạo badge số tròn chiến thuật (TacticalBadge)
                Transform badgeTrans = child.Find("TacticalBadge");
                GameObject badgeObj;
                if (badgeTrans != null)
                {
                    badgeObj = badgeTrans.gameObject;
                }
                else
                {
                    badgeObj = new GameObject("TacticalBadge", typeof(RectTransform));
                    Undo.RegisterCreatedObjectUndo(badgeObj, "Create TacticalBadge");
                    badgeObj.transform.SetParent(child, false);
                }

                RectTransform badgeRt = badgeObj.GetComponent<RectTransform>();
                badgeRt.anchorMin = new Vector2(0.5f, 0.5f);
                badgeRt.anchorMax = new Vector2(0.5f, 0.5f);
                badgeRt.pivot = new Vector2(0.5f, 0.5f);
                badgeRt.anchoredPosition = Vector2.zero;
                badgeRt.sizeDelta = new Vector2(28f, 28f);

                // Nền tròn hoặc ô số tối
                Image badgeBg = badgeObj.GetComponent<Image>();
                if (badgeBg == null) badgeBg = Undo.AddComponent<Image>(badgeObj);
                badgeBg.color = new Color(0.04f, 0.12f, 0.18f, 0.85f); // Dark Navy
                badgeBg.raycastTarget = false;

                // Viền mỏng vàng cam Amber
                Outline badgeOutline = badgeObj.GetComponent<Outline>();
                if (badgeOutline == null) badgeOutline = Undo.AddComponent<Outline>(badgeObj);
                badgeOutline.effectColor = new Color(0.96f, 0.62f, 0.04f, 0.85f); // Amber #F59E0B
                badgeOutline.effectDistance = new Vector2(1f, -1f);

                // Text số bên trong
                Transform txtTrans = badgeObj.transform.Find("NumberText");
                GameObject txtObj = txtTrans != null ? txtTrans.gameObject : new GameObject("NumberText", typeof(RectTransform));
                if (txtTrans == null)
                {
                    Undo.RegisterCreatedObjectUndo(txtObj, "Create Badge NumberText");
                    txtObj.transform.SetParent(badgeObj.transform, false);
                }
                RectTransform txtRt = txtObj.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.sizeDelta = Vector2.zero;

                TextMeshProUGUI txtTmp = txtObj.GetComponent<TextMeshProUGUI>();
                if (txtTmp == null) txtTmp = Undo.AddComponent<TextMeshProUGUI>(txtObj);
                if (font != null) txtTmp.font = font;
                txtTmp.text = roomNumber.ToString();
                txtTmp.fontSize = 14;
                txtTmp.fontStyle = FontStyles.Bold;
                txtTmp.color = new Color(0.96f, 0.62f, 0.04f, 1f); // #F59E0B Amber
                txtTmp.alignment = TextAlignmentOptions.Center;
                txtTmp.raycastTarget = false;

                // 2. Chỉnh nhãn tên phòng cũ bên dưới (ẩn hoặc làm mờ nhỏ gọn gàng)
                Transform labelTrans = child.Find("Label");
                if (labelTrans != null)
                {
                    TextMeshProUGUI labelTmp = labelTrans.GetComponent<TextMeshProUGUI>();
                    if (labelTmp != null)
                    {
                        Undo.RecordObject(labelTmp, "Style Room Label");
                        if (font != null) labelTmp.font = font;
                        labelTmp.fontSize = 10;
                        labelTmp.color = new Color(0.57f, 0.66f, 0.72f, 0.75f);
                    }
                }
            }
        }

        private static void BuildOuterFrame(Transform canvasTrans)
        {
            Transform existingFrame = canvasTrans.Find("Tactical_OuterFrame");
            GameObject frameObj;
            if (existingFrame != null)
            {
                frameObj = existingFrame.gameObject;
            }
            else
            {
                frameObj = new GameObject("Tactical_OuterFrame", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(frameObj, "Create Tactical_OuterFrame");
                frameObj.transform.SetParent(canvasTrans, false);
                frameObj.transform.SetSiblingIndex(1); // Ngay trên Dim_Background
            }

            RectTransform frameRt = frameObj.GetComponent<RectTransform>();
            Undo.RecordObject(frameRt, "Update Frame RectTransform");
            frameRt.anchorMin = new Vector2(0.5f, 0.5f);
            frameRt.anchorMax = new Vector2(0.5f, 0.5f);
            frameRt.pivot = new Vector2(0.5f, 0.5f);
            frameRt.anchoredPosition = new Vector2(-190f, 0f);
            frameRt.sizeDelta = new Vector2(1070f, 939f);

            // Viền kim loại mỏng
            Outline frameOutline = frameObj.GetComponent<Outline>();
            if (frameOutline == null) frameOutline = Undo.AddComponent<Outline>(frameObj);
            frameOutline.effectColor = new Color(0.32f, 0.46f, 0.54f, 0.65f); // #52758A
            frameOutline.effectDistance = new Vector2(1.5f, -1.5f);

            // Background trong suốt nhẹ
            Image frameImg = frameObj.GetComponent<Image>();
            if (frameImg == null) frameImg = Undo.AddComponent<Image>(frameObj);
            frameImg.color = new Color(0.04f, 0.12f, 0.18f, 0.25f);
            frameImg.raycastTarget = false;

            // Góc cắt A1 / B2
            Transform markerTrans = frameObj.transform.Find("Grid_Marker_BottomRight");
            GameObject markerObj = markerTrans != null ? markerTrans.gameObject : new GameObject("Grid_Marker_BottomRight", typeof(RectTransform));
            if (markerTrans == null)
            {
                Undo.RegisterCreatedObjectUndo(markerObj, "Create Grid_Marker");
                markerObj.transform.SetParent(frameObj.transform, false);
            }
            RectTransform markerRt = markerObj.GetComponent<RectTransform>();
            markerRt.anchorMin = new Vector2(1f, 0f);
            markerRt.anchorMax = new Vector2(1f, 0f);
            markerRt.pivot = new Vector2(1f, 0f);
            markerRt.anchoredPosition = new Vector2(-15f, 15f);
            markerRt.sizeDelta = new Vector2(120f, 25f);

            TextMeshProUGUI markerTmp = markerObj.GetComponent<TextMeshProUGUI>();
            if (markerTmp == null) markerTmp = Undo.AddComponent<TextMeshProUGUI>(markerObj);
            var font = GetDefaultFont();
            if (font != null) markerTmp.font = font;
            markerTmp.text = "[A1,  B2]";
            markerTmp.fontSize = 12;
            markerTmp.fontStyle = FontStyles.Bold;
            markerTmp.color = new Color(0.32f, 0.46f, 0.54f, 0.8f);
            markerTmp.alignment = TextAlignmentOptions.Right;
            markerTmp.raycastTarget = false;
        }

        private static void BuildSidebarList(Transform canvasTrans)
        {
            Transform existingSidebar = canvasTrans.Find("Sidebar_RoomList");
            GameObject sidebarObj;
            if (existingSidebar != null)
            {
                sidebarObj = existingSidebar.gameObject;
            }
            else
            {
                sidebarObj = new GameObject("Sidebar_RoomList", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(sidebarObj, "Create Sidebar_RoomList");
                sidebarObj.transform.SetParent(canvasTrans, false);
            }

            RectTransform sidebarRt = sidebarObj.GetComponent<RectTransform>();
            Undo.RecordObject(sidebarRt, "Update Sidebar RectTransform");
            sidebarRt.anchorMin = new Vector2(1f, 0.5f);
            sidebarRt.anchorMax = new Vector2(1f, 0.5f);
            sidebarRt.pivot = new Vector2(1f, 0.5f);
            sidebarRt.anchoredPosition = new Vector2(-35f, 0f);
            sidebarRt.sizeDelta = new Vector2(360f, 920f);

            // Nền Sidebar
            Image sidebarBg = sidebarObj.GetComponent<Image>();
            if (sidebarBg == null) sidebarBg = Undo.AddComponent<Image>(sidebarObj);
            sidebarBg.color = new Color(0.04f, 0.10f, 0.16f, 0.88f);
            sidebarBg.raycastTarget = false;

            // Viền ngoài Sidebar
            Outline sidebarOutline = sidebarObj.GetComponent<Outline>();
            if (sidebarOutline == null) sidebarOutline = Undo.AddComponent<Outline>(sidebarObj);
            sidebarOutline.effectColor = new Color(0.32f, 0.46f, 0.54f, 0.75f);
            sidebarOutline.effectDistance = new Vector2(1.5f, -1.5f);

            // Gắn component MinimapTacticalSidebar để điều khiển hiệu ứng sáng
            MinimapTacticalSidebar sidebarComp = sidebarObj.GetComponent<MinimapTacticalSidebar>();
            if (sidebarComp == null)
            {
                sidebarComp = Undo.AddComponent<MinimapTacticalSidebar>(sidebarObj);
            }

            var font = GetDefaultFont();
            SerializedObject so = new SerializedObject(sidebarComp);
            so.FindProperty("fontAsset").objectReferenceValue = font;
            so.ApplyModifiedProperties();

            // Xây dựng các UI con trực tiếp trong Scene
            sidebarComp.BuildTacticalUIInEditor();
        }
    }
}
#endif
