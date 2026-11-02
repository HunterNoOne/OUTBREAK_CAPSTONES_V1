#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.Minimap;

namespace Outbreak.Minimap.Editor
{
    /// <summary>
    /// Công cụ Editor tự động thiết lập hệ thống Minimap Among Us (theo phòng)
    /// - Menu: "Outbreak/Minimap/Setup In Current Scene" và "Tools/Minimap/Setup In Current Scene"
    /// - Tự tạo Canvas UI + Dim background + Map image + 17 Slot phòng
    /// - Tự quét và map 17 phòng trong scene Map_bio_1_V3 (LAB3_Room_*.001)
    /// - Gắn RoomZone + BoxCollider trigger
    /// - Xuất Prefab MinimapUI để tái sử dụng
    /// </summary>
    // [InitializeOnLoad]
    public static class MinimapSetupEditor
    {
        private const string MAP_SPRITE_PATH = "Assets/Textures/Minimap/AmongUs_Map_Bio.png";
        private const string PREFAB_SAVE_PATH = "Assets/Prefab/UI/MinimapUI.prefab";

        static MinimapSetupEditor()
        {
            // EditorApplication.delayCall += AutoSetupIfMissing;
            // EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            // if (state == PlayModeStateChange.EnteredEditMode)
            // {
            //     EditorApplication.delayCall += AutoSetupIfMissing;
            // }
        }

        public static void AutoSetupIfMissing()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            var activeScene = EditorSceneManager.GetActiveScene();
            if (!activeScene.isLoaded || !activeScene.name.Contains("Map")) return;

            bool canvasMissing = GameObject.Find("Minimap_Canvas") == null;
            bool zonesMissing = GameObject.Find("--- [MINIMAP ROOM ZONES] ---") == null;

            if (canvasMissing || zonesMissing)
            {
                Debug.Log("<color=#00FFA3>[MinimapSetup] Phát hiện thiếu Canvas hoặc Room Zones, tự động cấu hình...</color>");
                SetupMinimapInCurrentScene();
            }
        }

        public struct RoomDefinition
        {
            public string roomId;
            public string sceneObjectName;
            public string displayName;
            public Vector2 defaultSlotPos; // Tọa độ (x, y) trên Map Container 980x856
            public Vector3 defaultTriggerSize;
        }

