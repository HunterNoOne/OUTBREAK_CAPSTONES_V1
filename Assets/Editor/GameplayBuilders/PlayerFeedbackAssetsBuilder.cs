using System.IO;
using OUTBREAK.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UI;

namespace OUTBREAK.Editor
{
    public static class PlayerFeedbackAssetsBuilder
    {
        public const string Root = "Assets/Resources/UI/";
        [MenuItem("Outbreak/Items & Crafting/Rebuild Player Feedback Assets")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Root + "InfectedIcons");
            foreach (string name in new[] { "Skill1", "Skill2", "Skill3", "UltimateSkill" }) PrepareIcon(name);
            BuildFootprint();
            BuildVignette();
            BuildCatalog();
            BuildStamina();
            BuildConditionHUD();
            InfectedHudPrefabBuilder.Build();
            AssetDatabase.SaveAssets();
            Debug.Log("[Feedback QA] Player feedback prefabs, icons and footprint material generated.");
        }

        public static void BuildAndPreview() { BuildAll(); PlayerFeedbackPreview.Render(); }

        private static void PrepareIcon(string name)
        {
            Texture2D source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            source.LoadImage(File.ReadAllBytes("Assets/Prefab/InfectedSkills/" + name + ".png"));
            Color[] pixels = source.GetPixels();
            int xMin = source.width, yMin = source.height, xMax = 0, yMax = 0;
            for (int y = 0; y < source.height; y++) for (int x = 0; x < source.width; x++)
            {
                Color c = pixels[y * source.width + x];
                if (Mathf.Max(c.r, c.g, c.b) < 0.22f) continue;
                xMin = Mathf.Min(xMin, x); xMax = Mathf.Max(xMax, x);
                yMin = Mathf.Min(yMin, y); yMax = Mathf.Max(yMax, y);
            }
            if (xMax <= xMin || yMax <= yMin) { xMin = yMin = 0; xMax = source.width - 1; yMax = source.height - 1; }
            if (name == "Skill2") { xMin = 160; xMax = 850; yMin = 220; yMax = 900; }
            float size = Mathf.Max(xMax - xMin + 1, yMax - yMin + 1) * 1.1f;
            Vector2 center = new Vector2((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f);
            Texture2D result = new Texture2D(256, 256, TextureFormat.RGBA32, false);
            Color[] output = new Color[256 * 256];
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
            {
                float sx = center.x + ((x + 0.5f) / 256f - 0.5f) * size;
                float sy = center.y + ((y + 0.5f) / 256f - 0.5f) * size;
                Color c = sx < 0 || sy < 0 || sx >= source.width || sy >= source.height ? Color.clear
                    : source.GetPixelBilinear(sx / source.width, sy / source.height);
                float energy = Mathf.Max(c.r, c.g, c.b);
                c.a *= Mathf.SmoothStep(0f, 1f, name == "Skill2" ? Mathf.InverseLerp(0.035f, 0.11f, energy) : Mathf.InverseLerp(0.08f, 0.23f, energy));
                float gamma = name == "Skill2" ? 0.45f : 0.75f;
                c.r = Mathf.Pow(c.r, gamma); c.g = Mathf.Pow(c.g, gamma); c.b = Mathf.Pow(c.b, gamma);
                output[y * 256 + x] = c;
            }
            result.SetPixels(output); result.Apply();
            SaveTexture(result, Root + "InfectedIcons/" + name + ".png", true);
            Object.DestroyImmediate(source); Object.DestroyImmediate(result);
        }

        private static void BuildFootprint()
        {
            Texture2D texture = new Texture2D(128, 256, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[128 * 256];
            for (int y = 0; y < 256; y++) for (int x = 0; x < 128; x++)
            {
                float u = (x + 0.5f) / 128f, v = (y + 0.5f) / 256f;
                float toe = Ellipse(u, v, 0.51f, 0.73f, 0.34f, 0.23f);
                float middle = Ellipse(u, v, 0.45f, 0.47f, 0.24f, 0.25f);
                float heel = Ellipse(u, v, 0.48f, 0.2f, 0.25f, 0.16f);
                float d = Mathf.Min(toe, middle, heel);
                float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.92f, 1f, d));
                if (v > 0.36f && v < 0.6f && u > 0.6f) alpha = 0f;
                if (d < 0.8f && y % 24 < 4) alpha *= 0.15f;
                pixels[y * 128 + x] = new Color(1f, 1f, 1f, alpha);
            }
            texture.SetPixels(pixels); texture.Apply();
            string path = Root + "ScentFootprint.png";
            SaveTexture(texture, path, false);
            Object.DestroyImmediate(texture);
            string materialPath = Root + "ScentFootprint.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null) { material = new Material(Shader.Find("HDRP/Unlit")); AssetDatabase.CreateAsset(material, materialPath); }
            material.SetColor("_UnlitColor", new Color(0.3f, 0.95f, 0.64f, 0.8f));
            material.SetTexture("_UnlitColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            material.SetFloat("_SurfaceType", 1f); material.SetFloat("_BlendMode", 0f);
            material.SetFloat("_DoubleSidedEnable", 1f); material.SetFloat("_TransparentCullMode", 0f);
            material.SetFloat("_TransparentZWrite", 0f);
            material.SetFloat("_EmissiveExposureWeight", 0f);
            material.SetColor("_EmissiveColor", new Color(0.1f, 0.35f, 0.2f));
            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
        }
        private static float Ellipse(float x, float y, float cx, float cy, float rx, float ry)
            => Mathf.Pow((x - cx) / rx, 2f) + Mathf.Pow((y - cy) / ry, 2f);

        private static void BuildVignette()
        {
            Texture2D texture = new Texture2D(256, 256, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[256 * 256];
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / 128f - 1f, (y + 0.5f) / 128f - 1f);
                float edge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1.35f, p.magnitude));
                pixels[y * 256 + x] = new Color(1f, 1f, 1f, edge);
            }
            texture.SetPixels(pixels); texture.Apply();
            SaveTexture(texture, Root + "ConditionVignette.png", true);
            Object.DestroyImmediate(texture);
        }

        private static void BuildCatalog()
        {
            string path = Root + "StatusEffectCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<StatusEffectCatalog>(path);
            if (catalog == null) { catalog = ScriptableObject.CreateInstance<StatusEffectCatalog>(); AssetDatabase.CreateAsset(catalog, path); }
            var disease = AssetDatabase.LoadAssetAtPath<DiseaseTierProfile>("Assets/Prefab/CombatProfile/DefaultDiseaseTierProfile.asset");
            var effects = new[] { TemporaryStatusEffect.Fever, TemporaryStatusEffect.Incubation, TemporaryStatusEffect.Exhaustion, TemporaryStatusEffect.Paralysis };
            string[] labels = { "CƠN SỐT", "Ủ BỆNH", "KIỆT SỨC", "TÊ LIỆT" };
            catalog.entries = new StatusEffectCatalog.Entry[4];
            for (int i = 0; i < 4; i++)
            {
                var entry = new StatusEffectCatalog.Entry { effect = effects[i], label = labels[i], color = StatusEffectCatalog.Accent(effects[i]), levels = new Sprite[4] };
                for (int level = 1; level <= 4; level++)
                {
                    if (i >= 2) entry.levels[level - 1] = disease.GetTierForLevel(i == 2 ? DiseaseType.Weakness : DiseaseType.Paralysis, level, out _).icon;
                    else entry.levels[level - 1] = BuildTierIcon("Skill" + (i + 1), level, entry.color);
                }
                catalog.entries[i] = entry;
            }
            EditorUtility.SetDirty(catalog);
        }

        private static Sprite BuildTierIcon(string sourceName, int level, Color accent)
        {
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(Root + "InfectedIcons/" + sourceName + ".png"));
            Color[] pixels = texture.GetPixels();
            for (int y = 0; y < texture.height; y++) for (int x = 0; x < texture.width; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / texture.width - 0.5f, (y + 0.5f) / texture.height - 0.5f);
                float radius = p.magnitude;
                float angle = Mathf.Repeat(Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg, 360f);
                if (radius > 0.445f && radius < 0.463f && angle < level * 90f - 6f)
                {
                    Color ring = accent; ring.a = 0.65f + level * 0.08f;
                    pixels[y * texture.width + x] = ring;
                }
            }
            texture.SetPixels(pixels); texture.Apply();
            string path = Root + "InfectedIcons/" + sourceName + "_Tier" + level + ".png";
            SaveTexture(texture, path, true); Object.DestroyImmediate(texture);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        private static void BuildStamina()
        {
            RectTransform root = Node("InfectedStaminaSkin", null, Vector2.zero, new Vector2(420f, 110f));
            try
            {
                Graphic accent = Panel("JaggedRim", root, new Vector2(-5f, -3f), new Vector2(430f, 116f), new Color(0.48f, 0.2f, 0.12f), true);
                Panel("CharcoalBody", root, Vector2.zero, new Vector2(420f, 110f), new Color(0.035f, 0.032f, 0.04f, 0.98f), true);
                Label("Role", root, "INFECTED", new Vector2(24f, 78f), new Vector2(150f, 23f), 16, new Color(1f, 0.52f, 0.32f));
                Text value = Label("Value", root, "100 / 100", new Vector2(245f, 76f), new Vector2(150f, 26f), 22, Color.white, TextAnchor.MiddleRight);
                Panel("Track", root, new Vector2(24f, 45f), new Vector2(372f, 22f), new Color(0.19f, 0.12f, 0.12f), true);
                Graphic fill = Panel("Fill", root, new Vector2(26f, 47f), new Vector2(368f, 18f), new Color(0.92f, 0.24f, 0.08f), true);
                Text state = Label("State", root, "ĐỨNG YÊN", new Vector2(24f, 12f), new Vector2(320f, 25f), 17, new Color(0.87f, 0.82f, 0.77f));
                var view = root.gameObject.AddComponent<InfectedStaminaSkin>();
                SerializedObject so = new SerializedObject(view);
                Ref(so, "fill", fill.rectTransform); Ref(so, "fillGraphic", fill); Ref(so, "accent", accent);
                Ref(so, "valueText", value); Ref(so, "stateText", state); so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, Root + "InfectedStaminaSkin.prefab");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        private static void BuildConditionHUD()
        {
            RectTransform root = Node("PlayerConditionHUD", null, Vector2.zero, new Vector2(1920f, 1080f));
            try
            {
                Canvas canvas = root.gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 75;
                CanvasScaler scaler = root.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
                CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false;
                RectTransform downed = Node("Downed", root, Vector2.zero, Vector2.zero); Stretch(downed);
                CanvasGroup downedGroup = downed.gameObject.AddComponent<CanvasGroup>(); downedGroup.alpha = 0f; downedGroup.blocksRaycasts = false;
                Image edge = (Image)Panel("RedEdges", downed, Vector2.zero, Vector2.zero, new Color(0.65f, 0.012f, 0.02f, 0.55f));
                Canvas edgeCanvas = edge.gameObject.AddComponent<Canvas>(); edgeCanvas.overrideSorting = true; edgeCanvas.sortingOrder = 10;
                Stretch(edge.rectTransform); edge.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "ConditionVignette.png");
                RectTransform banner = Node("DownedBanner", downed, new Vector2(0f, -70f), new Vector2(480f, 88f));
                Canvas bannerCanvas = banner.gameObject.AddComponent<Canvas>(); bannerCanvas.overrideSorting = true; bannerCanvas.sortingOrder = 90;
                banner.anchorMin = banner.anchorMax = new Vector2(0.5f, 1f); banner.pivot = new Vector2(0.5f, 1f);
                Panel("Background", banner, Vector2.zero, new Vector2(480f, 88f), new Color(0.09f, 0.008f, 0.015f, 0.94f), true);
                Text timer = Label("Timer", banner, "GỤC NGÃ", new Vector2(15f, 45f), new Vector2(450f, 32f), 26, new Color(1f, 0.5f, 0.45f), TextAnchor.MiddleCenter);
                Label("Help", banner, "Chờ đồng đội cứu", new Vector2(15f, 15f), new Vector2(450f, 24f), 18, Color.white, TextAnchor.MiddleCenter);
                Image hit = (Image)Panel("HitFeedback", root, Vector2.zero, Vector2.zero, Color.clear); Stretch(hit.rectTransform); hit.sprite = edge.sprite;
                Canvas hitCanvas = hit.gameObject.AddComponent<Canvas>(); hitCanvas.overrideSorting = true; hitCanvas.sortingOrder = 10;
                RectTransform tray = Node("StatusTray", root, new Vector2(24f, 80f), new Vector2(450f, 116f));
                var view = root.gameObject.AddComponent<PlayerConditionHUD>(); var so = new SerializedObject(view);
                Ref(so, "downedGroup", downedGroup); Ref(so, "downedTimer", timer); Ref(so, "hitFlash", hit);
                Ref(so, "catalog", AssetDatabase.LoadAssetAtPath<StatusEffectCatalog>(Root + "StatusEffectCatalog.asset"));
                var slots = so.FindProperty("slots"); slots.arraySize = 5;
                for (int i = 0; i < 5; i++)
                {
                    RectTransform card = Node("Condition" + i, tray, new Vector2(i * 88f, 0f), new Vector2(80f, 112f));
                    Image bg = (Image)Panel("Frame", card, new Vector2(0f, 32f), new Vector2(80f, 80f), new Color(0.04f, 0.06f, 0.075f, 0.92f));
                    Outline border = bg.gameObject.AddComponent<Outline>(); border.effectColor = Color.gray; border.effectDistance = Vector2.one * 1.5f;
                    Image icon = (Image)Panel("Icon", card, new Vector2(8f, 40f), new Vector2(64f, 64f), Color.white); icon.preserveAspect = true;
                    Text level = Label("Level", card, "I", new Vector2(51f, 84f), new Vector2(24f, 24f), 20, Color.white, TextAnchor.MiddleRight);
                    Text title = Label("Name", card, "", new Vector2(-2f, 13f), new Vector2(84f, 20f), 13, Color.white, TextAnchor.MiddleCenter);
                    Text time = Label("Time", card, "", new Vector2(0f, 45f), new Vector2(80f, 24f), 15, Color.white, TextAnchor.MiddleCenter);
                    time.gameObject.AddComponent<Outline>().effectColor = Color.black;
                    Graphic fill = Panel("TimeFill", card, new Vector2(0f, 32f), new Vector2(0f, 3f), new Color(0.9f, 0.7f, 0.4f));
                    var slot = card.gameObject.AddComponent<ConditionIconView>(); var ss = new SerializedObject(slot);
                    Ref(ss, "icon", icon); Ref(ss, "border", border); Ref(ss, "title", title); Ref(ss, "levelText", level); Ref(ss, "timeText", time); Ref(ss, "timeFill", fill.rectTransform);
                    ss.ApplyModifiedPropertiesWithoutUndo(); slots.GetArrayElementAtIndex(i).objectReferenceValue = slot;
                    card.gameObject.SetActive(false);
                }
                so.ApplyModifiedPropertiesWithoutUndo(); PrefabUtility.SaveAsPrefabAsset(root.gameObject, Root + "PlayerConditionHUD.prefab");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        private static void SaveTexture(Texture2D texture, string path, bool sprite)
        {
            File.WriteAllBytes(path, texture.EncodeToPNG()); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport();
        }
        public static RectTransform Node(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.layer = 5;
            var rect = (RectTransform)go.transform; if (parent != null) rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero; rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
        public static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        public static Graphic Panel(string name, Transform parent, Vector2 pos, Vector2 size, Color color, bool jagged = false)
        {
            RectTransform rect = Node(name, parent, pos, size);
            Graphic graphic = jagged ? rect.gameObject.AddComponent<JaggedHudPanel>() : rect.gameObject.AddComponent<Image>();
            graphic.color = color; graphic.raycastTarget = false; return graphic;
        }
        public static Text Label(string name, Transform parent, string value, Vector2 pos, Vector2 size, int fontSize, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var text = Node(name, parent, pos, size).gameObject.AddComponent<Text>(); text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold; text.color = color; text.alignment = align; text.raycastTarget = false; return text;
        }
        public static void Ref(SerializedObject target, string field, Object value) => target.FindProperty(field).objectReferenceValue = value;
    }
}
