using System.IO;
using Fusion;
using Outbreak.Interaction;
using Outbreak.Inventory;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

namespace OUTBREAK.Editor
{
    public static class DCATabletItemBuilder
    {
        private const string DCAPrefabFolder = "Assets/Prefab/DCA";
        private const string ItemDataFolder = "Assets/Prefab/Invertory/ItemData";
        private const string IconsFolder = "Assets/Prefab/Invertory/Icons";

        [InitializeOnLoadMethod]
        private static void OnEditorReload()
        {
            EditorApplication.delayCall += () =>
            {
                // Tự động kiểm tra và cập nhật Prefab + ItemData
                string prefabPath = $"{DCAPrefabFolder}/DCA_Tablet_Pickup.prefab";
                string itemDataPath = $"{ItemDataFolder}/item_dca_tablet.asset";
                
                GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                bool needsBuild = existingPrefab == null || !File.Exists(itemDataPath) || 
                                  existingPrefab.GetComponentInChildren<OUTBREAK.DCA.DCATabletScreenController>(true) == null;

                if (needsBuild)
                {
                    Debug.Log("[DCATabletItemBuilder] Đang cập nhật Prefab & DCATabletScreenController cho DCA Tablet...");
                    BuildTabletItem();
                }

                FixSceneHUDCanvas();
                EnsureDoorButtonsConfigured();

                // Tự động quét Scene hiện tại
                var scene = SceneManager.GetActiveScene();
                if (scene.isLoaded)
                {
                    CheckAndReplaceRawTabletInScene(scene, false);
                }
            };
        }

        [MenuItem("OUTBREAK/DCA/4. Chuan hoa Door Buttons (SpriteSwap & Outline)", false, 4)]
        public static void EnsureDoorButtonsConfigured()
        {
            string tabletPrefabPath = $"{DCAPrefabFolder}/DCA_Tablet_Pickup.prefab";
            GameObject tabletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(tabletPrefabPath);
            if (tabletPrefab != null)
            {
                var container = FindDoorContainer(tabletPrefab);
                if (container != null)
                {
                    bool modified = false;
                    for (int i = 0; i < container.childCount; i++)
                    {
                        var child = container.GetChild(i);
                        var btn = child.GetComponent<Button>();
                        if (btn != null)
                        {
                            if (btn.transition != Selectable.Transition.SpriteSwap)
                            {
                                btn.transition = Selectable.Transition.SpriteSwap;
                                modified = true;
                            }
                            var img = child.GetComponent<Image>();
                            if (img != null && btn.targetGraphic != img)
                            {
                                btn.targetGraphic = img;
                                modified = true;
                            }

                            var outline = child.GetComponent<Outline>();
                            if (outline == null)
                            {
                                outline = child.gameObject.AddComponent<Outline>();
                                outline.effectColor = new Color(0f, 0.95f, 1f, 1f);
                                outline.effectDistance = new Vector2(2f, 2f);
                                outline.enabled = false;
                                modified = true;
                            }

                            var mr = child.GetComponent<MeshRenderer>();
                            if (mr != null)
                            {
                                Object.DestroyImmediate(mr, true);
                                modified = true;
                            }
                        }
                    }

                    if (modified)
                    {
                        EditorUtility.SetDirty(tabletPrefab);
                        AssetDatabase.SaveAssets();
                        Debug.Log("[DCATabletItemBuilder] Đã chuẩn hóa SpriteSwap và Outline cho các nút cửa trong DCA_Tablet_Pickup.prefab!");
                    }
                }
            }

            string dashboardPath = "Assets/UI/DCA_Dashboard_Canvas.prefab";
            GameObject dashboardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(dashboardPath);
            if (dashboardPrefab != null)
            {
                var container = FindDoorContainer(dashboardPrefab);
                if (container != null)
                {
                    bool modified = false;
                    for (int i = 0; i < container.childCount; i++)
                    {
                        var child = container.GetChild(i);
                        var btn = child.GetComponent<Button>();
                        if (btn != null)
                        {
                            if (btn.transition != Selectable.Transition.SpriteSwap)
                            {
                                btn.transition = Selectable.Transition.SpriteSwap;
                                modified = true;
                            }

                            var outline = child.GetComponent<Outline>();
                            if (outline == null)
                            {
                                outline = child.gameObject.AddComponent<Outline>();
                                outline.effectColor = new Color(0f, 0.95f, 1f, 1f);
                                outline.effectDistance = new Vector2(2f, 2f);
                                outline.enabled = false;
                                modified = true;
                            }
                        }
                    }

                    if (modified)
                    {
                        EditorUtility.SetDirty(dashboardPrefab);
                        AssetDatabase.SaveAssets();
                        Debug.Log("[DCATabletItemBuilder] Đã chuẩn hóa SpriteSwap cho các nút cửa trong DCA_Dashboard_Canvas.prefab!");
                    }
                }
            }
        }

