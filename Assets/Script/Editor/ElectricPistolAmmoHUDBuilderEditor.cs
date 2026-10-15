#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
using Outbreak.UI;

namespace Outbreak.EditorTools
{
    /// <summary>
    /// Editor Tool dựng sẵn Prefab và gắn HUD Pin Súng Điện (HUD_ElectricPistolAmmo)
    /// Đặt ở khoảng trống bên phải Card mô tả và bên trái ô túi đồ (Bottom-Right of Center Card).
    /// Thiết kế chuẩn Inspector-driven (100% Prefab UI, cấm sinh code runtime).
    /// Bạn có thể mở Prefab hoặc trên Scene Canvas để kéo thả, dời vị trí, đổi màu, font chữ tùy ý trong Inspector!
    /// </summary>
    public static class ElectricPistolAmmoHUDBuilderEditor
    {
        private const string FONT_PATH = "Assets/Fonts/SVN-Avo Bold SDF.asset";
        private const string SPR_PANEL_GLASS = "Assets/Resources/UI/spr_panel_glass_neon.png";
        private const string PREFAB_PATH = "Assets/Prefab/UI/HUD_ElectricPistolAmmo.prefab";
        private const string PLAYER_HUD_CANVAS_PATH = "Assets/UI/Player/Prefabs/PlayerHUDCanvas.prefab";

        private static readonly Color ColorDarkBg = new Color(10f / 255f, 15f / 255f, 24f / 255f, 0.90f);
        private static readonly Color ColorNeonCyan = new Color(0f / 255f, 245f / 255f, 255f / 255f, 0.95f);
        private static readonly Color ColorTextReserve = new Color(0.75f, 0.85f, 0.92f, 0.9f);
        private static readonly Color ColorTextHint = new Color(1f, 165f / 255f, 0f, 1f);

        [MenuItem("OUTBREAK/UI/Build & Attach Electric Pistol Ammo HUD")]
        public static void RunCompleteSetup()
        {
            GameObject prefab = BuildPrefab();
            AttachToPlayerHUD(prefab);
        }

