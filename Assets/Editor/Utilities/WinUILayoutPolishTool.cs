using System.IO;
using Outbreak.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Editor.Utilities
{
    public static class WinUILayoutPolishTool
    {
        private const string SurvivorPrefabPath = "Assets/Resources/UI/WinScreen/SurvivorVictoryScreen.prefab";
        private const string InfectedPrefabPath = "Assets/Resources/UI/WinScreen/WinScreenUI.prefab";
        private const string SpriteDir = "Assets/Sprites/UI";
        private const string CardFramePath = "Assets/Sprites/UI/WinCard_Frame.png";
        private const string BadgeFramePath = "Assets/Sprites/UI/WinBadge_Frame.png";

        private static readonly Color SurvivorCardTint = new Color(0.22f, 0.85f, 0.98f, 1f);
        private static readonly Color SurvivorBadgeTint = new Color(0.20f, 0.92f, 0.65f, 1f);
        private static readonly Color InfectedCardTint = new Color(0.98f, 0.36f, 0.36f, 1f);
        private static readonly Color DetailsBgColor = new Color(0.020f, 0.055f, 0.090f, 0.96f);

        [MenuItem("Tools/Outbreak/Polish Win UI Prefab Layouts")]
        public static void PolishBothWinPrefabs()
        {
            Sprite cardSprite = EnsureFrameSprite(CardFramePath, 256, 256, 18, 3, true);
            Sprite badgeSprite = EnsureFrameSprite(BadgeFramePath, 256, 96, 14, 3, false);

            int updated = 0;
            if (PolishSurvivorPrefab(cardSprite, badgeSprite)) updated++;
            if (PolishInfectedPrefab(cardSprite)) updated++;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[WinUILayoutPolishTool] Polished {updated}/2 Win UI prefabs with sci-fi card layout.");
        }

        private static bool PolishSurvivorPrefab(Sprite cardSprite, Sprite badgeSprite)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SurvivorPrefabPath);
            if (root == null)
            {
                Debug.LogWarning($"[WinUILayoutPolishTool] Prefab not found: {SurvivorPrefabPath}");
                return false;
            }

            try
            {
                SurvivorVictoryUI ui = root.GetComponentInChildren<SurvivorVictoryUI>(true);
                if (ui == null) return false;

                SerializedObject so = new SerializedObject(ui);
                GameObject contentContainer = so.FindProperty("contentContainer")?.objectReferenceValue as GameObject;
                TextMeshProUGUI textLocation = so.FindProperty("textMissionLocation")?.objectReferenceValue as TextMeshProUGUI;
                TextMeshProUGUI textTime = so.FindProperty("textMissionTime")?.objectReferenceValue as TextMeshProUGUI;
                TextMeshProUGUI textVaccine = so.FindProperty("textVaccineStatus")?.objectReferenceValue as TextMeshProUGUI;
                TextMeshProUGUI textTeam = so.FindProperty("textTeamStatus")?.objectReferenceValue as TextMeshProUGUI;
                TextMeshProUGUI textPlayer = so.FindProperty("textPlayerSummary")?.objectReferenceValue as TextMeshProUGUI;
                TextMeshProUGUI textMvp = so.FindProperty("textMvpTitle")?.objectReferenceValue as TextMeshProUGUI;
                TextMeshProUGUI textReward = so.FindProperty("textExpReward")?.objectReferenceValue as TextMeshProUGUI;
                GameObject detailsPopup = so.FindProperty("panelDetailsPopup")?.objectReferenceValue as GameObject;
                TextMeshProUGUI detailsText = so.FindProperty("textDetailsContent")?.objectReferenceValue as TextMeshProUGUI;

                HideFooterWatermark(root);

                if (textReward != null)
                {
                    textReward.gameObject.SetActive(false);
                }

                if (contentContainer != null)
                {
                    ClearContainerFlatBg(contentContainer);
                    Transform containerTf = contentContainer.transform;

                    RectTransform leftCard = EnsureSciFiCard(containerTf, "Card_Left_MissionOverview",
                        new Vector2(0.02f, 0.23f), new Vector2(0.49f, 0.94f), cardSprite, SurvivorCardTint, 0);
                    RectTransform rightCard = EnsureSciFiCard(containerTf, "Card_Right_OperativeDebrief",
                        new Vector2(0.51f, 0.23f), new Vector2(0.98f, 0.94f), cardSprite, SurvivorCardTint, 1);

                    PositionTextInCard(textLocation, leftCard, new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.92f), 26f, TextAlignmentOptions.MidlineLeft);
                    PositionTextInCard(textTime, leftCard, new Vector2(0.04f, 0.30f), new Vector2(0.36f, 0.70f), 46f, TextAlignmentOptions.MidlineLeft);

                    if (textVaccine != null)
                    {
                        RectTransform badgeRt = EnsureBadgeFrame(leftCard, "Badge_VaccineStatus",
                            new Vector2(0.37f, 0.36f), new Vector2(0.95f, 0.66f), badgeSprite, SurvivorBadgeTint);
                        PositionTextInCard(textVaccine, badgeRt, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), 22f, TextAlignmentOptions.Center);
                    }

                    PositionTextInCard(textTeam, leftCard, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.28f), 21f, TextAlignmentOptions.MidlineLeft);

                    PositionTextInCard(textPlayer, rightCard, new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.88f), 24f, TextAlignmentOptions.MidlineLeft);
                    PositionTextInCard(textMvp, rightCard, new Vector2(0.05f, 0.18f), new Vector2(0.95f, 0.58f), 36f, TextAlignmentOptions.MidlineLeft);
                }

                PolishDetailsPopup(detailsPopup, detailsText, SurvivorCardTint);

                PrefabUtility.SaveAsPrefabAsset(root, SurvivorPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool PolishInfectedPrefab(Sprite cardSprite)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(InfectedPrefabPath);
            if (root == null)
            {
                Debug.LogWarning($"[WinUILayoutPolishTool] Prefab not found: {InfectedPrefabPath}");
                return false;
            }

            try
            {
                WinScreenUI ui = root.GetComponentInChildren<WinScreenUI>(true);
                if (ui == null) return false;

                SerializedObject so = new SerializedObject(ui);
                GameObject contentContainer = so.FindProperty("infectedContentContainer")?.objectReferenceValue as GameObject;
                TextMeshProUGUI textReward = so.FindProperty("infectedRewardText")?.objectReferenceValue as TextMeshProUGUI;
                GameObject detailsPopup = so.FindProperty("panelDetailsPopup")?.objectReferenceValue as GameObject;
                TextMeshProUGUI detailsText = so.FindProperty("textDetailsContent")?.objectReferenceValue as TextMeshProUGUI;

                HideFooterWatermark(root);

                if (textReward != null)
                {
                    textReward.gameObject.SetActive(false);
                }

                if (contentContainer != null)
                {
                    ClearContainerFlatBg(contentContainer);
                    Transform containerTf = contentContainer.transform;
                    EnsureSciFiCard(containerTf, "Card_Left_MissionOverview",
                        new Vector2(0.02f, 0.23f), new Vector2(0.49f, 0.94f), cardSprite, InfectedCardTint, 0);
                    EnsureSciFiCard(containerTf, "Card_Right_OperativeDebrief",
                        new Vector2(0.51f, 0.23f), new Vector2(0.98f, 0.94f), cardSprite, InfectedCardTint, 1);
                }

                PolishDetailsPopup(detailsPopup, detailsText, InfectedCardTint);

                PrefabUtility.SaveAsPrefabAsset(root, InfectedPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ClearContainerFlatBg(GameObject container)
        {
            Image bg = container.GetComponent<Image>();
            if (bg != null)
            {
                Color c = bg.color;
                c.a = 0f;
                bg.color = c;
            }
        }

        private static void HideFooterWatermark(GameObject root)
        {
            TextMeshProUGUI[] allTexts = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < allTexts.Length; i++)
            {
                TextMeshProUGUI tmp = allTexts[i];
                if (tmp == null || string.IsNullOrEmpty(tmp.text)) continue;

                if (tmp.text.IndexOf("SU26SE490", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || tmp.text.IndexOf("BIO-CONTAINMENT SUCCESS", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    tmp.gameObject.SetActive(false);
                }
            }
        }

        private static RectTransform EnsureSciFiCard(
            Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Sprite frameSprite, Color tint, int siblingIndex)
        {
            Transform existing = parent.Find(name);
            GameObject cardGo = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(parent, false);
            cardGo.transform.SetSiblingIndex(siblingIndex);

            UnityEngine.UI.Outline oldOutline = cardGo.GetComponent<UnityEngine.UI.Outline>();
            if (oldOutline != null) Object.DestroyImmediate(oldOutline);

            RectTransform rt = cardGo.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;

            Image img = cardGo.GetComponent<Image>();
            if (img == null) img = cardGo.AddComponent<Image>();
            img.sprite = frameSprite;
            img.type = Image.Type.Sliced;
            img.color = tint;
            img.raycastTarget = false;

            return rt;
        }

        private static RectTransform EnsureBadgeFrame(
            Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Sprite badgeSprite, Color tint)
        {
            Transform existing = parent.Find(name);
            GameObject badgeGo = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            badgeGo.transform.SetParent(parent, false);

            RectTransform rt = badgeGo.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;

            Image img = badgeGo.GetComponent<Image>();
            if (img == null) img = badgeGo.AddComponent<Image>();
            img.sprite = badgeSprite;
            img.type = Image.Type.Sliced;
            img.color = tint;
            img.raycastTarget = false;

            return rt;
        }

        private static void PositionTextInCard(
            TextMeshProUGUI tmp, RectTransform parent,
            Vector2 anchorMin, Vector2 anchorMax, float fontSize, TextAlignmentOptions alignment)
        {
            if (tmp == null || parent == null) return;

            tmp.transform.SetParent(parent, false);
            RectTransform rt = tmp.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;

            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
        }

        private static void PolishDetailsPopup(GameObject detailsPopup, TextMeshProUGUI detailsText, Color borderColor)
        {
            if (detailsPopup == null) return;

            RectTransform popupRt = detailsPopup.GetComponent<RectTransform>();
            if (popupRt != null)
            {
                popupRt.anchorMin = new Vector2(0.5f, 0.5f);
                popupRt.anchorMax = new Vector2(0.5f, 0.5f);
                popupRt.pivot = new Vector2(0.5f, 0.5f);
                popupRt.anchoredPosition = Vector2.zero;
                popupRt.sizeDelta = new Vector2(1260f, 740f);
            }

            Image popupBg = detailsPopup.GetComponent<Image>();
            if (popupBg != null)
            {
                popupBg.color = DetailsBgColor;
            }

            UnityEngine.UI.Outline popupOutline = detailsPopup.GetComponent<UnityEngine.UI.Outline>();
            if (popupOutline == null) popupOutline = detailsPopup.AddComponent<UnityEngine.UI.Outline>();
            popupOutline.effectColor = borderColor;
            popupOutline.effectDistance = new Vector2(2.5f, -2.5f);

            if (detailsText != null)
            {
                RectTransform textRt = detailsText.rectTransform;
                textRt.anchorMin = new Vector2(0f, 0f);
                textRt.anchorMax = new Vector2(1f, 1f);
                textRt.offsetMin = new Vector2(56f, 110f);
                textRt.offsetMax = new Vector2(-56f, -48f);

                detailsText.fontSize = 22f;
                detailsText.textWrappingMode = TextWrappingModes.Normal;
                detailsText.alignment = TextAlignmentOptions.TopLeft;
            }
        }

        private static Sprite EnsureFrameSprite(string assetPath, int width, int height, int chamfer, int borderWidth, bool withCornerBrackets)
        {
            if (!Directory.Exists(SpriteDir))
            {
                Directory.CreateDirectory(SpriteDir);
            }

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int dx = Mathf.Min(x, width - 1 - x);
                    int dy = Mathf.Min(y, height - 1 - y);
                    int cornerDist = dx + dy;

                    if (cornerDist < chamfer)
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    bool isOuterBorder = dx < borderWidth || dy < borderWidth || cornerDist < chamfer + borderWidth;
                    bool isInnerGlow = !isOuterBorder && (dx < borderWidth + 5 || dy < borderWidth + 5 || cornerDist < chamfer + borderWidth + 5);
                    bool isBracket = withCornerBrackets
                        && ((dx < 26 && dy < 6) || (dy < 26 && dx < 6))
                        && cornerDist >= chamfer;

                    if (isBracket)
                    {
                        pixels[y * width + x] = new Color(1f, 1f, 1f, 0.98f);
                    }
                    else if (isOuterBorder)
                    {
                        pixels[y * width + x] = new Color(1f, 1f, 1f, 0.85f);
                    }
                    else if (isInnerGlow)
                    {
                        pixels[y * width + x] = new Color(1f, 1f, 1f, 0.18f);
                    }
                    else
                    {
                        pixels[y * width + x] = new Color(0.06f, 0.14f, 0.20f, 0.88f);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = new Vector4(36, 36, 36, 36);
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }
    }
}
