using OUTBREAK.Lobby;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Editor
{
    public static class SetupShopCharacterTemplateUI
    {
        private const string RobotoFontPath = "Assets/Fonts/Roboto_Condensed-Medium SDF.asset";

        [MenuItem("Outbreak/UI Builders/Setup Shop Character Template (Map + Character)", false, 11)]
        public static void SetupShopTemplate()
        {
            var shopManager = Object.FindAnyObjectByType<LobbyShopManager>(FindObjectsInactive.Include);
            if (shopManager == null)
            {
                Debug.LogError("[ShopBuilder] LobbyShopManager not found in active scene. Open your Lobby scene first.");
                return;
            }

            var shopSo = new SerializedObject(shopManager);
            var shopCardProp = shopSo.FindProperty("shopCard");
            var containerProp = shopSo.FindProperty("cardContainer");
            var map2CardProp = shopSo.FindProperty("map2Card");
            var charTemplateProp = shopSo.FindProperty("characterCardTemplate");

            RectTransform shopCard = shopCardProp?.objectReferenceValue as RectTransform;
            Transform mapsContainer = containerProp?.objectReferenceValue as Transform;
            LobbyShopMapCard map2Card = map2CardProp?.objectReferenceValue as LobbyShopMapCard;

            if (mapsContainer == null && map2Card != null)
            {
                mapsContainer = map2Card.transform.parent;
                if (containerProp != null) containerProp.objectReferenceValue = mapsContainer;
            }

            if (mapsContainer == null)
            {
                Debug.LogError("[ShopBuilder] cardContainer is not assigned on LobbyShopManager.");
                return;
            }

            Transform tabParent = shopCard != null ? shopCard : mapsContainer.parent;
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RobotoFontPath);

            // Clean up any old CharacterCard_Template from mapsContainer
            Transform oldInMaps = mapsContainer.Find("CharacterCard_Template");
            if (oldInMaps != null) Undo.DestroyObjectImmediate(oldInMaps.gameObject);

            // Create Tab Bar (MAPS | CHARACTERS)
            Transform oldTabBar = tabParent.Find("ShopTabBar");
            if (oldTabBar != null) Undo.DestroyObjectImmediate(oldTabBar.gameObject);

            GameObject tabBar = new GameObject("ShopTabBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            Undo.RegisterCreatedObjectUndo(tabBar, "Create ShopTabBar");
            tabBar.transform.SetParent(tabParent, false);
            var tabBarRt = tabBar.GetComponent<RectTransform>();
            tabBarRt.anchorMin = new Vector2(0f, 1f);
            tabBarRt.anchorMax = new Vector2(0f, 1f);
            tabBarRt.pivot = new Vector2(0f, 1f);
            tabBarRt.anchoredPosition = new Vector2(56f, -86f);
            tabBarRt.sizeDelta = new Vector2(320f, 40f);

            var tabLayout = tabBar.GetComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 12f;
            tabLayout.childControlWidth = true;
            tabLayout.childControlHeight = true;
            tabLayout.childForceExpandWidth = true;
            tabLayout.childForceExpandHeight = true;

            Sprite pillSprite = CreateRoundedBoxSprite(64, 12, Color.white, new Color(0f, 0.90f, 1f, 0.65f), 2);
            Button btnTabMaps = CreateTabButton("BtnTabMaps", tabBar.transform, "MAPS", font, pillSprite, new Color(0f, 0.90f, 1f, 1f), new Color(0.02f, 0.05f, 0.09f, 1f));
            Button btnTabChars = CreateTabButton("BtnTabCharacters", tabBar.transform, "CHARACTERS", font, pillSprite, new Color(0.027f, 0.082f, 0.125f, 0.90f), new Color(0f, 0.96f, 1f, 1f));
            UnityEventTools.AddIntPersistentListener(btnTabMaps.onClick, shopManager.SelectTab, 0);
            UnityEventTools.AddIntPersistentListener(btnTabChars.onClick, shopManager.SelectTab, 1);

            var mapsRt = mapsContainer.GetComponent<RectTransform>();
            if (mapsRt != null)
            {
                mapsRt.anchorMin = Vector2.zero;
                mapsRt.anchorMax = Vector2.one;
                mapsRt.pivot = new Vector2(0.5f, 0.5f);
                mapsRt.offsetMin = new Vector2(56f, 40f);
                mapsRt.offsetMax = new Vector2(-56f, -152f);
            }
            EnsureHorizontalLayout(mapsContainer.gameObject);

            // Create CharactersTabContainer matching mapsContainer's RectTransform
            Transform oldCharContainer = mapsContainer.parent.Find("CharactersTabContainer");
            if (oldCharContainer != null) Undo.DestroyObjectImmediate(oldCharContainer.gameObject);

            GameObject charsContainer = new GameObject("CharactersTabContainer", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(charsContainer, "Create CharactersTabContainer");
            charsContainer.transform.SetParent(mapsContainer.parent, false);
            CopyRectTransform(mapsRt, charsContainer.GetComponent<RectTransform>());
            EnsureHorizontalLayout(charsContainer);

            // Build clean CharacterCard_Template matching Map Shop Card style
            Sprite cardGlassSprite = CreateRoundedBoxSprite(64, 16, new Color(0.055f, 0.085f, 0.125f, 0.92f), new Color(0.45f, 0.56f, 0.66f, 0.48f), 2);
            Sprite buyBtnSprite = CreateRoundedBoxSprite(64, 20, new Color(0.08f, 0.10f, 0.14f, 0.95f), new Color(1f, 0.55f, 0.15f, 0.95f), 2);

            GameObject templateObj = new GameObject("CharacterCard_Template", typeof(RectTransform), typeof(Image), typeof(LobbyShopCharacterCard));
            Undo.RegisterCreatedObjectUndo(templateObj, "Create CharacterCard_Template");
            templateObj.transform.SetParent(charsContainer.transform, false);

            var cardRt = templateObj.GetComponent<RectTransform>();
            Vector2 targetCardSize = map2Card != null
                ? map2Card.GetComponent<RectTransform>().sizeDelta
                : new Vector2(280f, 390f);
            cardRt.sizeDelta = targetCardSize;
            var cardImg = templateObj.GetComponent<Image>();
            cardImg.sprite = cardGlassSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = Color.white;

            // 1. Portrait Thumbnail (top)
            GameObject thumbObj = new GameObject("ImgThumbnail", typeof(RectTransform), typeof(Image));
            thumbObj.transform.SetParent(templateObj.transform, false);
            var thumbRt = thumbObj.GetComponent<RectTransform>();
            thumbRt.anchorMin = new Vector2(0.5f, 1f);
            thumbRt.anchorMax = new Vector2(0.5f, 1f);
            thumbRt.pivot = new Vector2(0.5f, 1f);
            thumbRt.anchoredPosition = new Vector2(0f, -18f);
            thumbRt.sizeDelta = new Vector2(236f, 200f);
            var thumbImg = thumbObj.GetComponent<Image>();
            thumbImg.preserveAspect = true;
            thumbImg.raycastTarget = false;

            // 2. Character Name
            GameObject nameObj = new GameObject("TxtCharacterName", typeof(RectTransform), typeof(TextMeshProUGUI));
            nameObj.transform.SetParent(templateObj.transform, false);
            var nameRt = nameObj.GetComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0f, 1f);
            nameRt.anchorMax = new Vector2(1f, 1f);
            nameRt.pivot = new Vector2(0.5f, 1f);
            nameRt.anchoredPosition = new Vector2(0f, -234f);
            nameRt.sizeDelta = new Vector2(-24f, 34f);
            var txtName = nameObj.GetComponent<TextMeshProUGUI>();
            txtName.text = "SCIENTIST";
            txtName.fontSize = 22;
            txtName.fontStyle = FontStyles.Bold;
            txtName.alignment = TextAlignmentOptions.Center;
            txtName.color = Color.white;
            if (font != null) txtName.font = font;

            // 3. Price Text
            GameObject priceObj = new GameObject("TxtPrice", typeof(RectTransform), typeof(TextMeshProUGUI));
            priceObj.transform.SetParent(templateObj.transform, false);
            var priceRt = priceObj.GetComponent<RectTransform>();
            priceRt.anchorMin = new Vector2(0f, 1f);
            priceRt.anchorMax = new Vector2(1f, 1f);
            priceRt.pivot = new Vector2(0.5f, 1f);
            priceRt.anchoredPosition = new Vector2(0f, -270f);
            priceRt.sizeDelta = new Vector2(-24f, 28f);
            var txtPrice = priceObj.GetComponent<TextMeshProUGUI>();
            txtPrice.text = "2,000 COIN";
            txtPrice.fontSize = 17;
            txtPrice.fontStyle = FontStyles.Bold;
            txtPrice.alignment = TextAlignmentOptions.Center;
            txtPrice.color = new Color(1f, 0.84f, 0.20f, 1f);
            if (font != null) txtPrice.font = font;

            // 4. Centered BUY Button (bottom)
            GameObject buyObj = new GameObject("BtnBuy", typeof(RectTransform), typeof(Image), typeof(Button));
            buyObj.transform.SetParent(templateObj.transform, false);
            var buyRt = buyObj.GetComponent<RectTransform>();
            buyRt.anchorMin = new Vector2(0.5f, 0f);
            buyRt.anchorMax = new Vector2(0.5f, 0f);
            buyRt.pivot = new Vector2(0.5f, 0f);
            buyRt.anchoredPosition = new Vector2(0f, 24f);
            buyRt.sizeDelta = new Vector2(180f, 44f);
            var buyImg = buyObj.GetComponent<Image>();
            buyImg.sprite = buyBtnSprite;
            buyImg.type = Image.Type.Sliced;
            buyImg.color = Color.white;
            var buyBtn = buyObj.GetComponent<Button>();
            buyBtn.targetGraphic = buyImg;

            GameObject buyTxtObj = new GameObject("TxtBuyStatus", typeof(RectTransform), typeof(TextMeshProUGUI));
            buyTxtObj.transform.SetParent(buyObj.transform, false);
            var buyTxtRt = buyTxtObj.GetComponent<RectTransform>();
            buyTxtRt.anchorMin = Vector2.zero;
            buyTxtRt.anchorMax = Vector2.one;
            buyTxtRt.offsetMin = Vector2.zero;
            buyTxtRt.offsetMax = Vector2.zero;
            var txtBuyStatus = buyTxtObj.GetComponent<TextMeshProUGUI>();
            txtBuyStatus.text = "BUY";
            txtBuyStatus.fontSize = 14;
            txtBuyStatus.fontStyle = FontStyles.Bold;
            txtBuyStatus.alignment = TextAlignmentOptions.Center;
            txtBuyStatus.color = Color.white;
            txtBuyStatus.raycastTarget = false;
            if (font != null) txtBuyStatus.font = font;

            var charCard = templateObj.GetComponent<LobbyShopCharacterCard>();
            var cardSo = new SerializedObject(charCard);
            cardSo.FindProperty("imgThumbnail").objectReferenceValue = thumbImg;
            cardSo.FindProperty("txtCharacterName").objectReferenceValue = txtName;
            cardSo.FindProperty("txtPrice").objectReferenceValue = txtPrice;
            cardSo.FindProperty("btnBuy").objectReferenceValue = buyBtn;
            cardSo.FindProperty("txtBuyStatus").objectReferenceValue = txtBuyStatus;
            cardSo.FindProperty("imgButtonBg").objectReferenceValue = buyImg;
            cardSo.ApplyModifiedPropertiesWithoutUndo();

            templateObj.SetActive(false);
            charsContainer.SetActive(false);

            if (charTemplateProp != null) charTemplateProp.objectReferenceValue = charCard;
            shopSo.FindProperty("btnTabMaps").objectReferenceValue = btnTabMaps;
            shopSo.FindProperty("btnTabCharacters").objectReferenceValue = btnTabChars;
            shopSo.FindProperty("imgTabMapsBg").objectReferenceValue = btnTabMaps.GetComponent<Image>();
            shopSo.FindProperty("imgTabCharactersBg").objectReferenceValue = btnTabChars.GetComponent<Image>();
            shopSo.FindProperty("mapsTabContent").objectReferenceValue = mapsContainer.gameObject;
            shopSo.FindProperty("charactersTabContent").objectReferenceValue = charsContainer;
            shopSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = tabBar;
            Debug.Log("[ShopBuilder] Built 2-Tab Shop (MAPS | CHARACTERS) and wired CharacterCard_Template!");
        }

        private static Button CreateTabButton(string name, Transform parent, string label, TMP_FontAsset font, Sprite sprite, Color bgColor, Color textColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            GameObject txtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(go.transform, false);
            var rt = txtObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var tmp = txtObj.GetComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 15;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = textColor;
            tmp.raycastTarget = false;
            if (font != null) tmp.font = font;

            return btn;
        }

        private static Sprite CreateRoundedBoxSprite(int size, int radius, Color fillColor, Color borderColor, int borderWidth)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - x, 0, x - (size - 1 - radius));
                    float dy = Mathf.Max(radius - y, 0, y - (size - 1 - radius));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist > radius)
                        tex.SetPixel(x, y, Color.clear);
                    else if (dist >= radius - borderWidth || x < borderWidth || x >= size - borderWidth || y < borderWidth || y >= size - borderWidth)
                        tex.SetPixel(x, y, borderColor);
                    else
                        tex.SetPixel(x, y, fillColor);
                }
            }

            tex.Apply();
            Vector4 border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        private static void CopyRectTransform(RectTransform src, RectTransform dst)
        {
            if (src == null || dst == null) return;
            dst.anchorMin = src.anchorMin;
            dst.anchorMax = src.anchorMax;
            dst.pivot = src.pivot;
            dst.offsetMin = src.offsetMin;
            dst.offsetMax = src.offsetMax;
        }

        private static void EnsureHorizontalLayout(GameObject container)
        {
            var hlg = container.GetComponent<HorizontalLayoutGroup>();
            if (hlg == null && container.GetComponent<LayoutGroup>() == null)
            {
                hlg = Undo.AddComponent<HorizontalLayoutGroup>(container);
            }
            if (hlg == null) return;

            hlg.spacing = 28f;
            hlg.childAlignment = TextAnchor.UpperLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
        }

        private static void WireCharacterCardFields(GameObject root, LobbyShopCharacterCard card)
        {
            var so = new SerializedObject(card);

            var thumb = FindComponentByName<Image>(root.transform, "Thumb", "Avatar", "Image", "Icon");
            var txtName = FindComponentByName<TextMeshProUGUI>(root.transform, "Name", "Title");
            var txtPrice = FindComponentByName<TextMeshProUGUI>(root.transform, "Price", "Cost");
            var btnBuy = FindComponentByName<Button>(root.transform, "Buy", "Purchase", "Action");
            var txtStatus = btnBuy != null
                ? btnBuy.GetComponentInChildren<TextMeshProUGUI>(true)
                : FindComponentByName<TextMeshProUGUI>(root.transform, "Status", "Buy");
            var imgBtnBg = btnBuy != null ? btnBuy.GetComponent<Image>() : null;
            var badgeOwned = FindChildContaining(root.transform, "Owned", "Badge");

            if (thumb != null) so.FindProperty("imgThumbnail").objectReferenceValue = thumb;
            if (txtName != null) so.FindProperty("txtCharacterName").objectReferenceValue = txtName;
            if (txtPrice != null) so.FindProperty("txtPrice").objectReferenceValue = txtPrice;
            if (btnBuy != null) so.FindProperty("btnBuy").objectReferenceValue = btnBuy;
            if (txtStatus != null) so.FindProperty("txtBuyStatus").objectReferenceValue = txtStatus;
            if (imgBtnBg != null) so.FindProperty("imgButtonBg").objectReferenceValue = imgBtnBg;
            if (badgeOwned != null) so.FindProperty("badgeOwned").objectReferenceValue = badgeOwned.gameObject;

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T FindComponentByName<T>(Transform root, params string[] keywords) where T : Component
        {
            var all = root.GetComponentsInChildren<T>(true);
            foreach (var kw in keywords)
            {
                foreach (var comp in all)
                {
                    if (comp.transform == root) continue;
                    if (comp.name.IndexOf(kw, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return comp;
                    }
                }
            }
            return all.Length > 0 ? all[0] : null;
        }

        private static Transform FindChildContaining(Transform root, params string[] keywords)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == root) continue;
                foreach (var kw in keywords)
                {
                    if (t.name.IndexOf(kw, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return t;
                    }
                }
            }
            return null;
        }
    }
}