        public static readonly RoomDefinition[] AllRoomDefinitions = new RoomDefinition[]
        {
            new RoomDefinition {
                roomId = "HUB",
                sceneObjectName = "LAB3_Room_HUB.001",
                displayName = "Phòng Trung Tâm (HUB)",
                defaultSlotPos = new Vector2(0f, 10f),
                defaultTriggerSize = new Vector3(24f, 6f, 18f)
            },
            new RoomDefinition {
                roomId = "POI_BETA",
                sceneObjectName = "LAB3_Room_POI_BETA.001",
                displayName = "Khu Thử Nghiệm Beta",
                defaultSlotPos = new Vector2(0f, 165f),
                defaultTriggerSize = new Vector3(14f, 6f, 14f)
            },
            new RoomDefinition {
                roomId = "GEN_MAIN",
                sceneObjectName = "LAB3_Room_GEN_MAIN.001",
                displayName = "Máy Phát Điện Chính",
                defaultSlotPos = new Vector2(-130f, 310f),
                defaultTriggerSize = new Vector3(18f, 6f, 14f)
            },
            new RoomDefinition {
                roomId = "GEN_AUX",
                sceneObjectName = "LAB3_Room_GEN_AUX.001",
                displayName = "Máy Phát Điện Phụ",
                defaultSlotPos = new Vector2(100f, 305f),
                defaultTriggerSize = new Vector3(18f, 6f, 14f)
            },
            new RoomDefinition {
                roomId = "ARMORY",
                sceneObjectName = "LAB3_Room_ARMORY.001",
                displayName = "Kho Vũ Khí (Armory)",
                defaultSlotPos = new Vector2(280f, 260f),
                defaultTriggerSize = new Vector3(16f, 6f, 14f)
            },
            new RoomDefinition {
                roomId = "EQUIPMENT",
                sceneObjectName = "LAB3_Room_EQUIPMENT.001",
                displayName = "Phòng Thiết Bị (Equipment)",
                defaultSlotPos = new Vector2(190f, 110f),
                defaultTriggerSize = new Vector3(16f, 6f, 12f)
            },
            new RoomDefinition {
                roomId = "SECURITY",
                sceneObjectName = "LAB3_Room_SECURITY.001",
                displayName = "Phòng An Ninh (Security)",
                defaultSlotPos = new Vector2(320f, 100f),
                defaultTriggerSize = new Vector3(16f, 6f, 14f)
            },
            new RoomDefinition {
                roomId = "STORAGE",
                sceneObjectName = "LAB3_Room_STORAGE.001",
                displayName = "Kho Lưu Trữ (Storage)",
                defaultSlotPos = new Vector2(340f, -40f),
                defaultTriggerSize = new Vector3(16f, 6f, 14f)
            },
            new RoomDefinition {
                roomId = "MAIN_RESEARCH",
                sceneObjectName = "LAB3_Room_MAIN_RESEARCH.001",
                displayName = "Nghiên Cứu Chính",
                defaultSlotPos = new Vector2(210f, -145f),
                defaultTriggerSize = new Vector3(22f, 6f, 16f)
            },
            new RoomDefinition {
                roomId = "SUPPLY",
                sceneObjectName = "LAB3_Room_SUPPLY.001",
                displayName = "Kho Tiếp Tế (Supply)",
                defaultSlotPos = new Vector2(340f, -170f),
                defaultTriggerSize = new Vector3(16f, 6f, 14f)
            },
            new RoomDefinition {
                roomId = "BIOLOGY",
                sceneObjectName = "LAB3_Room_BIOLOGY.001",
                displayName = "Phòng Sinh Học (Biology)",
                defaultSlotPos = new Vector2(165f, -285f),
                defaultTriggerSize = new Vector3(18f, 6f, 14f)
            },
            new RoomDefinition {
                roomId = "SECRET_LAB",
                sceneObjectName = "LAB3_Room_SECRET_LAB.001",
                displayName = "Phòng Thí Nghiệm Bí Mật",
                defaultSlotPos = new Vector2(10f, -345f),
                defaultTriggerSize = new Vector3(18f, 6f, 14f)
            },
            new RoomDefinition {
                roomId = "POI_ALPHA",
                sceneObjectName = "LAB3_Room_POI_ALPHA.001",
                displayName = "Khu Thử Nghiệm Alpha",
                defaultSlotPos = new Vector2(5f, -170f),
                defaultTriggerSize = new Vector3(14f, 6f, 14f)
            },
            new RoomDefinition {
                roomId = "CHEMICAL",
                sceneObjectName = "LAB3_Room_CHEMICAL.001",
                displayName = "Phòng Hóa Chất (Chemical)",
                defaultSlotPos = new Vector2(-120f, -260f),
                defaultTriggerSize = new Vector3(18f, 6f, 14f)
            },
            new RoomDefinition {
                roomId = "MEDICAL",
                sceneObjectName = "LAB3_Room_MEDICAL.001",
                displayName = "Phòng Y Tế (Medical)",
                defaultSlotPos = new Vector2(-275f, -155f),
                defaultTriggerSize = new Vector3(18f, 6f, 14f)
            },
            new RoomDefinition {
                roomId = "QUARANTINE",
                sceneObjectName = "LAB3_Room_QUARANTINE.001",
                displayName = "Khu Cách Ly (Quarantine)",
                defaultSlotPos = new Vector2(-345f, 15f),
                defaultTriggerSize = new Vector3(18f, 6f, 14f)
            },
            new RoomDefinition {
                roomId = "WORKSHOP",
                sceneObjectName = "LAB3_Room_WORKSHOP.001",
                displayName = "Xưởng Kỹ Thuật (Workshop)",
                defaultSlotPos = new Vector2(-270f, 165f),
                defaultTriggerSize = new Vector3(18f, 6f, 14f)
            }
        };