        private static Transform FindDoorContainer(GameObject root)
        {
            if (root == null) return null;
            var allTrans = root.GetComponentsInChildren<Transform>(true);
            foreach (var t in allTrans)
            {
                if (t.name.Equals("Door_Buttons_Container", System.StringComparison.OrdinalIgnoreCase))
                    return t;
            }
            return null;
        }

        [MenuItem("OUTBREAK/DCA/1. Cai dat May Tinh Bang DCA vao Scene (Tu dong)", false, 1)]
        public static void MenuSetupAndReplaceTablet()
        {
            FixSceneHUDCanvas();
            BuildTabletItem();
            var scene = SceneManager.GetActiveScene();
            CheckAndReplaceRawTabletInScene(scene, true);
        }

        private static void FixSceneHUDCanvas()
        {
            // Khôi phục Canvas DCA_Dashboard_Canvas trên HUD của Scene về Screen Space - Overlay để phục vụ phím C
            var allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var c in allCanvases)
            {
                if (c.gameObject.name == "DCA_Dashboard_Canvas" && c.transform.parent != null && c.transform.parent.name == "DCA")
                {
                    if (c.renderMode != RenderMode.ScreenSpaceOverlay)
                    {
                        c.renderMode = RenderMode.ScreenSpaceOverlay;
                        EditorUtility.SetDirty(c);
                        Debug.Log("[DCATabletItemBuilder] Đã khôi phục DCA_Dashboard_Canvas trên HUD về Screen Space - Overlay cho phím C!");
                    }
                }
            }
        }

        [MenuItem("OUTBREAK/DCA/2. Tao Prefab va ItemData Tablet", false, 2)]
        public static void BuildTabletItem()
        {
            if (!Directory.Exists(DCAPrefabFolder)) Directory.CreateDirectory(DCAPrefabFolder);
            if (!Directory.Exists(ItemDataFolder)) Directory.CreateDirectory(ItemDataFolder);

            AssetDatabase.Refresh();

            // 1. Tải mô hình scifi_tablet.glb
            GameObject tabletModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/DCA/scifi_tablet.glb");
            if (tabletModel == null)
            {
                Debug.LogError("[DCATabletItemBuilder] Không tìm thấy model Assets/Prefab/DCA/scifi_tablet.glb!");
                return;
            }

            Sprite tabletIcon = null;
            Object[] dcaAssets = AssetDatabase.LoadAllAssetsAtPath($"{DCAPrefabFolder}/DCATablet.png");
            foreach (var asset in dcaAssets)
            {
                if (asset is Sprite s && s.name == "DCATablet_0")
                {
                    tabletIcon = s;
                    break;
                }
            }
            if (tabletIcon == null)
            {
                tabletIcon = AssetDatabase.LoadAssetAtPath<Sprite>($"{DCAPrefabFolder}/DCATablet.png");
            }
            if (tabletIcon == null)
            {
                tabletIcon = AssetDatabase.LoadAssetAtPath<Sprite>(IconsFolder + "/Radar_Icon.png");
            }

            // 2. Tạo Prefab nhặt DCA_Tablet_Pickup có gắn sẵn World Space Canvas trên mặt kính
            NetworkObject tabletPrefab = BuildPickup(
                "DCA_Tablet_Pickup",
                "item_dca_tablet",
                "Máy Tính Bảng DCA",
                tabletModel,
                targetMaxDim: 0.33f,
                customRotation: Quaternion.Euler(-90f, 0f, 0f), // Màn hình ngửa lên trên
                mass: 1.0f
            );

            // 3. Tạo ScriptableObject ItemData
            ItemData tabletData = CreateOrUpdateItemData(
                "item_dca_tablet",
                "item_dca_tablet",
                "Máy Tính Bảng DCA",
                "Thiết bị điều khiển chiến thuật của DCA Operator. Thao tác trực tiếp trên màn hình: [Z]: Chuyển mục | [X]: Kích hoạt | [Q]/[E]: Chọn Cửa trên Bản đồ | [Space]: Đóng/Khóa Cửa.",
                tabletIcon,
                maxStack: 1,
                tabletPrefab,
                heldScale: 1.0f,
                heldPos: new Vector3(0.04f, 0.02f, 0.14f),
                heldRot: new Vector3(45f, -10f, 0f)
            );

            // 4. Đăng ký vào ItemDatabase
            RegisterToDatabase(tabletData);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[DCATabletItemBuilder] Đã tạo thành công Prefab DCA_Tablet_Pickup với màn hình hiển thị trực tiếp!");
        }

