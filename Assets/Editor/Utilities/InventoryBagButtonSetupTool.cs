using System.Collections.Generic;
using System.IO;
using Outbreak.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Outbreak.Editor.Utilities
{
    public static class InventoryBagButtonSetupTool
    {
        private const string IconDirectory = "Assets/Sprites/UI";
        private const string IconAssetPath = "Assets/Sprites/UI/Icon_Backpack.png";
        private const string CyanBorderSpritePath = "Assets/Resources/UI/spr_panel_slot_cyan.png";
        private const string PreferredFontPath = "Assets/Fonts/SVN-Avo_Bold_SDF.asset";
        private const string FallbackFontPath = "Assets/Fonts/Nunito-VariableFont_wght SDF.asset";
        private const string BagButtonName = "BagButton";

        private static readonly string[] PrefabSearchFolders =
        {
            "Assets/Prefab",
            "Assets/Prefabs",
            "Assets/Resources"
        };

        private static readonly Color BackgroundColor = new Color(7f / 255f, 21f / 255f, 34f / 255f, 0.9f);
        private static readonly Color BorderColor = new Color(0.22f, 0.74f, 0.97f, 0.45f);
        private static readonly Color IconColor = new Color(0.86f, 0.96f, 1f, 0.95f);
        private static readonly Color KeybindColor = new Color(0.55f, 0.88f, 1f, 0.95f);
        private static readonly Color CountColor = new Color(0.92f, 0.97f, 1f, 0.95f);

        [MenuItem("Tools/Outbreak/Setup Inventory Bag Button")]
        public static void SetupInventoryBagButton()
        {
            Sprite backpackSprite = EnsureBackpackIconSprite();
            Sprite borderSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CyanBorderSpritePath);
            TMP_FontAsset font = ResolveFont();

            int sceneUpdated = ProcessOpenScenes(backpackSprite, borderSprite, font);
            int prefabUpdated = ProcessPrefabs(backpackSprite, borderSprite, font);

            AssetDatabase.SaveAssets();
            Debug.Log($"[InventoryBagButtonSetupTool] Configured {sceneUpdated + prefabUpdated} InventoryUIManager(s) ({sceneUpdated} in open scenes, {prefabUpdated} in prefabs).");
        }

        private static Sprite EnsureBackpackIconSprite()
        {
            if (!File.Exists(IconAssetPath))
            {
                if (!Directory.Exists(IconDirectory))
                {
                    Directory.CreateDirectory(IconDirectory);
                }

                Texture2D tex = GenerateBackpackTexture(128);
                byte[] pngBytes = tex.EncodeToPNG();
                Object.DestroyImmediate(tex);

                File.WriteAllBytes(IconAssetPath, pngBytes);
                AssetDatabase.ImportAsset(IconAssetPath, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter importer = AssetImporter.GetAtPath(IconAssetPath) as TextureImporter;
            if (importer != null &&
                (importer.textureType != TextureImporterType.Sprite ||
                 importer.spriteImportMode != SpriteImportMode.Single ||
                 !importer.alphaIsTransparency))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(IconAssetPath);
        }

        private static Texture2D GenerateBackpackTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size;
                    float ny = (y + 0.5f) / size;
                    float alpha = EvaluateBackpackAlpha(nx, ny);
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static float EvaluateBackpackAlpha(float x, float y)
        {
            float body = RoundedBoxMask(x, y, 0.5f, 0.45f, 0.28f, 0.33f, 0.08f);

            float handleOuter = RoundedBoxMask(x, y, 0.5f, 0.81f, 0.13f, 0.08f, 0.05f);
            float handleInner = RoundedBoxMask(x, y, 0.5f, 0.79f, 0.075f, 0.045f, 0.025f);
            float handle = Mathf.Clamp01(handleOuter - handleInner);

            float leftPod = RoundedBoxMask(x, y, 0.175f, 0.36f, 0.035f, 0.14f, 0.02f);
            float rightPod = RoundedBoxMask(x, y, 0.825f, 0.36f, 0.035f, 0.14f, 0.02f);

            float silhouette = Mathf.Max(Mathf.Max(body, handle), Mathf.Max(leftPod, rightPod));

            float flapSeam = RoundedBoxMask(x, y, 0.5f, 0.56f, 0.24f, 0.015f, 0.008f);
            float latchCut = RoundedBoxMask(x, y, 0.5f, 0.54f, 0.055f, 0.035f, 0.01f);
            float pocketSeam = RoundedBoxMask(x, y, 0.5f, 0.34f, 0.18f, 0.014f, 0.007f);
            float ventLeft = RoundedBoxMask(x, y, 0.42f, 0.24f, 0.045f, 0.012f, 0.006f);
            float ventRight = RoundedBoxMask(x, y, 0.58f, 0.24f, 0.045f, 0.012f, 0.006f);

            float cutouts = Mathf.Max(
                Mathf.Max(flapSeam, latchCut),
                Mathf.Max(pocketSeam, Mathf.Max(ventLeft, ventRight)));

            return Mathf.Clamp01(silhouette - cutouts);
        }

        private static float RoundedBoxMask(float x, float y, float cx, float cy, float hx, float hy, float radius)
        {
            float dx = Mathf.Abs(x - cx) - (hx - radius);
            float dy = Mathf.Abs(y - cy) - (hy - radius);
            float outside = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
            float inside = Mathf.Min(Mathf.Max(dx, dy), 0f);
            float signedDistance = outside + inside - radius;
            return Mathf.Clamp01(0.5f - signedDistance * 128f);
        }

        private static int ProcessOpenScenes(Sprite backpackSprite, Sprite borderSprite, TMP_FontAsset font)
        {
            int updatedCount = 0;

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                {
                    continue;
                }

                bool sceneModified = false;
                GameObject[] roots = scene.GetRootGameObjects();

                foreach (GameObject root in roots)
                {
                    InventoryUIManager[] managers = root.GetComponentsInChildren<InventoryUIManager>(true);
                    foreach (InventoryUIManager manager in managers)
                    {
                        if (ConfigureBagButton(manager, backpackSprite, borderSprite, font))
                        {
                            sceneModified = true;
                            updatedCount++;
                        }
                    }
                }

                if (sceneModified)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                }
            }

            return updatedCount;
        }

        private static int ProcessPrefabs(Sprite backpackSprite, Sprite borderSprite, TMP_FontAsset font)
        {
            List<string> validFolders = new List<string>();
            foreach (string folder in PrefabSearchFolders)
            {
                if (AssetDatabase.IsValidFolder(folder))
                {
                    validFolders.Add(folder);
                }
            }

            if (validFolders.Count == 0)
            {
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets("t:Prefab", validFolders.ToArray());
            int updatedCount = 0;

            foreach (string guid in guids)
            {
                string prefabPath = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefabAsset == null || prefabAsset.GetComponentInChildren<InventoryUIManager>(true) == null)
                {
                    continue;
                }

                GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
                if (root == null)
                {
                    continue;
                }

                try
                {
                    bool prefabModified = false;
                    InventoryUIManager[] managers = root.GetComponentsInChildren<InventoryUIManager>(true);
                    foreach (InventoryUIManager manager in managers)
                    {
                        if (ConfigureBagButton(manager, backpackSprite, borderSprite, font))
                        {
                            prefabModified = true;
                            updatedCount++;
                        }
                    }

                    if (prefabModified)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return updatedCount;
        }

        private static bool ConfigureBagButton(
            InventoryUIManager manager,
            Sprite backpackSprite,
            Sprite borderSprite,
            TMP_FontAsset font)
        {
            if (manager == null || manager.toolbarPanel == null)
            {
                return false;
            }

            Transform toolbarTransform = manager.toolbarPanel.transform;
            Vector2 slotSize = ResolveHotbarSlotSize(manager, toolbarTransform);

            Transform existing = toolbarTransform.Find(BagButtonName);
            GameObject bagButtonGo = existing != null
                ? existing.gameObject
                : new GameObject(BagButtonName, typeof(RectTransform));
            bagButtonGo.transform.SetParent(toolbarTransform, false);
            bagButtonGo.transform.SetAsLastSibling();

            RectTransform bagRt = bagButtonGo.GetComponent<RectTransform>();
            bagRt.anchorMin = new Vector2(0.5f, 0.5f);
            bagRt.anchorMax = new Vector2(0.5f, 0.5f);
            bagRt.pivot = new Vector2(0.5f, 0.5f);
            bagRt.sizeDelta = slotSize;

            LayoutElement layoutElement = GetOrAddComponent<LayoutElement>(bagButtonGo);
            layoutElement.minWidth = slotSize.x;
            layoutElement.minHeight = slotSize.y;
            layoutElement.preferredWidth = slotSize.x;
            layoutElement.preferredHeight = slotSize.y;

            Image backgroundImage = GetOrAddComponent<Image>(bagButtonGo);
            backgroundImage.color = BackgroundColor;
            backgroundImage.raycastTarget = true;

            Button button = GetOrAddComponent<Button>(bagButtonGo);
            button.targetGraphic = backgroundImage;
            button.transition = Selectable.Transition.ColorTint;

            Image borderImage = EnsureBorderImage(bagButtonGo.transform, borderSprite);
            Image iconImage = EnsureIconImage(bagButtonGo.transform, backpackSprite, slotSize);
            TextMeshProUGUI keybindText = EnsureBadgeText(
                bagButtonGo.transform,
                "KeybindText",
                "[B]",
                new Vector2(0f, 1f),
                new Vector2(5f, -3f),
                new Vector2(36f, 18f),
                TextAlignmentOptions.TopLeft,
                KeybindColor,
                font);

            TextMeshProUGUI countText = EnsureBadgeText(
                bagButtonGo.transform,
                "CountText",
                $"0/{InventoryUIManager.BAG_SLOT_COUNT}",
                new Vector2(1f, 0f),
                new Vector2(-5f, 3f),
                new Vector2(48f, 18f),
                TextAlignmentOptions.BottomRight,
                CountColor,
                font);

            InventoryBagButtonUI bagButtonUI = GetOrAddComponent<InventoryBagButtonUI>(bagButtonGo);

            SerializedObject buttonSo = new SerializedObject(bagButtonUI);
            SetObjectProperty(buttonSo, "inventoryUI", manager);
            SetObjectProperty(buttonSo, "button", button);
            SetObjectProperty(buttonSo, "iconImage", iconImage);
            SetObjectProperty(buttonSo, "borderImage", borderImage);
            SetObjectProperty(buttonSo, "keybindText", keybindText);
            SetObjectProperty(buttonSo, "countText", countText);
            buttonSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject managerSo = new SerializedObject(manager);
            SetObjectProperty(managerSo, "bagButtonUI", bagButtonUI);
            managerSo.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(bagButtonUI);
            EditorUtility.SetDirty(manager);
            return true;
        }

        private static Vector2 ResolveHotbarSlotSize(InventoryUIManager manager, Transform toolbarTransform)
        {
            if (manager.slots != null)
            {
                for (int i = 0; i < manager.slots.Length && i < InventoryUIManager.TOOLBAR_SLOT_COUNT; i++)
                {
                    if (manager.slots[i] == null)
                    {
                        continue;
                    }

                    RectTransform slotRt = manager.slots[i].GetComponent<RectTransform>();
                    if (slotRt != null && slotRt.sizeDelta.x > 0f && slotRt.sizeDelta.y > 0f)
                    {
                        return slotRt.sizeDelta;
                    }
                }
            }

            for (int i = 0; i < toolbarTransform.childCount; i++)
            {
                Transform child = toolbarTransform.GetChild(i);
                if (child.name == BagButtonName)
                {
                    continue;
                }

                RectTransform childRt = child as RectTransform;
                if (childRt != null && childRt.sizeDelta.x > 0f && childRt.sizeDelta.y > 0f)
                {
                    return childRt.sizeDelta;
                }
            }

            return new Vector2(82f, 82f);
        }

        private static Image EnsureBorderImage(Transform parent, Sprite borderSprite)
        {
            Transform existing = parent.Find("Border");
            GameObject go = existing != null
                ? existing.gameObject
                : new GameObject("Border", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image image = GetOrAddComponent<Image>(go);
            image.sprite = borderSprite;
            image.type = borderSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = BorderColor;
            image.raycastTarget = false;
            return image;
        }

        private static Image EnsureIconImage(Transform parent, Sprite backpackSprite, Vector2 slotSize)
        {
            Transform existing = parent.Find("Icon");
            GameObject go = existing != null
                ? existing.gameObject
                : new GameObject("Icon", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = slotSize * 0.56f;

            Image image = GetOrAddComponent<Image>(go);
            image.sprite = backpackSprite;
            image.preserveAspect = true;
            image.color = IconColor;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI EnsureBadgeText(
            Transform parent,
            string name,
            string text,
            Vector2 anchorAndPivot,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            TextAlignmentOptions alignment,
            Color color,
            TMP_FontAsset font)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null
                ? existing.gameObject
                : new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorAndPivot;
            rt.anchorMax = anchorAndPivot;
            rt.pivot = anchorAndPivot;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;

            TextMeshProUGUI tmp = GetOrAddComponent<TextMeshProUGUI>(go);
            tmp.text = text;
            tmp.fontSize = 12f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.raycastTarget = false;
            if (font != null)
            {
                tmp.font = font;
            }

            return tmp;
        }

        private static TMP_FontAsset ResolveFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PreferredFontPath);
            if (font == null)
            {
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontPath);
            }

            return font != null ? font : TMP_Settings.defaultFontAsset;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        private static void SetObjectProperty(SerializedObject serializedObject, string propertyName, Object value)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property != null)
            {
                property.objectReferenceValue = value;
            }
        }
    }
}