        [MenuItem("Outbreak/Minimap/Setup In Current Scene", false, 1)]
        [MenuItem("Outbreak/Minimap/Setup In Current Scene (Tools)", false, 10)]
        public static void SetupMinimapInCurrentScene()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            Undo.SetCurrentGroupName("Setup Minimap Among Us");
            int undoGroup = Undo.GetCurrentGroup();

            // 0. Dọn dẹp an toàn các đối tượng minimap cũ nếu còn tồn tại trong scene
            MinimapCleanupEditor.CleanMinimapObjectsInScene(activeScene);

            // 1. Tải ảnh Sprite bản đồ
            Sprite mapSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MAP_SPRITE_PATH);
            if (mapSprite == null)
            {
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(MAP_SPRITE_PATH);
                if (tex != null)
                {
                    string assetPath = AssetDatabase.GetAssetPath(tex);
                    TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (ti != null)
                    {
                        ti.textureType = TextureImporterType.Sprite;
                        ti.spriteImportMode = SpriteImportMode.Single;
                        ti.SaveAndReimport();
                        mapSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MAP_SPRITE_PATH);
                    }
                }
            }

            // 2. Tìm hoặc Tạo Canvas UI
            GameObject canvasObj = GameObject.Find("Minimap_Canvas");
            if (canvasObj == null)
            {
                canvasObj = new GameObject("Minimap_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                Undo.RegisterCreatedObjectUndo(canvasObj, "Create Minimap_Canvas");
            }

            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            MinimapController controller = canvasObj.GetComponent<MinimapController>();
            if (controller == null) controller = canvasObj.AddComponent<MinimapController>();

            // 3. Tạo Nút Toggle Map góc trên bên phải
            Transform btnTr = canvasObj.transform.Find("ToggleMapButton");
            GameObject btnObj;
            if (btnTr == null)
            {
                btnObj = new GameObject("ToggleMapButton", typeof(RectTransform), typeof(Image), typeof(Button));
                btnObj.transform.SetParent(canvasObj.transform, false);
                Undo.RegisterCreatedObjectUndo(btnObj, "Create ToggleMapButton");
            }
            else
            {
                btnObj = btnTr.gameObject;
            }

            RectTransform btnRT = btnObj.GetComponent<RectTransform>();
            btnRT.anchorMin = new Vector2(1f, 1f);
            btnRT.anchorMax = new Vector2(1f, 1f);
            btnRT.pivot = new Vector2(1f, 1f);
            btnRT.anchoredPosition = new Vector2(-25f, -25f);
            btnRT.sizeDelta = new Vector2(160f, 40f);

            Image btnImg = btnObj.GetComponent<Image>();
            Sprite sprSlotCyan = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/spr_panel_slot_cyan.png");
            if (sprSlotCyan != null)
            {
                btnImg.sprite = sprSlotCyan;
                btnImg.type = Image.Type.Sliced;
            }
            btnImg.color = new Color(0.08f, 0.22f, 0.35f, 0.95f);

            Button btn = btnObj.GetComponent<Button>();

            Transform btnTxtTr = btnObj.transform.Find("Label");
            GameObject btnTxtObj;
            if (btnTxtTr == null)
            {
                btnTxtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                btnTxtObj.transform.SetParent(btnObj.transform, false);
            }
            else
            {
                btnTxtObj = btnTxtTr.gameObject;
            }
            RectTransform btnTxtRT = btnTxtObj.GetComponent<RectTransform>();
            btnTxtRT.anchorMin = Vector2.zero;
            btnTxtRT.anchorMax = Vector2.one;
            btnTxtRT.offsetMin = Vector2.zero;
            btnTxtRT.offsetMax = Vector2.zero;

            TextMeshProUGUI btnLabel = btnTxtObj.GetComponent<TextMeshProUGUI>();
            btnLabel.text = "BẢN ĐỒ <color=#00F5FF>[M]</color>";
            btnLabel.fontSize = 13f;
            btnLabel.fontStyle = FontStyles.Bold;
            btnLabel.alignment = TextAlignmentOptions.Center;
            btnLabel.color = Color.white;

            // 4. Tạo Overlay Panel phủ toàn màn hình
            Transform overlayTr = canvasObj.transform.Find("Minimap_FullOverlayPanel");
            GameObject overlayObj;
            if (overlayTr == null)
            {
                overlayObj = new GameObject("Minimap_FullOverlayPanel", typeof(RectTransform), typeof(CanvasGroup));
                overlayObj.transform.SetParent(canvasObj.transform, false);
                Undo.RegisterCreatedObjectUndo(overlayObj, "Create Minimap_FullOverlayPanel");
            }
            else
            {
                overlayObj = overlayTr.gameObject;
            }
            RectTransform overlayRT = overlayObj.GetComponent<RectTransform>();
            overlayRT.anchorMin = Vector2.zero;
            overlayRT.anchorMax = Vector2.one;
            overlayRT.offsetMin = Vector2.zero;
            overlayRT.offsetMax = Vector2.zero;

            CanvasGroup overlayCG = overlayObj.GetComponent<CanvasGroup>();

            // 4a. Dim Background đen mờ
            Transform dimTr = overlayObj.transform.Find("Dim_Background");
            GameObject dimObj;
            if (dimTr == null)
            {
                dimObj = new GameObject("Dim_Background", typeof(RectTransform), typeof(Image));
                dimObj.transform.SetParent(overlayObj.transform, false);
            }
            else
            {
                dimObj = dimTr.gameObject;
            }
            RectTransform dimRT = dimObj.GetComponent<RectTransform>();
            dimRT.anchorMin = Vector2.zero;
            dimRT.anchorMax = Vector2.one;
            dimRT.offsetMin = Vector2.zero;
            dimRT.offsetMax = Vector2.zero;
            Image dimImg = dimObj.GetComponent<Image>();
            dimImg.color = new Color(0.015f, 0.035f, 0.06f, 0.65f);
            dimImg.raycastTarget = true;

            // 4b. Map Container chứa sơ đồ
            Transform mapContainerTr = overlayObj.transform.Find("Map_Container");
            GameObject mapContainerObj;
            if (mapContainerTr == null)
            {
                mapContainerObj = new GameObject("Map_Container", typeof(RectTransform));
                mapContainerObj.transform.SetParent(overlayObj.transform, false);
            }
            else
            {
                mapContainerObj = mapContainerTr.gameObject;
            }
            RectTransform mapContainerRT = mapContainerObj.GetComponent<RectTransform>();
            mapContainerRT.anchorMin = new Vector2(0.5f, 0.5f);
            mapContainerRT.anchorMax = new Vector2(0.5f, 0.5f);
            mapContainerRT.pivot = new Vector2(0.5f, 0.5f);
            mapContainerRT.anchoredPosition = new Vector2(0f, 0f);
            mapContainerRT.sizeDelta = new Vector2(980f, 856f);

            // Ảnh nền sơ đồ
            Transform mapImgTr = mapContainerObj.transform.Find("Map_Image");
            GameObject mapImgObj;
            if (mapImgTr == null)
            {
                mapImgObj = new GameObject("Map_Image", typeof(RectTransform), typeof(Image));
                mapImgObj.transform.SetParent(mapContainerObj.transform, false);
            }
            else
            {
                mapImgObj = mapImgTr.gameObject;
            }
            RectTransform mapImgRT = mapImgObj.GetComponent<RectTransform>();
            mapImgRT.anchorMin = Vector2.zero;
            mapImgRT.anchorMax = Vector2.one;
            mapImgRT.offsetMin = Vector2.zero;
            mapImgRT.offsetMax = Vector2.zero;
            Image mapImage = mapImgObj.GetComponent<Image>();
            if (mapSprite != null)
            {
                mapImage.sprite = mapSprite;
            }
            mapImage.preserveAspect = true;
            mapImage.raycastTarget = false;

            // 5. Tạo 17 Slot Phòng trên UI
            Transform slotsContainerTr = mapContainerObj.transform.Find("Slots_Container");
            GameObject slotsContainerObj;
            if (slotsContainerTr == null)
            {
                slotsContainerObj = new GameObject("Slots_Container", typeof(RectTransform));
                slotsContainerObj.transform.SetParent(mapContainerObj.transform, false);
            }
            else
            {
                slotsContainerObj = slotsContainerTr.gameObject;
            }
            RectTransform slotsContainerRT = slotsContainerObj.GetComponent<RectTransform>();
            slotsContainerRT.anchorMin = Vector2.zero;
            slotsContainerRT.anchorMax = Vector2.one;
            slotsContainerRT.offsetMin = Vector2.zero;
            slotsContainerRT.offsetMax = Vector2.zero;

            List<MinimapRoomSlot> createdSlots = new List<MinimapRoomSlot>();
            Dictionary<string, MinimapRoomSlot> slotDict = new Dictionary<string, MinimapRoomSlot>();

            foreach (var def in AllRoomDefinitions)
            {
                string slotName = "Slot_" + def.roomId;
                Transform slotTr = slotsContainerObj.transform.Find(slotName);
                GameObject slotObj;
                if (slotTr == null)
                {
                    slotObj = new GameObject(slotName, typeof(RectTransform), typeof(MinimapRoomSlot));
                    slotObj.transform.SetParent(slotsContainerObj.transform, false);
                }
                else
                {
                    slotObj = slotTr.gameObject;
                }

                RectTransform slotRT = slotObj.GetComponent<RectTransform>();
                slotRT.anchorMin = new Vector2(0.5f, 0.5f);
                slotRT.anchorMax = new Vector2(0.5f, 0.5f);
                slotRT.pivot = new Vector2(0.5f, 0.5f);
                slotRT.anchoredPosition = def.defaultSlotPos;
                slotRT.sizeDelta = new Vector2(48f, 48f);

                // A. Player Marker (Icon tròn viền sáng)
                Transform markerTr = slotObj.transform.Find("PlayerMarker");
                GameObject markerObj;
                if (markerTr == null)
                {
                    markerObj = new GameObject("PlayerMarker", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                    markerObj.transform.SetParent(slotObj.transform, false);
                }
                else
                {
                    markerObj = markerTr.gameObject;
                }
                RectTransform markerRT = markerObj.GetComponent<RectTransform>();
                markerRT.anchorMin = new Vector2(0.5f, 0.5f);
                markerRT.anchorMax = new Vector2(0.5f, 0.5f);
                markerRT.pivot = new Vector2(0.5f, 0.5f);
                markerRT.anchoredPosition = Vector2.zero;
                markerRT.sizeDelta = new Vector2(28f, 28f);

                Image markerImg = markerObj.GetComponent<Image>();
                markerImg.color = new Color(0.15f, 0.9f, 1f, 1f);
                markerImg.raycastTarget = false;

                var outline = markerObj.GetComponent<Outline>();
                if (outline == null) outline = markerObj.AddComponent<Outline>();
                outline.effectColor = new Color(0.05f, 0.05f, 0.05f, 0.95f);
                outline.effectDistance = new Vector2(2f, -2f);

                Transform dotTr = markerObj.transform.Find("CenterGlow");
                if (dotTr == null)
                {
                    GameObject dotObj = new GameObject("CenterGlow", typeof(RectTransform), typeof(Image));
                    dotObj.transform.SetParent(markerObj.transform, false);
                    dotTr = dotObj.transform;
                }
                RectTransform dotRT = dotTr.GetComponent<RectTransform>();
                dotRT.anchorMin = dotRT.anchorMax = dotRT.pivot = new Vector2(0.5f, 0.5f);
                dotRT.anchoredPosition = Vector2.zero;
                dotRT.sizeDelta = new Vector2(10f, 10f);
                Image dotImg = dotTr.GetComponent<Image>();
                dotImg.color = Color.white;
                dotImg.raycastTarget = false;

                markerObj.SetActive(false);

                // B. Task Marker (Dấu chấm than vàng !)
                Transform taskTr = slotObj.transform.Find("TaskMarker");
                GameObject taskObj;
                if (taskTr == null)
                {
                    taskObj = new GameObject("TaskMarker", typeof(RectTransform), typeof(Image));
                    taskObj.transform.SetParent(slotObj.transform, false);
                }
                else
                {
                    taskObj = taskTr.gameObject;
                }
                RectTransform taskRT = taskObj.GetComponent<RectTransform>();
                taskRT.anchorMin = new Vector2(1f, 1f);
                taskRT.anchorMax = new Vector2(1f, 1f);
                taskRT.pivot = new Vector2(0.5f, 0.5f);
                taskRT.anchoredPosition = new Vector2(0f, 0f);
                taskRT.sizeDelta = new Vector2(22f, 22f);

                Image taskImg = taskObj.GetComponent<Image>();
                taskImg.color = new Color(1f, 0.85f, 0.1f, 1f);
                taskImg.raycastTarget = false;

                Transform taskTxtTr = taskObj.transform.Find("Text");
                if (taskTxtTr == null)
                {
                    GameObject tObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                    tObj.transform.SetParent(taskObj.transform, false);
                    taskTxtTr = tObj.transform;
                }
                RectTransform tRT = taskTxtTr.GetComponent<RectTransform>();
                tRT.anchorMin = Vector2.zero;
                tRT.anchorMax = Vector2.one;
                tRT.offsetMin = Vector2.zero;
                tRT.offsetMax = Vector2.zero;
                TextMeshProUGUI taskTxt = taskTxtTr.GetComponent<TextMeshProUGUI>();
                taskTxt.text = "!";
                taskTxt.fontSize = 16f;
                taskTxt.fontStyle = FontStyles.Bold;
                taskTxt.alignment = TextAlignmentOptions.Center;
                taskTxt.color = Color.black;

                taskObj.SetActive(false);

                // C. Nhãn tên phòng
                Transform labelTr = slotObj.transform.Find("RoomLabel");
                GameObject labelObj;
                if (labelTr == null)
                {
                    labelObj = new GameObject("RoomLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                    labelObj.transform.SetParent(slotObj.transform, false);
                }
                else
                {
                    labelObj = labelTr.gameObject;
                }
                RectTransform labelRT = labelObj.GetComponent<RectTransform>();
                labelRT.anchorMin = new Vector2(0.5f, 0f);
                labelRT.anchorMax = new Vector2(0.5f, 0f);
                labelRT.pivot = new Vector2(0.5f, 1f);
                labelRT.anchoredPosition = new Vector2(0f, -4f);
                labelRT.sizeDelta = new Vector2(140f, 20f);

                TextMeshProUGUI roomLabel = labelObj.GetComponent<TextMeshProUGUI>();
                roomLabel.text = def.displayName;
                roomLabel.fontSize = 10f;
                roomLabel.fontStyle = FontStyles.Normal;
                roomLabel.alignment = TextAlignmentOptions.Center;
                roomLabel.color = new Color(0.75f, 0.9f, 1f, 0.75f);
                roomLabel.raycastTarget = false;

                MinimapRoomSlot slot = slotObj.GetComponent<MinimapRoomSlot>();
                slot.Configure(def.roomId, def.displayName, markerObj, markerImg, taskObj, roomLabel);

                createdSlots.Add(slot);
                slotDict[def.roomId] = slot;
            }

            // Gán tham chiếu cho Controller
            SerializedObject soController = new SerializedObject(controller);
            soController.FindProperty("mapRootPanel").objectReferenceValue = overlayObj;
            soController.FindProperty("mapCanvasGroup").objectReferenceValue = overlayCG;
            soController.FindProperty("toggleMapButton").objectReferenceValue = btn;
            soController.FindProperty("toggleButtonLabel").objectReferenceValue = btnLabel;

            SerializedProperty propSlots = soController.FindProperty("roomSlots");
            propSlots.ClearArray();
            for (int i = 0; i < createdSlots.Count; i++)
            {
                propSlots.InsertArrayElementAtIndex(i);
                propSlots.GetArrayElementAtIndex(i).objectReferenceValue = createdSlots[i];
            }
            soController.ApplyModifiedProperties();

            // 6. Tạo container quản lý các vùng phòng chuẩn tọa độ thế giới (Tránh lỗi góc xoay FBX)
            GameObject zonesRoot = GameObject.Find("--- [MINIMAP ROOM ZONES] ---");
            if (zonesRoot == null)
            {
                zonesRoot = new GameObject("--- [MINIMAP ROOM ZONES] ---");
                zonesRoot.transform.position = Vector3.zero;
                zonesRoot.transform.rotation = Quaternion.identity;
                zonesRoot.transform.localScale = Vector3.one;
                Undo.RegisterCreatedObjectUndo(zonesRoot, "Create Minimap Zones Root");
            }

            int mappedSceneRooms = 0;
            foreach (var def in AllRoomDefinitions)
            {
                GameObject roomObj = GameObject.Find(def.sceneObjectName);
                Vector3 worldPos = Vector3.zero;

                if (roomObj != null)
                {
                    worldPos = roomObj.transform.position;

                    // Gỡ bỏ RoomZone gắn sai trên object con của FBX nếu có
                    var legacyRz = roomObj.GetComponent<RoomZone>();
                    if (legacyRz != null) Undo.DestroyObjectImmediate(legacyRz);
                }
                else
                {
                    Debug.LogWarning($"[MinimapSetup] Không tìm thấy object phòng '{def.sceneObjectName}' trong scene hiện tại.");
                    continue;
                }

                // Tạo hoặc cập nhật GameObject Zone riêng chuẩn thế giới
                string zoneName = "Zone_" + def.roomId;
                Transform zoneTr = zonesRoot.transform.Find(zoneName);
                GameObject zoneObj;
                if (zoneTr == null)
                {
                    zoneObj = new GameObject(zoneName);
                    zoneObj.transform.SetParent(zonesRoot.transform, false);
                    Undo.RegisterCreatedObjectUndo(zoneObj, "Create RoomZone GameObject");
                }
                else
                {
                    zoneObj = zoneTr.gameObject;
                }

                Undo.RecordObject(zoneObj.transform, "Position Zone");
                zoneObj.transform.position = worldPos;
                zoneObj.transform.rotation = Quaternion.identity; // Luôn thẳng theo trục thế giới
                zoneObj.transform.localScale = Vector3.one;

                // Thêm BoxCollider trước
                BoxCollider box = zoneObj.GetComponent<BoxCollider>();
                if (box == null) box = zoneObj.AddComponent<BoxCollider>();
                box.isTrigger = true;
                float height = Mathf.Max(def.defaultTriggerSize.y, 12f);
                box.size = new Vector3(def.defaultTriggerSize.x, height, def.defaultTriggerSize.z);
                box.center = new Vector3(0f, height * 0.5f - 1f, 0f); // Phủ từ -1m dưới sàn lên +11m trên cao

                // Thêm RoomZone sau khi đã có Collider
                RoomZone rz = zoneObj.GetComponent<RoomZone>();
                if (rz == null) rz = zoneObj.AddComponent<RoomZone>();

                slotDict.TryGetValue(def.roomId, out var slot);
                rz.Configure(def.roomId, def.displayName, slot);

                mappedSceneRooms++;
                Debug.Log($"<color=#00FFA3>[MinimapSetup] Đã thiết lập vùng phòng thế giới: {zoneName} tại {worldPos} <--> Slot_{def.roomId}</color>");
            }

            // 7. Lưu Prefab MinimapUI để tái sử dụng
            try
            {
                string dir = Path.GetDirectoryName(PREFAB_SAVE_PATH);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                PrefabUtility.SaveAsPrefabAssetAndConnect(canvasObj, PREFAB_SAVE_PATH, InteractionMode.AutomatedAction);
                Debug.Log($"<color=#00FFA3>[MinimapSetup] Đã lưu Prefab thành công tại: {PREFAB_SAVE_PATH}</color>");
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[MinimapSetup] Không thể lưu Prefab: " + ex.Message);
            }

            // Mặc định ẩn overlay ban đầu
            overlayObj.SetActive(false);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);

            Debug.Log($"<color=#00FFA3>[MinimapSetup] Thiết lập thành công: Đã map {mappedSceneRooms}/17 phòng trong Scene '{activeScene.name}'!</color>");
        }
    }
}
#endif