        [MenuItem("OUTBREAK/DCA/3. Dat Tablet len ban gan DCA Spawn", false, 3)]
        public static void PlaceTabletInScene()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{DCAPrefabFolder}/DCA_Tablet_Pickup.prefab");
            if (prefab == null)
            {
                BuildTabletItem();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{DCAPrefabFolder}/DCA_Tablet_Pickup.prefab");
            }

            if (prefab == null)
            {
                Debug.LogError("[DCATabletItemBuilder] Không tìm thấy DCA_Tablet_Pickup.prefab!");
                return;
            }

            Vector3 placePos = new Vector3(-68.21f, 1.19f, -19.6f);
            var spawnPoints = Object.FindObjectsByType<OUTBREAK.Game.RoleSpawnPoint>(FindObjectsSortMode.None);
            foreach (var sp in spawnPoints)
            {
                if (sp.TargetRole == OUTBREAK.Core.PlayerRole.DCA)
                {
                    placePos = sp.transform.position + sp.transform.forward * 1.5f + Vector3.up * 0.85f;
                    break;
                }
            }

            // Raycast downward để đặt chính xác lên mặt bàn / sàn
            if (Physics.Raycast(placePos + Vector3.up * 1f, Vector3.down, out RaycastHit hit, 5f))
            {
                placePos = hit.point + Vector3.up * 0.02f;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = placePos;
            instance.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
            Undo.RegisterCreatedObjectUndo(instance, "Place DCA Tablet in Scene");
            Selection.activeGameObject = instance;
            EditorSceneManager.MarkSceneDirty(instance.scene);

            Debug.Log($"[DCATabletItemBuilder] Đã đặt DCA Tablet tại vị trí: {placePos} trong scene hiện tại.");
        }

        private static void CheckAndReplaceRawTabletInScene(Scene scene, bool notifyIfNone)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{DCAPrefabFolder}/DCA_Tablet_Pickup.prefab");
            if (prefab == null) return;

            // Tìm vật thể scifi_tablet chưa có màn hình hoặc chưa có ItemPickupInteractable
            GameObject rawTablet = null;
            var roots = scene.GetRootGameObjects();
            foreach (var r in roots)
            {
                if (r != null && r.name.ToLower().Contains("scifi_tablet") && (r.GetComponent<ItemPickupInteractable>() == null || r.transform.Find("TabletScreenCanvas") == null))
                {
                    rawTablet = r;
                    break;
                }
            }

