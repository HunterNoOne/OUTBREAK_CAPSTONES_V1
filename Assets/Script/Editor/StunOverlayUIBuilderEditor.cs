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
    /// Editor Tool dựng sẵn Prefab và gắn UI Báo Choáng (HUD_StunOverlay).
    /// Đặt ở Top-Center màn hình hiển thị trực quan khi Người chơi hoặc Quái vật (Infected) bị trúng súng điện hoặc gậy.
    /// Thiết kế chuẩn Inspector-driven (100% Canvas Prefab, cấm sinh code runtime).
    /// Người dùng có thể tùy ý mở Prefab trong Inspector để chỉnh sửa layout, font chữ, màu sắc, scale.
    /// </summary>
    public static class StunOverlayUIBuilderEditor
    {
        private const string FONT_PATH = "Assets/Fonts/SVN-Avo Bold SDF.asset";
        private const string SPR_PANEL_GLASS = "Assets/Resources/UI/spr_panel_glass_neon.png";
        private const string PREFAB_PATH = "Assets/Prefab/UI/HUD_StunOverlay.prefab";
        private const string PLAYER_HUD_CANVAS_PATH = "Assets/UI/Player/Prefabs/PlayerHUDCanvas.prefab";

        private static readonly Color ColorDarkBg = new Color(0.12f, 0.08f, 0.02f, 0.92f);
        private static readonly Color ColorGoldGlow = new Color(1f, 0.85f, 0.1f, 0.9f);
        private static readonly Color ColorSubHint = new Color(0.9f, 0.9f, 0.9f, 0.85f);

        [MenuItem("OUTBREAK/UI/Build & Attach Stun Overlay UI")]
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
            GameObject rootGO = new GameObject("HUD_StunOverlay", typeof(RectTransform), typeof(CanvasGroup), typeof(StunOverlayUI));
            RectTransform rootRt = rootGO.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 1f);
            rootRt.anchorMax = new Vector2(0.5f, 1f);
            rootRt.pivot = new Vector2(0.5f, 1f);
            rootRt.anchoredPosition = new Vector2(0f, -110f);
            rootRt.sizeDelta = new Vector2(340f, 100f);

            CanvasGroup cg = rootGO.GetComponent<CanvasGroup>();
            cg.alpha = 1f; // Để 1 trên Prefab để dễ preview / chỉnh sửa trực quan trong Inspector & Scene
            cg.blocksRaycasts = false;
            cg.interactable = false;

            // 2. Background
            GameObject bgGO = new GameObject("Background", typeof(RectTransform), typeof(Image), typeof(Outline));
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
            outline.effectColor = ColorGoldGlow;
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            // 3. BorderGlow
            GameObject glowGO = new GameObject("BorderGlow", typeof(RectTransform), typeof(Image));
            glowGO.transform.SetParent(rootGO.transform, false);
            RectTransform glowRt = glowGO.GetComponent<RectTransform>();
            glowRt.anchorMin = Vector2.zero;
            glowRt.anchorMax = Vector2.one;
            glowRt.sizeDelta = Vector2.zero;
            glowRt.anchoredPosition = Vector2.zero;

            Image glowImg = glowGO.GetComponent<Image>();
            glowImg.color = new Color(1f, 0.85f, 0.1f, 0.08f);

            // 4. Txt_Title
            TextMeshProUGUI txtTitle = CreateTMP(rootGO.transform, "Txt_Title", font, 23f, ColorGoldGlow, FontStyles.Bold, TextAlignmentOptions.Center, false);
            RectTransform titleRt = txtTitle.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -8f);
            titleRt.sizeDelta = new Vector2(-20f, 32f);
            txtTitle.text = "BỊ CHOÁNG";

            // 5. Txt_Timer
            TextMeshProUGUI txtTimer = CreateTMP(rootGO.transform, "Txt_Timer", font, 18f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, false);
            RectTransform timerRt = txtTimer.GetComponent<RectTransform>();
            timerRt.anchorMin = new Vector2(0f, 0.5f);
            timerRt.anchorMax = new Vector2(1f, 0.5f);
            timerRt.pivot = new Vector2(0.5f, 0.5f);
            timerRt.anchoredPosition = new Vector2(0f, -5f);
            timerRt.sizeDelta = new Vector2(-20f, 26f);
            txtTimer.text = "Tỉnh lại sau: 4 giây";

            // 6. Txt_SubHint
            TextMeshProUGUI txtSubHint = CreateTMP(rootGO.transform, "Txt_SubHint", font, 12f, ColorSubHint, FontStyles.Normal, TextAlignmentOptions.Center, false);
            RectTransform subHintRt = txtSubHint.GetComponent<RectTransform>();
            subHintRt.anchorMin = new Vector2(0f, 0f);
            subHintRt.anchorMax = new Vector2(1f, 0f);
            subHintRt.pivot = new Vector2(0.5f, 0f);
            subHintRt.anchoredPosition = new Vector2(0f, 8f);
            subHintRt.sizeDelta = new Vector2(-20f, 20f);
            txtSubHint.text = "Không thể di chuyển hoặc tấn công!";

            // 7. AutoBind
            StunOverlayUI stunUI = rootGO.GetComponent<StunOverlayUI>();
            if (stunUI != null)
            {
                stunUI.AutoBindComponents();
            }

            // Save Prefab
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(rootGO, PREFAB_PATH);
            Object.DestroyImmediate(rootGO);

            Debug.Log($"<color=#FFD700>[StunOverlayUIBuilder] Đã tạo thành công Prefab tại: {PREFAB_PATH}</color>");
            return savedPrefab;
        }

        public static void AttachToPlayerHUD(GameObject stunPrefab)
        {
            if (stunPrefab == null)
            {
                stunPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
                if (stunPrefab == null) stunPrefab = BuildPrefab();
            }

            if (!File.Exists(PLAYER_HUD_CANVAS_PATH)) return;

            GameObject hudRoot = PrefabUtility.LoadPrefabContents(PLAYER_HUD_CANVAS_PATH);
            if (hudRoot != null)
            {
                Transform targetParent = hudRoot.transform.Find("UI_Player");
                if (targetParent == null) targetParent = hudRoot.transform;

                Transform existing = targetParent.Find("HUD_StunOverlay");
                if (existing != null)
                {
                    Object.DestroyImmediate(existing.gameObject);
                }

                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(stunPrefab, targetParent);
                instance.name = "HUD_StunOverlay";

                RectTransform rt = instance.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.5f, 1f);
                    rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.pivot = new Vector2(0.5f, 1f);
                    rt.anchoredPosition = new Vector2(0f, -110f);
                    rt.sizeDelta = new Vector2(340f, 100f);
                }

                PrefabUtility.SaveAsPrefabAsset(hudRoot, PLAYER_HUD_CANVAS_PATH);
                PrefabUtility.UnloadPrefabContents(hudRoot);
                Debug.Log("<color=#00FFA3>[StunOverlayUIBuilder] Đã gắn HUD_StunOverlay vào PlayerHUDCanvas.prefab!</color>");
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
