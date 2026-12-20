using System.Collections.Generic;
using System.IO;
using Fusion;
using OUTBREAK.Character;
using OUTBREAK.Lobby;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Editor
{
    public static class CreateCharacterSelectModalUI
    {
        private const string CatalogAssetPath = "Assets/Resources/CharacterCatalog.asset";
        private const string PlayerV2Path = "Assets/Prefab/Character/Player_V2.prefab";
        private const string PlayerV22Path = "Assets/Prefab/Character/Player_V2_2.prefab";
        private const string RobotoFontPath = "Assets/Fonts/Roboto_Condensed-Medium SDF.asset";
        private const string StudioBackgroundPath = "Assets/Textures/UI/BG_CharacterSelect_Lab.jpg";
        private const string AvatarKanePath = "Assets/Textures/UI/Avatar_Kane.jpg";
        private const string AvatarScientistPath = "Assets/Textures/UI/Avatar_Scientist.jpg";

        [MenuItem("Outbreak/UI Builders/Setup Character Selection UI & Catalog", false, 10)]
        public static void SetupCharacterSelection()
        {
            var catalog = CreateOrUpdateCatalog();
            BuildModalInActiveCanvas(catalog);
        }

        private static CharacterCatalog CreateOrUpdateCatalog()
        {
            if (!Directory.Exists("Assets/Resources"))
            {
                Directory.CreateDirectory("Assets/Resources");
            }

            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CharacterCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            var playerV2 = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerV2Path);
            var playerV22 = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerV22Path);

            var existingKane = catalog.GetById("kane");
            var existingScientist = catalog.GetById("scientist");

            Sprite kaneSprite = LoadOrImportSprite(AvatarKanePath);
            Sprite scientistSprite = LoadOrImportSprite(AvatarScientistPath);

            var definitions = new List<CharacterDefinition>
            {
                new CharacterDefinition
                {
                    characterId = "kane",
                    displayName = "KANE",
                    description = "Standard response operative. Cosmetic appearance only; gameplay stats and roles remain unchanged.",
                    price = 0,
                    unlockedByDefault = true,
                    thumbnail = kaneSprite,
                    matchPrefab = existingKane != null ? existingKane.matchPrefab : default,
                    lobbyVisualPrefab = playerV2
                },
                new CharacterDefinition
                {
                    characterId = "scientist",
                    displayName = "SCIENTIST",
                    description = "Field research specialist. Unlocked and ready for both Lobby and Match deployment.",
                    price = 0,
                    unlockedByDefault = true,
                    thumbnail = scientistSprite,
                    matchPrefab = existingScientist != null ? existingScientist.matchPrefab : default,
                    lobbyVisualPrefab = playerV22
                }
            };

            catalog.SetCharacters(definitions);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return catalog;
        }

        private static Sprite LoadOrImportSprite(string assetPath)
        {
            if (!File.Exists(assetPath)) return null;
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Canvas FindLobbyCanvas()
        {
            GameObject named = GameObject.Find("[NEW]_Canvas_Lobby");
            if (named != null && named.TryGetComponent<Canvas>(out var namedCanvas))
            {
                return namedCanvas;
            }

            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var c in canvases)
            {
                if (c != null && c.isActiveAndEnabled && c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    if (c.transform.Find("RoomPanel") != null || c.GetComponentInChildren<LobbyShopManager>(true) != null)
                    {
                        return c;
                    }
                }
            }

            return Object.FindAnyObjectByType<Canvas>();
        }

        private static Transform FindDeepChild(Transform parent, string targetName)
        {
            if (parent == null) return null;
            foreach (Transform child in parent)
            {
                if (child.name == targetName) return child;
                Transform found = FindDeepChild(child, targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static void BuildModalInActiveCanvas(CharacterCatalog catalog)
        {
            Canvas canvas = FindLobbyCanvas();
            if (canvas == null)
            {
                Debug.LogWarning("[CharacterSelectBuilder] No Canvas found in active scene. Open your Lobby scene and run again.");
                return;
            }

            TMP_FontAsset roboto = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RobotoFontPath);
            Sprite glassSprite = CreateRoundedBoxSprite(64, 14, new Color(0.027f, 0.082f, 0.125f, 0.90f), new Color(0f, 0.90f, 1f, 0.42f), 2);
            Sprite btnSprite = CreateRoundedBoxSprite(64, 12, Color.white, new Color(0f, 0.90f, 1f, 0.55f), 2);

            Transform existing = canvas.transform.Find("LobbyCharacterSelectModal");
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing.gameObject);
            }

            GameObject modalRoot = new GameObject("LobbyCharacterSelectModal", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(LobbyCharacterSelectModal));
            Undo.RegisterCreatedObjectUndo(modalRoot, "Create LobbyCharacterSelectModal");
            modalRoot.transform.SetParent(canvas.transform, false);

            var rootRt = modalRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var bg = modalRoot.GetComponent<Image>();
            bg.color = new Color(0.02f, 0.055f, 0.095f, 1f);
            bg.raycastTarget = true;

            GameObject fullScreenStageObj = new GameObject("FullScreen3DStage", typeof(RectTransform), typeof(RawImage));
            fullScreenStageObj.transform.SetParent(modalRoot.transform, false);
            StretchFull(fullScreenStageObj.GetComponent<RectTransform>());
            var fullScreenPreviewImage = fullScreenStageObj.GetComponent<RawImage>();
            fullScreenPreviewImage.color = Color.white;
            fullScreenPreviewImage.raycastTarget = false;
            Texture2D studioBgTex = AssetDatabase.LoadAssetAtPath<Texture2D>(StudioBackgroundPath);

            GameObject headerBar = CreatePanel("HeaderBar", modalRoot.transform, new Color(0.027f, 0.082f, 0.125f, 0.96f));
            var headerRt = headerBar.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.sizeDelta = new Vector2(0f, 72f);

            Button btnClose = CreateButton("BtnClose", headerBar.transform, "< BACK", new Color(0.05f, 0.14f, 0.21f, 1f), new Color(0f, 0.96f, 1f, 1f), roboto, btnSprite);
            var closeRt = btnClose.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(0f, 0.5f);
            closeRt.anchorMax = new Vector2(0f, 0.5f);
            closeRt.pivot = new Vector2(0f, 0.5f);
            closeRt.anchoredPosition = new Vector2(28f, 0f);
            closeRt.sizeDelta = new Vector2(124f, 42f);

            var txtHeaderTitle = CreateText("TxtHeaderTitle", headerBar.transform, "CHARACTERS  <color=#00E5FF>// OUTFIT</color>", 22, Color.white, TextAlignmentOptions.Left, roboto);
            var titleRt = txtHeaderTitle.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 0.5f);
            titleRt.anchorMax = new Vector2(0f, 0.5f);
            titleRt.pivot = new Vector2(0f, 0.5f);
            titleRt.anchoredPosition = new Vector2(180f, 0f);
            titleRt.sizeDelta = new Vector2(420f, 40f);

            var txtCoin = CreateText("TxtCoinBalance", headerBar.transform, "1,000 COIN", 20, new Color(1f, 0.84f, 0.25f, 1f), TextAlignmentOptions.Right, roboto);
            var coinRt = txtCoin.rectTransform;
            coinRt.anchorMin = new Vector2(1f, 0.5f);
            coinRt.anchorMax = new Vector2(1f, 0.5f);
            coinRt.pivot = new Vector2(1f, 0.5f);
            coinRt.anchoredPosition = new Vector2(-32f, 0f);
            coinRt.sizeDelta = new Vector2(220f, 40f);

            GameObject infoPanel = CreatePanel("InfoPanel", modalRoot.transform, Color.white, glassSprite);
            var infoRt = infoPanel.GetComponent<RectTransform>();
            infoRt.anchorMin = new Vector2(0.035f, 0.30f);
            infoRt.anchorMax = new Vector2(0.315f, 0.78f);
            infoRt.offsetMin = Vector2.zero;
            infoRt.offsetMax = Vector2.zero;

            var txtSubtitle = CreateText("TxtSubtitle", infoPanel.transform, "AGENT", 13, new Color(0f, 0.90f, 1f, 0.90f), TextAlignmentOptions.Left, roboto);
            SetAnchored(txtSubtitle.rectTransform, new Vector2(26f, -24f), new Vector2(120f, 22f));

            var txtStatus = CreateText("TxtStatusLine", infoPanel.transform, "OWNED • EQUIPPED", 13, new Color(0f, 1f, 0.64f, 1f), TextAlignmentOptions.Right, roboto);
            var statusRt = txtStatus.rectTransform;
            statusRt.anchorMin = new Vector2(1f, 1f);
            statusRt.anchorMax = new Vector2(1f, 1f);
            statusRt.pivot = new Vector2(1f, 1f);
            statusRt.anchoredPosition = new Vector2(-26f, -24f);
            statusRt.sizeDelta = new Vector2(200f, 22f);

            var txtName = CreateText("TxtCharacterName", infoPanel.transform, "KANE", 44, Color.white, TextAlignmentOptions.Left, roboto);
            SetAnchored(txtName.rectTransform, new Vector2(26f, -54f), new Vector2(400f, 54f));

            GameObject infoDivider = CreatePanel("InfoDivider", infoPanel.transform, new Color(0f, 0.90f, 1f, 0.35f));
            var divRt = infoDivider.GetComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0f, 1f);
            divRt.anchorMax = new Vector2(1f, 1f);
            divRt.pivot = new Vector2(0.5f, 1f);
            divRt.offsetMin = new Vector2(26f, -120f);
            divRt.offsetMax = new Vector2(-26f, -118f);

            var txtDesc = CreateText("TxtDescription", infoPanel.transform, "Standard response operative.", 17, new Color(0.80f, 0.87f, 0.93f, 1f), TextAlignmentOptions.TopLeft, roboto);
            txtDesc.textWrappingMode = TextWrappingModes.Normal;
            var descRt = txtDesc.rectTransform;
            descRt.anchorMin = new Vector2(0f, 0f);
            descRt.anchorMax = new Vector2(1f, 1f);
            descRt.offsetMin = new Vector2(26f, 92f);
            descRt.offsetMax = new Vector2(-26f, -134f);

            Button btnEquip = CreateButton("BtnEquip", infoPanel.transform, "EQUIP", new Color(0f, 0.90f, 1f, 1f), new Color(0.02f, 0.05f, 0.09f, 1f), roboto, btnSprite);
            var equipRt = btnEquip.GetComponent<RectTransform>();
            equipRt.anchorMin = new Vector2(0.06f, 0.06f);
            equipRt.anchorMax = new Vector2(0.94f, 0.06f);
            equipRt.pivot = new Vector2(0.5f, 0f);
            equipRt.sizeDelta = new Vector2(0f, 52f);

            GameObject dragZoneObj = new GameObject("CenterDragZone", typeof(RectTransform), typeof(Image), typeof(CharacterPreviewDragArea));
            dragZoneObj.transform.SetParent(modalRoot.transform, false);
            var dzRt = dragZoneObj.GetComponent<RectTransform>();
            dzRt.anchorMin = new Vector2(0.35f, 0.08f);
            dzRt.anchorMax = new Vector2(0.75f, 0.90f);
            dzRt.offsetMin = Vector2.zero;
            dzRt.offsetMax = Vector2.zero;
            dragZoneObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            var dragArea = dragZoneObj.GetComponent<CharacterPreviewDragArea>();

            var txtDragHint = CreateText("TxtDragHint", dragZoneObj.transform, "< DRAG TO ROTATE 360° >", 14, new Color(0f, 0.90f, 1f, 0.85f), TextAlignmentOptions.Center, roboto);
            txtDragHint.raycastTarget = false;
            var hintRt = txtDragHint.rectTransform;
            hintRt.anchorMin = new Vector2(0.5f, 0f);
            hintRt.anchorMax = new Vector2(0.5f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.anchoredPosition = new Vector2(0f, 18f);
            hintRt.sizeDelta = new Vector2(300f, 26f);

            GameObject rightPanel = CreatePanel("AgentsPanel", modalRoot.transform, Color.white, glassSprite);
            var rightRt = rightPanel.GetComponent<RectTransform>();
            rightRt.anchorMin = new Vector2(0.695f, 0.30f);
            rightRt.anchorMax = new Vector2(0.965f, 0.78f);
            rightRt.offsetMin = Vector2.zero;
            rightRt.offsetMax = Vector2.zero;

            var txtAgentsHeader = CreateText("TxtAgentsHeader", rightPanel.transform, "AGENTS", 18, Color.white, TextAlignmentOptions.Left, roboto);
            SetAnchored(txtAgentsHeader.rectTransform, new Vector2(20f, -20f), new Vector2(140f, 26f));

            int count = catalog != null ? catalog.GetAll().Count : 2;
            var txtUnlockedCount = CreateText("TxtUnlockedCount", rightPanel.transform, $"{count} UNLOCKED", 13, new Color(0f, 0.90f, 1f, 0.75f), TextAlignmentOptions.Right, roboto);
            var countRt = txtUnlockedCount.rectTransform;
            countRt.anchorMin = new Vector2(1f, 1f);
            countRt.anchorMax = new Vector2(1f, 1f);
            countRt.pivot = new Vector2(1f, 1f);
            countRt.anchoredPosition = new Vector2(-20f, -22f);
            countRt.sizeDelta = new Vector2(140f, 22f);

            GameObject rightDivider = CreatePanel("RightDivider", rightPanel.transform, new Color(0f, 0.90f, 1f, 0.30f));
            var rDivRt = rightDivider.GetComponent<RectTransform>();
            rDivRt.anchorMin = new Vector2(0f, 1f);
            rDivRt.anchorMax = new Vector2(1f, 1f);
            rDivRt.pivot = new Vector2(0.5f, 1f);
            rDivRt.offsetMin = new Vector2(20f, -54f);
            rDivRt.offsetMax = new Vector2(-20f, -52f);

            GameObject cardListPanel = new GameObject("CardListContainer", typeof(RectTransform));
            cardListPanel.transform.SetParent(rightPanel.transform, false);
            var listRt = cardListPanel.GetComponent<RectTransform>();
            listRt.anchorMin = new Vector2(0f, 0f);
            listRt.anchorMax = new Vector2(1f, 1f);
            listRt.offsetMin = new Vector2(0f, 12f);
            listRt.offsetMax = new Vector2(0f, -62f);

            var layout = cardListPanel.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            LobbyCharacterCard cardTemplate = CreateCardTemplate(cardListPanel.transform, roboto, btnSprite);
            cardTemplate.gameObject.SetActive(false);

            var txtToast = CreateText("TxtToast", modalRoot.transform, "EQUIPPED", 16, new Color(0f, 1f, 0.64f, 1f), TextAlignmentOptions.Center, roboto);
            txtToast.raycastTarget = false;
            var toastRt = txtToast.rectTransform;
            toastRt.anchorMin = new Vector2(0.5f, 0.04f);
            toastRt.anchorMax = new Vector2(0.5f, 0.04f);
            toastRt.pivot = new Vector2(0.5f, 0f);
            toastRt.sizeDelta = new Vector2(360f, 34f);
            txtToast.gameObject.SetActive(false);

            var modal = modalRoot.GetComponent<LobbyCharacterSelectModal>();
            var so = new SerializedObject(modal);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("btnClose").objectReferenceValue = btnClose;
            so.FindProperty("txtCoinBalance").objectReferenceValue = txtCoin;
            so.FindProperty("txtStatusLine").objectReferenceValue = txtStatus;
            so.FindProperty("txtCharacterName").objectReferenceValue = txtName;
            so.FindProperty("txtDescription").objectReferenceValue = txtDesc;
            so.FindProperty("btnEquip").objectReferenceValue = btnEquip;
            so.FindProperty("txtEquipLabel").objectReferenceValue = btnEquip.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("imgEquipBackground").objectReferenceValue = btnEquip.GetComponent<Image>();
            so.FindProperty("cardContainer").objectReferenceValue = cardListPanel.transform;
            so.FindProperty("cardPrefab").objectReferenceValue = cardTemplate;
            so.FindProperty("fullScreenPreviewImage").objectReferenceValue = fullScreenPreviewImage;
            so.FindProperty("studioBackgroundTexture").objectReferenceValue = studioBgTex;
            so.FindProperty("previewDragArea").objectReferenceValue = dragArea;
            so.FindProperty("modalCanvasGroup").objectReferenceValue = modalRoot.GetComponent<CanvasGroup>();
            so.FindProperty("txtToast").objectReferenceValue = txtToast;
            so.ApplyModifiedPropertiesWithoutUndo();

            Transform existingBtn = FindDeepChild(canvas.transform, "BtnCharacterSelect");
            if (existingBtn != null)
            {
                Undo.DestroyObjectImmediate(existingBtn.gameObject);
            }

            var headerModule = Object.FindAnyObjectByType<LobbyHeaderModule>();
            if (headerModule != null)
            {
                var headerSo = new SerializedObject(headerModule);
                headerSo.FindProperty("characterSelectModal").objectReferenceValue = modal;
                headerSo.FindProperty("btnCharacterSelect").objectReferenceValue = null;
                headerSo.ApplyModifiedPropertiesWithoutUndo();
            }

            modalRoot.transform.SetAsLastSibling();
            modalRoot.SetActive(false);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[CharacterSelectBuilder] Built Character Selection UI (TopBar button removed) under '{canvas.name}'.");
        }

        private static LobbyCharacterCard CreateCardTemplate(Transform parent, TMP_FontAsset font, Sprite cardSprite)
        {
            GameObject cardObj = new GameObject("CharacterCardTemplate", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LobbyCharacterCard));
            cardObj.transform.SetParent(parent, false);
            var rt = cardObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 98f);

            var borderImg = cardObj.GetComponent<Image>();
            borderImg.sprite = cardSprite;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = new Color(0.03f, 0.10f, 0.16f, 0.88f);
            var cardBtn = cardObj.GetComponent<Button>();
            cardBtn.targetGraphic = borderImg;

            GameObject thumbObj = new GameObject("ImgThumbnail", typeof(RectTransform), typeof(Image));
            thumbObj.transform.SetParent(cardObj.transform, false);
            var thumbImg = thumbObj.GetComponent<Image>();
            thumbImg.raycastTarget = false;
            thumbImg.preserveAspect = true;
            var thumbRt = thumbObj.GetComponent<RectTransform>();
            thumbRt.anchorMin = new Vector2(0f, 0.5f);
            thumbRt.anchorMax = new Vector2(0f, 0.5f);
            thumbRt.pivot = new Vector2(0f, 0.5f);
            thumbRt.anchoredPosition = new Vector2(12f, 0f);
            thumbRt.sizeDelta = new Vector2(74f, 74f);

            GameObject badgeObj = CreatePanel("BadgeBg", cardObj.transform, new Color(0f, 1f, 0.64f, 1f), cardSprite);
            badgeObj.GetComponent<Image>().raycastTarget = false;
            var badgeRt = badgeObj.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0f, 1f);
            badgeRt.anchorMax = new Vector2(0f, 1f);
            badgeRt.pivot = new Vector2(0f, 1f);
            badgeRt.anchoredPosition = new Vector2(100f, -14f);
            badgeRt.sizeDelta = new Vector2(96f, 22f);

            var txtBadge = CreateText("TxtBadge", badgeObj.transform, "OWNED", 11, Color.black, TextAlignmentOptions.Center, font);
            txtBadge.raycastTarget = false;
            StretchFull(txtBadge.rectTransform);

            var txtName = CreateText("TxtName", cardObj.transform, "KANE", 22, Color.white, TextAlignmentOptions.Left, font);
            txtName.raycastTarget = false;
            var nameRt = txtName.rectTransform;
            nameRt.anchorMin = new Vector2(0f, 0f);
            nameRt.anchorMax = new Vector2(1f, 0f);
            nameRt.pivot = new Vector2(0f, 0f);
            nameRt.offsetMin = new Vector2(100f, 16f);
            nameRt.offsetMax = new Vector2(-12f, 52f);

            var card = cardObj.GetComponent<LobbyCharacterCard>();
            var so = new SerializedObject(card);
            so.FindProperty("btnSelect").objectReferenceValue = cardBtn;
            so.FindProperty("imgBorder").objectReferenceValue = borderImg;
            so.FindProperty("imgThumbnail").objectReferenceValue = thumbImg;
            so.FindProperty("imgBadgeBg").objectReferenceValue = badgeObj.GetComponent<Image>();
            so.FindProperty("txtBadge").objectReferenceValue = txtBadge;
            so.FindProperty("txtName").objectReferenceValue = txtName;
            so.ApplyModifiedPropertiesWithoutUndo();

            return card;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color, Sprite sprite = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            return go;
        }

        private static Button CreateButton(string name, Transform parent, string label, Color bgColor, Color textColor, TMP_FontAsset font, Sprite sprite = null)
        {
            GameObject go = CreatePanel(name, parent, bgColor, sprite);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            var txt = CreateText("Label", go.transform, label, 16, textColor, TextAlignmentOptions.Center, font);
            txt.raycastTarget = false;
            StretchFull(txt.rectTransform);
            return btn;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string content, float fontSize, Color color, TextAlignmentOptions align, TMP_FontAsset font)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = FontStyles.Bold;
            if (font != null)
            {
                tmp.font = font;
            }
            return tmp;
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
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (dist >= radius - borderWidth || x < borderWidth || x >= size - borderWidth || y < borderWidth || y >= size - borderWidth)
                    {
                        tex.SetPixel(x, y, borderColor);
                    }
                    else
                    {
                        tex.SetPixel(x, y, fillColor);
                    }
                }
            }

            tex.Apply();
            Vector4 border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        private static void SetAnchored(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
