using System.IO;
using Fusion;
using Outbreak.Crafting;
using Outbreak.Interaction;
using Outbreak.Inventory;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UI;

namespace OUTBREAK.Editor
{
    public static class CraftingContentBuilder
    {
        private const string Root = "Assets/Prefab/Crafting";
        private const string ResourceRoot = Root + "/Resources";
        private const string RecipeRoot = Root + "/Recipes";
        private const string ItemRoot = "Assets/Prefab/Invertory/Items";
        private const string IconRoot = "Assets/Resources/UI/CraftingIcons";
        private const string UiRoot = "Assets/Resources/UI";

        [MenuItem("OUTBREAK/Setup/Rebuild Survivor Crafting Content")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(ResourceRoot);
            Directory.CreateDirectory(RecipeRoot);
            Directory.CreateDirectory(IconRoot);
            Directory.CreateDirectory(UiRoot);
            AssetDatabase.Refresh();

            Material steel = Material("CraftSteel", new Color(0.23f, 0.29f, 0.31f), 0.7f, 0.25f);
            Material dark = Material("CraftDark", new Color(0.065f, 0.085f, 0.095f), 0.8f, 0.2f);
            Material white = Material("MedicalWhite", new Color(0.82f, 0.86f, 0.84f), 0.35f, 0.15f);
            Material red = Material("MedicalRed", new Color(0.75f, 0.055f, 0.045f), 0.4f, 0.2f);
            Material teal = Material("MedicalTeal", new Color(0.04f, 0.55f, 0.5f), 0.3f, 0.15f);
            Material glass = Material("AntisepticGlass", new Color(0.24f, 0.75f, 0.72f, 0.75f), 0.1f, 0.05f, true);

            Sprite bandageIcon = BuildIcon("Bandage", new Color(0.9f, 0.82f, 0.66f), IconKind.Bandage);
            Sprite antisepticIcon = BuildIcon("Antiseptic", new Color(0.2f, 0.9f, 0.78f), IconKind.Bottle);
            Sprite caseIcon = BuildIcon("MedicalCase", new Color(0.95f, 0.18f, 0.14f), IconKind.Case);

            NetworkObject bandagePrefab = BuildPickup(
                "BandageBundle",
                "resource_bandage",
                "Băng Gạc",
                ResourceRoot + "/BandageBundle.prefab",
                root => BuildBandage(root, white, red));
            NetworkObject antisepticPrefab = BuildPickup(
                "AntisepticBottle",
                "resource_antiseptic",
                "Dung Dịch Sát Khuẩn",
                ResourceRoot + "/AntisepticBottle.prefab",
                root => BuildAntiseptic(root, glass, white, teal));
            NetworkObject casePrefab = BuildPickup(
                "EmptyMedicalCase",
                "resource_medical_case",
                "Hộp Y Tế Rỗng",
                ResourceRoot + "/EmptyMedicalCase.prefab",
                root => BuildMedicalCase(root, red, white, dark));

            ItemData bandage = Item(
                "Item_Bandage",
                "resource_bandage",
                "Băng Gạc",
                "Vật tư sạch dùng để băng bó và lắp Hộp Cứu Thương.",
                bandageIcon,
                5,
                bandagePrefab);
            ItemData antiseptic = Item(
                "Item_Antiseptic",
                "resource_antiseptic",
                "Dung Dịch Sát Khuẩn",
                "Dung dịch y tế dùng để khử khuẩn khi chế tạo.",
                antisepticIcon,
                3,
                antisepticPrefab);
            ItemData medicalCase = Item(
                "Item_EmptyMedicalCase",
                "resource_medical_case",
                "Hộp Y Tế Rỗng",
                "Vỏ hộp bảo quản vật tư sơ cứu.",
                caseIcon,
                2,
                casePrefab);

            ItemDatabase itemDatabase = AssetDatabase.LoadAssetAtPath<ItemDatabase>(
                "Assets/Prefab/Invertory/ItemDatabase.asset");
            AddToItemDatabase(itemDatabase, bandage);
            AddToItemDatabase(itemDatabase, antiseptic);
            AddToItemDatabase(itemDatabase, medicalCase);

            ItemData medkit = itemDatabase != null ? itemDatabase.GetById("item_medkit") : null;
            CraftingRecipe recipe = BuildMedkitRecipe(medkit);
            CraftingRecipeDatabase recipeDatabase = BuildRecipeDatabase(recipe);
            BuildStationPrefab(recipeDatabase, steel, dark, white, red, teal);
            BuildCraftingUiPrefab();
            BuildUnlockContent(itemDatabase, recipeDatabase, glass, white, teal);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Crafting] Survivor Medkit recipe, ingredients, UI and complete prefabs generated.");
        }

