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
    /// Editor Tool dựng sẵn Prefab và gắn HUD Card thông tin item (BottomCenter_HeldItemCard)
    /// Đặt ở góc dưới - giữa màn hình (Bottom-Center) cho Survivor và DCA.
    /// Thiết kế chuẩn Dark Glassmorphism Sci-Fi (#0A0F18 85% alpha, Viền Cyan #00F5FF, TMP SVN-Avo).
    /// Hoàn toàn có thể mở ra kéo chỉnh thủ công trong Unity Inspector mà không sợ bị code runtime gen đè.
    /// </summary>
    public static class HeldItemCardBuilderEditor
    {
        private const string FONT_PATH = "Assets/Fonts/SVN-Avo Bold SDF.asset";
        private const string SPR_PANEL_GLASS = "Assets/Resources/UI/spr_panel_glass_neon.png";

        private const string PREFAB_PATH_1 = "Assets/Resources/UI/BottomCenter_HeldItemCard.prefab";
        private const string PREFAB_PATH_2 = "Assets/Prefab/UI/BottomCenter_HeldItemCard.prefab";

        private static readonly Color ColorDarkBg = new Color(10f / 255f, 15f / 255f, 24f / 255f, 0.88f); // #0A0F18
        private static readonly Color ColorNeonCyan = new Color(0f / 255f, 245f / 255f, 255f / 255f, 0.9f); // #00F5FF
        private static readonly Color ColorTextWhite = Color.white;
        private static readonly Color ColorTextHint = new Color(1f, 165f / 255f, 0f, 1f); // #FFA500
        private static readonly Color ColorTextFunction = new Color(203f / 255f, 213f / 255f, 225f / 255f, 1f); // #CBD5E1

        [MenuItem("Outbreak/UI/Build Held Item Card Prefab")]
        public static GameObject BuildPrefab()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);
            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_PANEL_GLASS);

            // 1. Root GameObject
            GameObject rootGO = new GameObject("BottomCenter_HeldItemCard", typeof(RectTransform), typeof(CanvasGroup), typeof(HeldItemCardUI));
            RectTransform rootRt = rootGO.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0f);
            rootRt.anchorMax = new Vector2(0.5f, 0f);
            rootRt.pivot = new Vector2(0.5f, 0f);
            rootRt.anchoredPosition = new Vector2(0f, 40f);
            rootRt.sizeDelta = new Vector2(500f, 100f);

            CanvasGroup cg = rootGO.GetComponent<CanvasGroup>();
            cg.alpha = 1f; // Để 1 trên Prefab để dễ preview trong Inspector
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

            // 3. ContentContainer
            GameObject contentGO = new GameObject("ContentContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            contentGO.transform.SetParent(rootGO.transform, false);
            RectTransform contentRt = contentGO.GetComponent<RectTransform>();
            contentRt.anchorMin = Vector2.zero;
            contentRt.anchorMax = Vector2.one;
            contentRt.offsetMin = new Vector2(14f, 8f);
            contentRt.offsetMax = new Vector2(-14f, -8f);

            HorizontalLayoutGroup hlg = contentGO.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 6, 6);
            hlg.spacing = 16;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            // 4. Img_ItemIcon
            GameObject iconGO = new GameObject("Img_ItemIcon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            iconGO.transform.SetParent(contentGO.transform, false);
            RectTransform iconRt = iconGO.GetComponent<RectTransform>();
            iconRt.sizeDelta = new Vector2(64f, 64f);

            LayoutElement iconLe = iconGO.GetComponent<LayoutElement>();
            iconLe.preferredWidth = 64f;
            iconLe.preferredHeight = 64f;
            iconLe.minWidth = 64f;
            iconLe.minHeight = 64f;

            Image imgIcon = iconGO.GetComponent<Image>();
            imgIcon.preserveAspect = true;

            // 5. TextContainer
            GameObject textContGO = new GameObject("TextContainer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            textContGO.transform.SetParent(contentGO.transform, false);
            RectTransform textContRt = textContGO.GetComponent<RectTransform>();
            textContRt.sizeDelta = new Vector2(390f, 84f);

            LayoutElement textLe = textContGO.GetComponent<LayoutElement>();
            textLe.flexibleWidth = 1f;
            textLe.flexibleHeight = 1f;

            VerticalLayoutGroup vlg = textContGO.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(0, 0, 0, 0);
            vlg.spacing = 5;
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // 6. Text Elements
            TextMeshProUGUI txtName = CreateTMP(textContGO.transform, "Txt_ItemName", font, 19, ColorTextWhite, FontStyles.Bold, TextAlignmentOptions.Left, false);
            txtName.text = "Gậy Gỗ Phòng Vệ";

            TextMeshProUGUI txtHint = CreateTMP(textContGO.transform, "Txt_ItemUsageHint", font, 13, ColorTextHint, FontStyles.Bold, TextAlignmentOptions.Left, true);
            txtHint.text = "<color=#FF9F43>[Chuột Trái] Tấn công / Vung đập</color>";

            TextMeshProUGUI txtFunc = CreateTMP(textContGO.transform, "Txt_ItemFunction", font, 12.5f, ColorTextFunction, FontStyles.Normal, TextAlignmentOptions.Left, true);
            txtFunc.text = "Vũ khí cận chiến cầm tay. Gây choáng Infected và tiêu hao 35 Thể lực.";

            // 7. Bind references into HeldItemCardUI
            HeldItemCardUI cardScript = rootGO.GetComponent<HeldItemCardUI>();
            SerializedObject so = new SerializedObject(cardScript);
            so.FindProperty("cardCanvasGroup").objectReferenceValue = cg;
            so.FindProperty("cardRectTransform").objectReferenceValue = rootRt;
            so.FindProperty("imgItemIcon").objectReferenceValue = imgIcon;
            so.FindProperty("txtItemName").objectReferenceValue = txtName;
            so.FindProperty("txtItemUsageHint").objectReferenceValue = txtHint;
            so.FindProperty("txtItemFunction").objectReferenceValue = txtFunc;
            so.ApplyModifiedProperties();

            // 8. Save Prefabs
            EnsureDirectory("Assets/Resources/UI");
            EnsureDirectory("Assets/Prefab/UI");

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(rootGO, PREFAB_PATH_1);
            PrefabUtility.SaveAsPrefabAsset(rootGO, PREFAB_PATH_2);

            Object.DestroyImmediate(rootGO);

            Debug.Log($"<color=#00FFA3>[HeldItemCardBuilder] Đã tạo thành công Prefab tại {PREFAB_PATH_1} và {PREFAB_PATH_2}!</color>");
            return savedPrefab;
        }

        [MenuItem("Outbreak/UI/Attach Held Item Card to HUD Prefabs")]
        public static void AttachToHUDPrefabs()
        {
            GameObject cardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH_1);
            if (cardPrefab == null)
            {
                cardPrefab = BuildPrefab();
            }

            // Gắn vào PlayerHUDCanvas.prefab
            string playerHudPath = "Assets/UI/Player/Prefabs/PlayerHUDCanvas.prefab";
            if (File.Exists(playerHudPath))
            {
                GameObject hudRoot = PrefabUtility.LoadPrefabContents(playerHudPath);
                if (hudRoot != null)
                {
                    Transform targetParent = hudRoot.transform.Find("UI_Player");
                    if (targetParent == null) targetParent = hudRoot.transform;

                    if (targetParent.Find("BottomCenter_HeldItemCard") == null)
                    {
                        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, targetParent);
                        instance.name = "BottomCenter_HeldItemCard";

                        RectTransform rt = instance.GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            rt.anchorMin = new Vector2(0.5f, 0f);
                            rt.anchorMax = new Vector2(0.5f, 0f);
                            rt.pivot = new Vector2(0.5f, 0f);
                            rt.anchoredPosition = new Vector2(0f, 40f);
                            rt.sizeDelta = new Vector2(500f, 100f);
                        }
                        Debug.Log("<color=#00FFA3>[HeldItemCardBuilder] Đã gắn BottomCenter_HeldItemCard vào PlayerHUDCanvas.prefab!</color>");
                    }

                    PrefabUtility.SaveAsPrefabAsset(hudRoot, playerHudPath);
                    PrefabUtility.UnloadPrefabContents(hudRoot);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [InitializeOnLoadMethod]
        private static void AutoInit()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(PREFAB_PATH_1) || !File.Exists(PREFAB_PATH_2))
                {
                    RunCompleteSetup();
                }
            };
        }

        [MenuItem("Outbreak/UI/Run Complete Held Item Card Setup")]
        public static void RunCompleteSetup()
        {
            BuildPrefab();
            AttachToHUDPrefabs();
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
            tmp.overflowMode = TextOverflowModes.Ellipsis;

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