            if (rawTablet != null)
            {
                Vector3 originalPos = rawTablet.transform.position;
                Quaternion originalRot = rawTablet.transform.rotation;

                // Raycast xuống để đặt vừa chạm mặt bàn/sàn nếu vật thể đang lơ lửng
                if (Physics.Raycast(originalPos + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 4f))
                {
                    originalPos = hit.point + Vector3.up * 0.02f;
                }

                Undo.DestroyObjectImmediate(rawTablet);

                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.transform.position = originalPos;
                instance.transform.rotation = Quaternion.Euler(0f, originalRot.eulerAngles.y, 0f);

                Undo.RegisterCreatedObjectUndo(instance, "Convert Raw Tablet To DCA_Tablet_Pickup");
                Selection.activeGameObject = instance;
                EditorSceneManager.MarkSceneDirty(scene);

                Debug.Log($"[DCATabletItemBuilder] Đã tự động cập nhật DCA_Tablet_Pickup có màn hình trực tiếp tại {originalPos}!");
            }
            else if (notifyIfNone)
            {
                PlaceTabletInScene();
            }
        }

        private static NetworkObject BuildPickup(
            string prefabName,
            string itemId,
            string itemName,
            GameObject modelAsset,
            float targetMaxDim,
            Quaternion customRotation,
            float mass)
        {
            string savePath = $"{DCAPrefabFolder}/{prefabName}.prefab";
            GameObject root = new GameObject(prefabName);
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            try
            {
                // 1. NetworkObject
                var netObj = root.AddComponent<NetworkObject>();

                // 2. Rigidbody
                var rb = root.AddComponent<Rigidbody>();
                rb.mass = mass;
                rb.linearDamping = 0.8f;
                rb.angularDamping = 0.8f;
                rb.interpolation = RigidbodyInterpolation.None;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

                // 3. ItemPickupInteractable
                var pickup = root.AddComponent<ItemPickupInteractable>();
                SerializedObject so = new SerializedObject(pickup);
                so.FindProperty("itemId").stringValue = itemId;
                so.FindProperty("itemName").stringValue = itemName;
                so.FindProperty("amount").intValue = 1;
                so.FindProperty("maxInteractionDistance").floatValue = 3.5f;
                so.FindProperty("holdDuration").floatValue = 0.5f;
                so.FindProperty("promptMessage").stringValue = "Nhặt Máy Tính Bảng DCA";
                so.ApplyModifiedPropertiesWithoutUndo();

                // 4. NetworkTransform
                root.AddComponent<NetworkTransform>();

                // 5. InteractableOutline
                root.AddComponent<InteractableOutline>();

                // 6. Visual Model Child
                GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
                PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                visual.name = "Model";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = customRotation;

                // 7. Scale kích thước phù hợp (Tablet cầm tay ~33cm)
                Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    Bounds bounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                    {
                        bounds.Encapsulate(renderers[i].bounds);
                    }

                    float currentMax = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
                    if (currentMax > 0.0001f)
                    {
                        float scaleFactor = targetMaxDim / currentMax;
                        visual.transform.localScale = Vector3.one * scaleFactor;
                    }

                    // Pivot Centering
                    Bounds scaledBounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                    {
                        scaledBounds.Encapsulate(renderers[i].bounds);
                    }
                    Vector3 centerOffset = root.transform.InverseTransformPoint(scaledBounds.center);
                    visual.transform.localPosition = -centerOffset;
                }
                else
                {
                    visual.transform.localScale = Vector3.one * targetMaxDim;
                }

                // 8. Gắn màn hình World Space Canvas trực tiếp lên mặt kính máy tính bảng (Object_4)
                AttachTabletScreenCanvas(root);

                // 9. BoxCollider vừa vặn với biên độ rộng rãi để ngắm nhặt dễ dàng
                var col = root.AddComponent<BoxCollider>();
                Renderer[] finalRenderers = visual.GetComponentsInChildren<Renderer>();
                if (finalRenderers.Length > 0)
                {
                    Bounds finalBounds = finalRenderers[0].bounds;
                    for (int i = 1; i < finalRenderers.Length; i++)
                    {
                        finalBounds.Encapsulate(finalRenderers[i].bounds);
                    }
                    col.center = root.transform.InverseTransformPoint(finalBounds.center);
                    Vector3 sz = finalBounds.size;
                    sz.x = Mathf.Max(sz.x, 0.35f);
                    sz.y = Mathf.Max(sz.y, 0.15f);
                    sz.z = Mathf.Max(sz.z, 0.22f);
                    col.size = sz;
                }
                else
                {
                    col.size = new Vector3(0.35f, 0.15f, 0.22f);
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, savePath);
                return saved.GetComponent<NetworkObject>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void AttachTabletScreenCanvas(GameObject root)
        {
            GameObject dashboardAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UI/DCA_Dashboard_Canvas.prefab");
            if (dashboardAsset == null)
            {
                Debug.LogWarning("[DCATabletItemBuilder] Không tìm thấy Assets/UI/DCA_Dashboard_Canvas.prefab!");
                return;
            }

            GameObject screenCanvas = (GameObject)PrefabUtility.InstantiatePrefab(dashboardAsset, root.transform);
            PrefabUtility.UnpackPrefabInstance(screenCanvas, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            screenCanvas.name = "TabletScreenCanvas";

            Canvas canvas = screenCanvas.GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.overrideSorting = true;
                canvas.sortingOrder = 20;
            }

            // Gỡ bỏ CanvasScaler màn hình chuẩn để chuyển sang chế độ World
            var scaler = screenCanvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                scaler.scaleFactor = 1f;
                scaler.dynamicPixelsPerUnit = 2f;
            }

            RectTransform rt = screenCanvas.GetComponent<RectTransform>();
            if (rt != null)
            {
                // Vị trí nằm ngay trên mặt kính màn hình tablet (+Y mặt trên):
                // Model nằm ngang, mặt kính ngửa lên (+Y). 
                // Model có chiều cao Y ~ 0.035m (mặt trên là +0.018m). Đặt Canvas tại Y = 0.022m để nổi hẳn lên trên mặt kính
                rt.localPosition = new Vector3(0f, 0.022f, 0f);
                rt.localRotation = Quaternion.Euler(90f, 0f, 0f); // Màn hình ngửa lên trời (hướng +Y)
                rt.sizeDelta = new Vector2(1920f, 820f);
                rt.localScale = Vector3.one * 0.0001496f; // Thu nhỏ Canvas 1920x820 vừa khít kích thước máy tính bảng (28.7cm x 12.3cm)
            }

            // Kích hoạt Main_Dashboard_Panel để màn hình tablet luôn sáng và hiển thị menu sẵn
            Transform mainPanel = screenCanvas.transform.Find("Main_Dashboard_Panel");
            if (mainPanel != null)
            {
                mainPanel.gameObject.SetActive(true);

                var bgImage = mainPanel.GetComponent<Image>();
                if (bgImage != null)
                {
                    bgImage.color = new Color(0.04f, 0.07f, 0.11f, 0.98f);
                    bgImage.raycastTarget = false;
                }

                RectTransform panelRt = mainPanel.GetComponent<RectTransform>();
                if (panelRt != null)
                {
                    panelRt.anchorMin = Vector2.zero;
                    panelRt.anchorMax = Vector2.one;
                    panelRt.offsetMin = Vector2.zero;
                    panelRt.offsetMax = Vector2.zero;
                }

                // Hiển thị sẵn View_Minimap trên màn hình tablet
                Transform viewMinimap = mainPanel.Find("View_Minimap") ?? mainPanel.Find("View_MiniMap");
                if (viewMinimap != null)
                {
                    viewMinimap.gameObject.SetActive(true);
                }

                // Tắt View_Radar và View_GeneratorStatus để không bị đè lên nhau
                Transform viewRadar = mainPanel.Find("View_Radar");
                if (viewRadar != null)
                {
                    viewRadar.gameObject.SetActive(false);
                }

                Transform viewGenerator = mainPanel.Find("View_GeneratorStatus");
                if (viewGenerator != null)
                {
                    viewGenerator.gameObject.SetActive(false);
                }

                // Tắt nút đóng dashboard trên màn hình vật lý (vì màn hình vật lý trên thân máy luôn bật)
                Transform btnClose = mainPanel.Find("Btn_CloseDashboard") ?? mainPanel.Find("Navigation_Bar/Btn_CloseDashboard");
                if (btnClose != null)
                {
                    btnClose.gameObject.SetActive(false);
                }
            }

            // Gắn DCATabletScreenController để người chơi điều khiển trực tiếp trên màn hình máy tính bảng bằng phím Z, X, ESC
            var controller = screenCanvas.GetComponent<OUTBREAK.DCA.DCATabletScreenController>();
            if (controller == null)
            {
                screenCanvas.AddComponent<OUTBREAK.DCA.DCATabletScreenController>();
            }

            // Cấu hình ItemRadarScanner cho máy tính bảng: dotPrefab & 3 bộ lọc mục tiêu
            var radarScanner = screenCanvas.GetComponentInChildren<OUTBREAK.UI.ItemRadarScanner>(true);
            if (radarScanner != null)
            {
                if (radarScanner.dotPrefab == null)
                {
                    radarScanner.dotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/UI/RadarScanner/Dot Prefab.prefab");
                }
                if (radarScanner.targetItemIdFilters == null)
                {
                    radarScanner.targetItemIdFilters = new System.Collections.Generic.List<string>();
                }
                if (!radarScanner.targetItemIdFilters.Contains("item_flashlight"))
                    radarScanner.targetItemIdFilters.Add("item_flashlight");
                if (!radarScanner.targetItemIdFilters.Contains("item_gold_coin"))
                    radarScanner.targetItemIdFilters.Add("item_gold_coin");
                if (!radarScanner.targetItemIdFilters.Contains("item_radar"))
                    radarScanner.targetItemIdFilters.Add("item_radar");
            }
        }

        private static ItemData CreateOrUpdateItemData(
            string assetFileName,
            string itemId,
            string itemName,
            string description,
            Sprite icon,
            int maxStack,
            NetworkObject pickupPrefab,
            float heldScale,
            Vector3 heldPos,
            Vector3 heldRot)
        {
            string path = $"{ItemDataFolder}/{assetFileName}.asset";
            ItemData data = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(data, path);
            }

            SerializedObject so = new SerializedObject(data);
            so.FindProperty("itemId").stringValue = itemId;
            so.FindProperty("itemName").stringValue = itemName;
            so.FindProperty("description").stringValue = description;
            if (icon != null) so.FindProperty("icon").objectReferenceValue = icon;
            so.FindProperty("maxStack").intValue = maxStack;
            so.FindProperty("dropPrefab").objectReferenceValue = pickupPrefab;
            so.FindProperty("heldScale").floatValue = heldScale;
            so.FindProperty("heldPositionOffset").vector3Value = heldPos;
            so.FindProperty("heldRotationOffset").vector3Value = heldRot;
            so.FindProperty("animPose").intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(data);
            return data;
        }

        private static void RegisterToDatabase(ItemData tabletData)
        {
            string dbPath = "Assets/Prefab/Invertory/ItemDatabase.asset";
            ItemDatabase db = AssetDatabase.LoadAssetAtPath<ItemDatabase>(dbPath);
            if (db == null)
            {
                Debug.LogWarning("[DCATabletItemBuilder] Không tìm thấy ItemDatabase.asset!");
                return;
            }

            SerializedObject so = new SerializedObject(db);
            SerializedProperty itemsProp = so.FindProperty("items");

            bool exists = false;
            for (int i = 0; i < itemsProp.arraySize; i++)
            {
                if (itemsProp.GetArrayElementAtIndex(i).objectReferenceValue == tabletData)
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                int idx = itemsProp.arraySize;
                itemsProp.InsertArrayElementAtIndex(idx);
                itemsProp.GetArrayElementAtIndex(idx).objectReferenceValue = tabletData;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(db);
                Debug.Log($"[DCATabletItemBuilder] Đã thêm {tabletData.itemName} vào ItemDatabase.");
            }
        }
    }
}