        private static void BuildUnlockContent(ItemDatabase items, CraftingRecipeDatabase database,
            Material glass, Material white, Material teal)
        {
            string[] ids = { "syringe", "antibody", "stimulant" };
            string[] names = { "Ống Tiêm", "Mẫu Kháng Thể", "Hoạt Chất Kích Thích" };
            for (int i = 0; i < ids.Length; i++)
            {
                var icon = BuildIcon(ids[i], i == 1 ? Color.cyan : i == 2 ? Color.yellow : Color.white, IconKind.Bottle);
                var prefab = BuildPickup(ids[i], "resource_" + ids[i], names[i], ResourceRoot + "/" + ids[i] + ".prefab",
                    root => BuildAntiseptic(root, glass, white, teal));
                AddToItemDatabase(items, Item("Item_" + ids[i], "resource_" + ids[i], names[i],
                    "Nguyên liệu chế tạo y tế.", icon, 5, prefab));
            }
            var so = new SerializedObject(database);
            var list = so.FindProperty("recipes"); list.arraySize = 3;
            for (int i = 1; i <= 2; i++)
            {
                string id = i == 1 ? "vaccine" : "adrenaline";
                string path = RecipeRoot + "/Recipe_" + id + ".asset";
                var recipe = AssetDatabase.LoadAssetAtPath<CraftingRecipe>(path);
                if (recipe == null) { recipe = ScriptableObject.CreateInstance<CraftingRecipe>(); AssetDatabase.CreateAsset(recipe, path); }
                recipe.recipeId = "recipe_" + id; recipe.displayName = i == 1 ? "Vaccine" : "Adrenaline";
                recipe.description = i == 1 ? "Chữa bệnh và xóa tích lũy trạng thái." : "Hỗ trợ thể lực và di chuyển.";
                recipe.outputItemId = i == 1 ? "item_vaccine" : "item_adrenaline";
                var output = items.GetById(recipe.outputItemId);
                if (output == null) throw new System.InvalidOperationException("Missing output: " + recipe.outputItemId);
                recipe.icon = output.icon; recipe.craftDuration = 6; recipe.skillPointCost = 0;
                recipe.unlockedByDefault = false; recipe.unlockIndex = i; recipe.unlockCost = 1;
                recipe.ingredients = new[] {
                    new CraftingIngredient { itemId = "resource_syringe", amount = 1 },
                    new CraftingIngredient { itemId = i == 1 ? "resource_antibody" : "resource_stimulant", amount = 1 },
                    new CraftingIngredient { itemId = "resource_antiseptic", amount = 1 }
                };
                EditorUtility.SetDirty(recipe); list.GetArrayElementAtIndex(i).objectReferenceValue = recipe;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Directory.CreateDirectory(Root + "/SpawnPoints");
            var point = new GameObject("CraftingLootSpawnPoint", typeof(CraftingLootSpawnPoint));
            PrefabUtility.SaveAsPrefabAsset(point, Root + "/SpawnPoints/CraftingLootSpawnPoint.prefab");
            Object.DestroyImmediate(point);
            // Convenient linked prefab for designers; runtime still loads the Resources prefab.
            Directory.CreateDirectory(Root + "/UI");
            var ui = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(UiRoot + "/CraftingUI.prefab"));
            PrefabUtility.SaveAsPrefabAsset(ui, Root + "/UI/CraftingUI.prefab");
            Object.DestroyImmediate(ui);
        }