        public static GameObject BuildPrefab()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);
            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_PANEL_GLASS);

            EnsureDirectory("Assets/Prefab/UI");

            // 1. Root GameObject
            GameObject rootGO = new GameObject("HUD_ElectricPistolAmmo", typeof(RectTransform), typeof(CanvasGroup), typeof(ElectricPistolAmmoHUD));
            RectTransform rootRt = rootGO.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0f);
            rootRt.anchorMax = new Vector2(0.5f, 0f);
            rootRt.pivot = new Vector2(0f, 0f);
            // Nằm giữa khoảng trống: bên phải Card giữa (bán kính 250px) -> đặt tại X: 265, Y: 40
            rootRt.anchoredPosition = new Vector2(265f, 40f);
            rootRt.sizeDelta = new Vector2(175f, 92f);

            CanvasGroup cg = rootGO.GetComponent<CanvasGroup>();
            cg.alpha = 1f; // Để 1 trên Prefab để dễ preview / chỉnh sửa trực quan
            cg.blocksRaycasts = false;
            cg.interactable = false;

            // 2. CardBackground
            GameObject bgGO = new GameObject("CardBackground", typeof(RectTransform), typeof(Image), typeof(Outline));
            bgGO.transform.SetParent(rootGO.transform, false);
            RectTransform bgRt = bgGO.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.sizeDelta = Vector2.zero;
            bgRt.anchoredPosition = Vector2.zero;

            Image bgImg = bgGO.GetComponent<Image>();
            if (bgSprite != null)
            {
                bgImg.sprite = bgSprite;
                bgImg.type = Image.Type.Sliced;
            }
            bgImg.color = ColorDarkBg;

            Outline outline = bgGO.GetComponent<Outline>();
            outline.effectColor = ColorNeonCyan;
            outline.effectDistance = new Vector2(1f, -1f);

            // 3. Txt_Title
            // 3. Txt_Title (Không dùng ký tự emoji để tránh lỗi thiếu glyph ô vuông)
            TextMeshProUGUI txtTitle = CreateTMP(rootGO.transform, "Txt_Title", font, 11f, ColorNeonCyan, FontStyles.Bold, TextAlignmentOptions.Left, false);
            RectTransform titleRt = txtTitle.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0f, 1f);
            titleRt.anchoredPosition = new Vector2(14f, -8f);
            titleRt.sizeDelta = new Vector2(-28f, 18f);
            txtTitle.text = "SÚNG ĐIỆN";

            // 4. ContentContainer (HorizontalLayoutGroup để 0 hoặc 1 và / X PIN luôn thẳng hàng và không bị che)
            GameObject contentContGO = new GameObject("ContentContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            contentContGO.transform.SetParent(rootGO.transform, false);
            RectTransform contentRt = contentContGO.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 0.5f);
            contentRt.anchorMax = new Vector2(1f, 0.5f);
            contentRt.pivot = new Vector2(0f, 0.5f);
            contentRt.anchoredPosition = new Vector2(14f, -2f);
            contentRt.sizeDelta = new Vector2(-28f, 38f);

            HorizontalLayoutGroup hlg = contentContGO.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Txt_Chamber (1 hoặc 0)
            TextMeshProUGUI txtChamber = CreateTMP(contentContGO.transform, "Txt_Chamber", font, 30f, ColorNeonCyan, FontStyles.Bold, TextAlignmentOptions.Left, false);
            RectTransform chamberRt = txtChamber.GetComponent<RectTransform>();
            chamberRt.sizeDelta = new Vector2(40f, 36f);
            txtChamber.text = "1";
            txtChamber.overflowMode = TextOverflowModes.Overflow;

            // Txt_Reserve (/ 0 PIN)
            TextMeshProUGUI txtReserve = CreateTMP(contentContGO.transform, "Txt_Reserve", font, 14f, ColorTextReserve, FontStyles.Bold, TextAlignmentOptions.Left, false);
            RectTransform reserveRt = txtReserve.GetComponent<RectTransform>();
            reserveRt.sizeDelta = new Vector2(100f, 36f);
            txtReserve.text = "/ 0 PIN";
            txtReserve.overflowMode = TextOverflowModes.Overflow;

            // 5. Txt_Hint
            TextMeshProUGUI txtHint = CreateTMP(rootGO.transform, "Txt_Hint", font, 9.5f, ColorTextHint, FontStyles.Bold, TextAlignmentOptions.Left, false);
            RectTransform hintRt = txtHint.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0f, 0f);
            hintRt.anchorMax = new Vector2(1f, 0f);
            hintRt.pivot = new Vector2(0f, 0f);
            hintRt.anchoredPosition = new Vector2(14f, 8f);
            hintRt.sizeDelta = new Vector2(-28f, 16f);
            txtHint.text = "[R] Nạp Pin";

            // 6. Bind References vào ElectricPistolAmmoHUD component
            ElectricPistolAmmoHUD hudScript = rootGO.GetComponent<ElectricPistolAmmoHUD>();
            SerializedObject so = new SerializedObject(hudScript);
            so.FindProperty("canvasGroup").objectReferenceValue = cg;
            so.FindProperty("containerRect").objectReferenceValue = rootRt;
            so.FindProperty("txtTitle").objectReferenceValue = txtTitle;
            so.FindProperty("txtChamber").objectReferenceValue = txtChamber;
            so.FindProperty("txtReserve").objectReferenceValue = txtReserve;
            so.FindProperty("txtHint").objectReferenceValue = txtHint;
            so.ApplyModifiedProperties();

            // 7. Lưu Prefab
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(rootGO, PREFAB_PATH);
            Object.DestroyImmediate(rootGO);

            Debug.Log($"<color=#00FFA3>[ElectricPistolAmmoHUDBuilder] Đã tạo thành công Prefab tại {PREFAB_PATH}!</color>");
            return savedPrefab;
        }

        public static void AttachToPlayerHUD(GameObject ammoPrefab)
        {
            if (ammoPrefab == null)
            {
                ammoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
                if (ammoPrefab == null) ammoPrefab = BuildPrefab();
            }

            if (!File.Exists(PLAYER_HUD_CANVAS_PATH)) return;

            GameObject hudRoot = PrefabUtility.LoadPrefabContents(PLAYER_HUD_CANVAS_PATH);
            if (hudRoot != null)
            {
                Transform targetParent = hudRoot.transform.Find("UI_Player");
                if (targetParent == null) targetParent = hudRoot.transform;

                Transform existing = targetParent.Find("HUD_ElectricPistolAmmo");
                if (existing != null)
                {
                    Object.DestroyImmediate(existing.gameObject);
                }

                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(ammoPrefab, targetParent);
                instance.name = "HUD_ElectricPistolAmmo";

                RectTransform rt = instance.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.5f, 0f);
                    rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.pivot = new Vector2(0f, 0f);
                    rt.anchoredPosition = new Vector2(265f, 40f);
                    rt.sizeDelta = new Vector2(175f, 92f);
                }

                PrefabUtility.SaveAsPrefabAsset(hudRoot, PLAYER_HUD_CANVAS_PATH);
                PrefabUtility.UnloadPrefabContents(hudRoot);
                Debug.Log("<color=#00FFA3>[ElectricPistolAmmoHUDBuilder] Đã gắn HUD_ElectricPistolAmmo vào PlayerHUDCanvas.prefab!</color>");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [InitializeOnLoadMethod]
        private static void AutoInit()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(PREFAB_PATH))
                {
                    RunCompleteSetup();
                }
            };
        }

        private static TextMeshProUGUI CreateTMP(Transform parent, string name, TMP_FontAsset font, float size, Color color, FontStyles style, TextAlignmentOptions align, bool wrap)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;

            return tmp;
        }

        private static void EnsureDirectory(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
        }
    }
}
#endif