        private static NetworkObject BuildPickup(
            string prefabName,
            string itemId,
            string itemName,
            string path,
            System.Action<Transform> buildVisual)
        {
            GameObject root = new GameObject(prefabName);
            try
            {
                root.AddComponent<NetworkObject>();
                root.AddComponent<NetworkTransform>();
                BoxCollider collider = root.AddComponent<BoxCollider>();
                collider.size = new Vector3(0.5f, 0.35f, 0.5f);
                Rigidbody body = root.AddComponent<Rigidbody>();
                body.mass = 0.6f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.Continuous;
                ItemPickupInteractable pickup = root.AddComponent<ItemPickupInteractable>();
                SerializedObject so = new SerializedObject(pickup);
                so.FindProperty("itemId").stringValue = itemId;
                so.FindProperty("itemName").stringValue = itemName;
                so.FindProperty("amount").intValue = 1;
                so.FindProperty("maxInteractionDistance").floatValue = 3.5f;
                so.ApplyModifiedPropertiesWithoutUndo();
                buildVisual(root.transform);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                return prefab.GetComponent<NetworkObject>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildBandage(Transform root, Material white, Material red)
        {
            Primitive("Roll", PrimitiveType.Cylinder, root, new Vector3(0f, 0.16f, 0f),
                new Vector3(0.22f, 0.16f, 0.22f), Quaternion.Euler(90f, 0f, 0f), white);
            Primitive("Stripe", PrimitiveType.Cylinder, root, new Vector3(0f, 0.16f, 0f),
                new Vector3(0.225f, 0.055f, 0.225f), Quaternion.Euler(90f, 0f, 0f), red);
            Primitive("LooseEnd", PrimitiveType.Cube, root, new Vector3(0.18f, 0.12f, 0f),
                new Vector3(0.25f, 0.05f, 0.18f), Quaternion.Euler(0f, 18f, 0f), white);
        }

        private static void BuildAntiseptic(Transform root, Material glass, Material white, Material teal)
        {
            Primitive("Bottle", PrimitiveType.Cylinder, root, new Vector3(0f, 0.18f, 0f),
                new Vector3(0.16f, 0.28f, 0.16f), Quaternion.identity, glass);
            Primitive("Shoulder", PrimitiveType.Sphere, root, new Vector3(0f, 0.35f, 0f),
                new Vector3(0.17f, 0.11f, 0.17f), Quaternion.identity, glass);
            Primitive("Cap", PrimitiveType.Cylinder, root, new Vector3(0f, 0.46f, 0f),
                new Vector3(0.11f, 0.08f, 0.11f), Quaternion.identity, teal);
            Primitive("Label", PrimitiveType.Cube, root, new Vector3(0f, 0.2f, -0.155f),
                new Vector3(0.23f, 0.17f, 0.012f), Quaternion.identity, white);
        }

        private static void BuildMedicalCase(Transform root, Material red, Material white, Material dark)
        {
            Primitive("Case", PrimitiveType.Cube, root, new Vector3(0f, 0.2f, 0f),
                new Vector3(0.58f, 0.34f, 0.42f), Quaternion.identity, red);
            Primitive("LidLine", PrimitiveType.Cube, root, new Vector3(0f, 0.28f, -0.215f),
                new Vector3(0.5f, 0.025f, 0.02f), Quaternion.identity, dark);
            Primitive("CrossVertical", PrimitiveType.Cube, root, new Vector3(0f, 0.2f, -0.218f),
                new Vector3(0.08f, 0.2f, 0.02f), Quaternion.identity, white);
            Primitive("CrossHorizontal", PrimitiveType.Cube, root, new Vector3(0f, 0.2f, -0.218f),
                new Vector3(0.2f, 0.08f, 0.02f), Quaternion.identity, white);
            Primitive("Handle", PrimitiveType.Cube, root, new Vector3(0f, 0.45f, 0f),
                new Vector3(0.24f, 0.06f, 0.06f), Quaternion.identity, dark);
        }

        private static ItemData Item(
            string assetName,
            string itemId,
            string displayName,
            string description,
            Sprite icon,
            int maxStack,
            NetworkObject dropPrefab)
        {
            string path = ItemRoot + "/" + assetName + ".asset";
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(item, path);
            }
            item.itemId = itemId;
            item.itemName = displayName;
            item.description = description;
            item.icon = icon;
            item.maxStack = maxStack;
            item.itemType = ItemType.Resource;
            item.dropPrefab = dropPrefab;
            item.throwForce = 7f;
            item.throwAngle = 12f;
            item.heldScale = 0.7f;
            EditorUtility.SetDirty(item);
            return item;
        }

        private static CraftingRecipe BuildMedkitRecipe(ItemData medkit)
        {
            string path = RecipeRoot + "/Recipe_Medkit.asset";
            CraftingRecipe recipe = AssetDatabase.LoadAssetAtPath<CraftingRecipe>(path);
            if (recipe == null)
            {
                recipe = ScriptableObject.CreateInstance<CraftingRecipe>();
                AssetDatabase.CreateAsset(recipe, path);
            }
            recipe.recipeId = "recipe_medkit";
            recipe.displayName = "Hộp Cứu Thương";
            recipe.description = "Bộ sơ cứu hoàn chỉnh, hồi phục tổn thương và xử lý chảy máu.";
            recipe.icon = medkit != null ? medkit.icon : null;
            recipe.stationType = CraftingStationType.Medical;
            recipe.ingredients = new[]
            {
                new CraftingIngredient { itemId = "resource_bandage", amount = 2 },
                new CraftingIngredient { itemId = "resource_antiseptic", amount = 1 },
                new CraftingIngredient { itemId = "resource_medical_case", amount = 1 }
            };
            recipe.craftDuration = 5f;
            recipe.skillPointCost = 0;
            recipe.outputItemId = "item_medkit";
            recipe.outputAmount = 1;
            EditorUtility.SetDirty(recipe);
            return recipe;
        }

        private static CraftingRecipeDatabase BuildRecipeDatabase(CraftingRecipe recipe)
        {
            string path = Root + "/CraftingRecipeDatabase.asset";
            CraftingRecipeDatabase database = AssetDatabase.LoadAssetAtPath<CraftingRecipeDatabase>(path);
            if (database == null)
            {
                database = ScriptableObject.CreateInstance<CraftingRecipeDatabase>();
                AssetDatabase.CreateAsset(database, path);
            }
            SerializedObject so = new SerializedObject(database);
            SerializedProperty recipes = so.FindProperty("recipes");
            recipes.arraySize = 1;
            recipes.GetArrayElementAtIndex(0).objectReferenceValue = recipe;
            so.ApplyModifiedPropertiesWithoutUndo();
            return database;
        }

        private static void BuildStationPrefab(
            CraftingRecipeDatabase recipes,
            Material steel,
            Material dark,
            Material white,
            Material red,
            Material teal)
        {
            GameObject root = new GameObject("MedicalCraftingStation");
            try
            {
                root.AddComponent<NetworkObject>();
                BoxCollider collider = root.AddComponent<BoxCollider>();
                collider.center = new Vector3(0f, 0.9f, 0f);
                collider.size = new Vector3(1.8f, 1.8f, 0.75f);
                CraftingStationInteractable station = root.AddComponent<CraftingStationInteractable>();
                SerializedObject so = new SerializedObject(station);
                so.FindProperty("recipeDatabase").objectReferenceValue = recipes;
                so.FindProperty("maxInteractionDistance").floatValue = 3f;
                so.ApplyModifiedPropertiesWithoutUndo();

                Primitive("Cabinet", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.55f, 0f),
                    new Vector3(1.7f, 1.05f, 0.68f), Quaternion.identity, steel);
                Primitive("Counter", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.16f, 0f),
                    new Vector3(1.9f, 0.16f, 0.9f), Quaternion.identity, white);
                Primitive("Backboard", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.72f, 0.28f),
                    new Vector3(1.7f, 1.0f, 0.14f), Quaternion.identity, dark);
                Primitive("Screen", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.78f, -0.31f),
                    new Vector3(0.82f, 0.46f, 0.04f), Quaternion.identity, teal);
                Primitive("CrossV", PrimitiveType.Cube, root.transform, new Vector3(-0.61f, 1.78f, -0.34f),
                    new Vector3(0.1f, 0.34f, 0.03f), Quaternion.identity, red);
                Primitive("CrossH", PrimitiveType.Cube, root.transform, new Vector3(-0.61f, 1.78f, -0.34f),
                    new Vector3(0.34f, 0.1f, 0.03f), Quaternion.identity, red);
                for (int i = 0; i < 3; i++)
                {
                    Primitive("Drawer" + i, PrimitiveType.Cube, root.transform,
                        new Vector3(0f, 0.83f - i * 0.3f, -0.355f),
                        new Vector3(1.42f, 0.23f, 0.04f), Quaternion.identity, dark);
                    Primitive("Handle" + i, PrimitiveType.Cube, root.transform,
                        new Vector3(0f, 0.83f - i * 0.3f, -0.39f),
                        new Vector3(0.34f, 0.04f, 0.035f), Quaternion.identity, white);
                }
                PrefabUtility.SaveAsPrefabAsset(root, Root + "/MedicalCraftingStation.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildCraftingUiPrefab()
        {
            GameObject root = new GameObject("CraftingUI", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup), typeof(CraftingUI));
            root.layer = 5;
            try
            {
                Canvas canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 95;
                CanvasScaler scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                CanvasGroup group = root.GetComponent<CanvasGroup>();

                Image dim = Image("Backdrop", root.transform, Color.black);
                Stretch(dim.rectTransform);
                dim.color = new Color(0f, 0f, 0f, 0.62f);

                RectTransform panel = Rect("MedicalWorkbench", root.transform, new Vector2(0f, 0f),
                    new Vector2(760f, 610f), new Vector2(0.5f, 0.5f));
                Image panelImage = panel.gameObject.AddComponent<Image>();
                panelImage.color = new Color(0.025f, 0.045f, 0.05f, 0.99f);
                Outline panelOutline = panel.gameObject.AddComponent<Outline>();
                panelOutline.effectColor = new Color(0.18f, 0.78f, 0.7f, 0.9f);
                panelOutline.effectDistance = new Vector2(2f, -2f);

                Label("Title", panel, "BÀN CHẾ TẠO Y TẾ", new Vector2(28f, -22f),
                    new Vector2(560f, 42f), 27, Color.white, TextAlignmentOptions.Left);
                Button close = Button("Close", panel, "×", new Vector2(-27f, -24f),
                    new Vector2(44f, 44f), new Vector2(1f, 1f), new Color(0.17f, 0.2f, 0.21f));

                Image icon = Image("RecipeIcon", panel, Color.white);
                RectTransform iconRect = icon.rectTransform;
                iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 1f);
                iconRect.pivot = new Vector2(0f, 1f);
                iconRect.anchoredPosition = new Vector2(34f, -93f);
                iconRect.sizeDelta = new Vector2(170f, 170f);
                icon.preserveAspect = true;
                icon.gameObject.AddComponent<Outline>().effectColor = new Color(0.25f, 0.32f, 0.33f);

                TMP_Text name = Label("RecipeName", panel, "HỘP CỨU THƯƠNG", new Vector2(230f, -96f),
                    new Vector2(490f, 40f), 25, new Color(0.35f, 1f, 0.83f), TextAlignmentOptions.Left);
                TMP_Text description = Label("Description", panel, string.Empty, new Vector2(230f, -143f),
                    new Vector2(480f, 100f), 18, new Color(0.8f, 0.84f, 0.84f), TextAlignmentOptions.TopLeft);
                description.textWrappingMode = TextWrappingModes.Normal;
                TMP_Text duration = Label("Duration", panel, "5 GIÂY", new Vector2(230f, -224f),
                    new Vector2(180f, 28f), 17, new Color(1f, 0.74f, 0.26f), TextAlignmentOptions.Left);
                TMP_Text points = Label("SkillPoints", panel, string.Empty, new Vector2(430f, -224f),
                    new Vector2(280f, 28f), 17, Color.white, TextAlignmentOptions.Right);

                Label("IngredientsTitle", panel, "NGUYÊN LIỆU", new Vector2(34f, -292f),
                    new Vector2(300f, 30f), 19, Color.white, TextAlignmentOptions.Left);
                TMP_Text ingredients = Label("Ingredients", panel, string.Empty, new Vector2(34f, -331f),
                    new Vector2(692f, 120f), 20, new Color(0.85f, 0.88f, 0.88f), TextAlignmentOptions.TopLeft);
                ingredients.richText = true;

                RectTransform track = Rect("ProgressTrack", panel, new Vector2(34f, 102f),
                    new Vector2(692f, 22f), new Vector2(0f, 0f));
                Image trackImage = track.gameObject.AddComponent<Image>();
                trackImage.color = new Color(0.1f, 0.14f, 0.15f);
                Image fill = Image("ProgressFill", track, new Color(0.16f, 0.9f, 0.72f));
                Stretch(fill.rectTransform);
                fill.type = UnityEngine.UI.Image.Type.Filled;
                fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                fill.fillAmount = 0f;
                fill.rectTransform.pivot = new Vector2(0f, 0.5f);
                fill.rectTransform.localScale = new Vector3(0f, 1f, 1f);
                TMP_Text progress = Label("ProgressText", panel, string.Empty, new Vector2(34f, -445f),
                    new Vector2(692f, 26f), 16, Color.white, TextAlignmentOptions.Center);
                TMP_Text status = Label("Status", panel, string.Empty, new Vector2(34f, -480f),
                    new Vector2(692f, 28f), 17, new Color(1f, 0.72f, 0.3f), TextAlignmentOptions.Center);
                Button craft = Button("Craft", panel, "CHẾ TẠO", new Vector2(0f, 34f),
                    new Vector2(300f, 56f), new Vector2(0.5f, 0f), new Color(0.08f, 0.58f, 0.49f));

                var previous = Button("PreviousRecipe", panel, "<", new Vector2(30f, -260f),
                    new Vector2(48f, 34f), new Vector2(0f, 1f), new Color(0.08f, 0.3f, 0.28f));
                var next = Button("NextRecipe", panel, ">", new Vector2(-30f, -260f),
                    new Vector2(48f, 34f), new Vector2(1f, 1f), new Color(0.08f, 0.3f, 0.28f));
                var page = Label("Page", panel, "1/3", new Vector2(280f, -263f),
                    new Vector2(200f, 28f), 18, Color.white, TextAlignmentOptions.Center);
                CraftingUI ui = root.GetComponent<CraftingUI>();
                SerializedObject so = new SerializedObject(ui);
                Ref(so, "previousButton", previous);
                Ref(so, "nextButton", next);
                Ref(so, "pageText", page);
                Ref(so, "canvasGroup", group);
                Ref(so, "recipeIcon", icon);
                Ref(so, "recipeNameText", name);
                Ref(so, "descriptionText", description);
                Ref(so, "ingredientsText", ingredients);
                Ref(so, "durationText", duration);
                Ref(so, "skillPointText", points);
                Ref(so, "statusText", status);
                Ref(so, "progressFill", fill);
                Ref(so, "progressText", progress);
                Ref(so, "craftButton", craft);
                Ref(so, "closeButton", close);
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, UiRoot + "/CraftingUI.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private enum IconKind { Bandage, Bottle, Case }

        private static Sprite BuildIcon(string name, Color accent, IconKind kind)
        {
            const int size = 256;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;
            DrawDisc(pixels, size, 128, 128, 108, new Color(0.025f, 0.04f, 0.045f, 0.95f));
            switch (kind)
            {
                case IconKind.Bandage:
                    DrawRect(pixels, size, 54, 92, 202, 164, accent);
                    DrawDisc(pixels, size, 65, 128, 36, accent);
                    DrawDisc(pixels, size, 191, 128, 36, accent);
                    DrawRect(pixels, size, 115, 92, 141, 164, new Color(0.86f, 0.13f, 0.1f));
                    break;
                case IconKind.Bottle:
                    DrawRect(pixels, size, 78, 70, 178, 194, accent);
                    DrawRect(pixels, size, 102, 45, 154, 78, Color.white);
                    DrawRect(pixels, size, 88, 110, 168, 157, new Color(0.85f, 0.95f, 0.93f));
                    DrawRect(pixels, size, 119, 116, 137, 151, accent);
                    DrawRect(pixels, size, 110, 125, 146, 143, accent);
                    break;
                case IconKind.Case:
                    DrawRect(pixels, size, 50, 82, 206, 187, accent);
                    DrawRect(pixels, size, 94, 59, 162, 88, accent);
                    DrawRect(pixels, size, 116, 103, 140, 166, Color.white);
                    DrawRect(pixels, size, 96, 123, 160, 147, Color.white);
                    break;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            string path = IconRoot + "/" + name + ".png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void DrawRect(Color[] pixels, int size, int x0, int y0, int x1, int y1, Color color)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(size, y1); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(size, x1); x++)
                    pixels[y * size + x] = color;
        }

        private static void DrawDisc(Color[] pixels, int size, int cx, int cy, int radius, Color color)
        {
            int radiusSquared = radius * radius;
            for (int y = Mathf.Max(0, cy - radius); y < Mathf.Min(size, cy + radius); y++)
                for (int x = Mathf.Max(0, cx - radius); x < Mathf.Min(size, cx + radius); x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= radiusSquared)
                        pixels[y * size + x] = color;
        }

        private static Material Material(string name, Color color, float smoothness, float metallic, bool transparent = false)
        {
            string folder = Root + "/Materials";
            Directory.CreateDirectory(folder);
            string path = folder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("HDRP/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            if (name == "MedicalTeal")
            {
                material.SetColor("_EmissiveColor", color * 4f);
                material.SetFloat("_EmissiveExposureWeight", 0f);
            }
            if (transparent)
            {
                material.SetFloat("_SurfaceType", 1f);
                material.SetFloat("_BlendMode", 0f);
                material.SetFloat("_TransparentZWrite", 0f);
            }
            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Primitive(
            string name,
            PrimitiveType type,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Quaternion localRotation,
            Material material)
        {
            GameObject child = GameObject.CreatePrimitive(type);
            child.name = name;
            child.transform.SetParent(parent, false);
            child.transform.localPosition = localPosition;
            child.transform.localScale = localScale;
            child.transform.localRotation = localRotation;
            Object.DestroyImmediate(child.GetComponent<Collider>());
            child.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void AddToItemDatabase(ItemDatabase database, ItemData item)
        {
            if (database == null || item == null) return;
            foreach (ItemData existing in database.AllItems)
                if (existing == item) return;
            database.AddItem(item);
            EditorUtility.SetDirty(database);
        }

        private static RectTransform Rect(
            string name,
            Transform parent,
            Vector2 position,
            Vector2 size,
            Vector2 anchor)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.layer = 5;
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static Image Image(string name, Transform parent, Color color)
        {
            Image image = Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text Label(
            string name,
            Transform parent,
            string value,
            Vector2 position,
            Vector2 size,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment)
        {
            TextMeshProUGUI text = Rect(name, parent, position, size, new Vector2(0f, 1f))
                .gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Bold;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private static Button Button(
            string name,
            Transform parent,
            string label,
            Vector2 position,
            Vector2 size,
            Vector2 anchor,
            Color color)
        {
            RectTransform rect = Rect(name, parent, position, size, anchor);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            Button button = rect.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.15f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.2f);
            colors.disabledColor = new Color(0.12f, 0.14f, 0.15f, 0.75f);
            button.colors = colors;
            TMP_Text text = Label("Label", rect, label, Vector2.zero, Vector2.zero, 21, Color.white,
                TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            return button;
        }

        private static void Ref(SerializedObject target, string property, Object value)
            => target.FindProperty(property).objectReferenceValue = value;
    }
}
