using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Dark Stylized Sci-Fi Enhancer for Dat_UI and Dat_LobbyScene.
    /// Perfectly formats the 3D Stage, Podium Rune, Lighting, and FullHD 1920x1080 Canvas UI
    /// to match the dark stylized multiplayer lobby mockup 100%.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(-50)]
    public class DatLobbySceneEnhancer : MonoBehaviour
    {
        private void OnEnable()
        {
            ApplyEnhancements();
        }

        private void Start()
        {
            ApplyEnhancements();
        }

        [ContextMenu("Refresh Dark Stylized UI")]
        public void ApplyEnhancements()
        {
            SetupCameraAndLights();
            Setup3DPodiumAndCharacter();
            SetupCanvasScaler();
            SetupTopHeaderBar();
            SetupLeftColumnUI();
            SetupRightPlayerListUI();
        }

        private void SetupCameraAndLights()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.04f, 0.06f, 0.10f, 1f);
                cam.transform.position = new Vector3(0f, 1.15f, -2.9f);
                cam.transform.rotation = Quaternion.Euler(5f, 0f, 0f);
                cam.fieldOfView = 48f;
            }

            GameObject cube = GameObject.Find("Cube");
            if (cube != null) cube.SetActive(false);

            GameObject lightObj = GameObject.Find("LobbyPodiumSpotlight");
            if (lightObj == null) lightObj = new GameObject("LobbyPodiumSpotlight");
            Light spot = lightObj.GetComponent<Light>();
            if (spot == null) spot = lightObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 8f;
            spot.spotAngle = 65f;
            spot.color = new Color(0.6f, 0.9f, 1f, 1f);
            spot.intensity = 2.5f;
            lightObj.transform.position = new Vector3(0f, 3.2f, 0f);
            lightObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private void Setup3DPodiumAndCharacter()
        {
            GameObject stage = GameObject.Find("LobbyPodiumStage");
            if (stage == null)
            {
                stage = new GameObject("LobbyPodiumStage");
                stage.transform.position = Vector3.zero;
            }

            // Base Cylinder
            Transform baseT = stage.transform.Find("BaseDisc");
            GameObject baseDisc = baseT != null ? baseT.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseDisc.name = "BaseDisc";
            baseDisc.transform.SetParent(stage.transform, false);
            baseDisc.transform.localPosition = new Vector3(0f, -0.08f, 0f);
            baseDisc.transform.localScale = new Vector3(2.8f, 0.08f, 2.8f);
            var baseRenderer = baseDisc.GetComponent<MeshRenderer>();
            if (baseRenderer != null)
            {
                Material mat = new Material(Shader.Find("Standard"));
                mat.color = new Color(0.10f, 0.14f, 0.20f, 1f);
                mat.SetFloat("_Glossiness", 0.75f);
                baseRenderer.material = mat;
            }

            // Rune Decal Quad
            Sprite sprRune = Resources.Load<Sprite>("UI/spr_podium_rune");
            Transform runeT = stage.transform.Find("RuneFloorDecal");
            GameObject runeObj = runeT != null ? runeT.gameObject : GameObject.CreatePrimitive(PrimitiveType.Quad);
            runeObj.name = "RuneFloorDecal";
            runeObj.transform.SetParent(stage.transform, false);
            runeObj.transform.localPosition = new Vector3(0f, 0.005f, 0f);
            runeObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            runeObj.transform.localScale = new Vector3(2.5f, 2.5f, 1f);
            var quadCollider = runeObj.GetComponent<Collider>();
            if (quadCollider != null) DestroyImmediate(quadCollider);
            var runeRenderer = runeObj.GetComponent<MeshRenderer>();
            if (runeRenderer != null)
            {
                Material runeMat = new Material(Shader.Find("Unlit/Transparent"));
                if (sprRune != null) runeMat.mainTexture = sprRune.texture;
                runeMat.color = new Color(0.1f, 0.9f, 1f, 0.95f);
                runeRenderer.material = runeMat;
            }

            // Backdrop Wall
            Transform backT = stage.transform.Find("BackdropWall");
            GameObject backdrop = backT != null ? backT.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            backdrop.name = "BackdropWall";
            backdrop.transform.SetParent(stage.transform, false);
            backdrop.transform.localPosition = new Vector3(0f, 1.5f, 2.2f);
            backdrop.transform.localScale = new Vector3(10f, 5f, 0.2f);
            var backRenderer = backdrop.GetComponent<MeshRenderer>();
            if (backRenderer != null)
            {
                Material wallMat = new Material(Shader.Find("Standard"));
                wallMat.color = new Color(0.05f, 0.07f, 0.11f, 1f);
                backRenderer.material = wallMat;
            }

            // 3D Character Model
            GameObject charVisual = GameObject.Find("LobbyCharacterVisual");
            if (charVisual == null)
            {
                GameObject prefab = Resources.Load<GameObject>("Character/LobbyCharacter");
                if (prefab == null)
                {
                    #if UNITY_EDITOR
                    prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Character/Chubby_Male_Explorer_Character_(Animated__Idle).prefab");
                    #endif
                }
                if (prefab != null)
                {
                    charVisual = Instantiate(prefab, new Vector3(0f, 0.02f, 0f), Quaternion.Euler(0f, 180f, 0f));
                    charVisual.name = "LobbyCharacterVisual";
                    charVisual.transform.SetParent(stage.transform, true);
                }
            }
            if (charVisual != null)
            {
                Animator anim = charVisual.GetComponentInChildren<Animator>();
                if (anim != null) anim.enabled = true;
            }
        }

        private void SetupCanvasScaler()
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        private void SetupTopHeaderBar()
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            GameObject roomPanel = GameObject.Find("RoomPanel");
            Transform parent = roomPanel != null ? roomPanel.transform : canvas.transform;

            GameObject headerObj = GameObject.Find("TopHeaderBar");
            if (headerObj != null && headerObj.GetComponent<RectTransform>() == null)
            {
                DestroyImmediate(headerObj);
                headerObj = null;
            }
            if (headerObj == null)
            {
                headerObj = new GameObject("TopHeaderBar", typeof(RectTransform));
                headerObj.transform.SetParent(parent, false);
            }
            RectTransform headerRect = headerObj.GetComponent<RectTransform>();
            if (headerRect == null) headerRect = headerObj.AddComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f); headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = new Vector2(0f, -20f);
            headerRect.sizeDelta = new Vector2(-120f, 56f);

            // Title
            Transform titleT = headerObj.transform.Find("TxtHeaderTitle");
            TextMeshProUGUI titleTmp = titleT != null ? titleT.GetComponent<TextMeshProUGUI>() : CreateTMPText(headerObj.transform, "TxtHeaderTitle", "MULTIPLAYER LOBBY", new Vector2(0f, 0f), new Vector2(350f, 50f), 24, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            if (titleTmp != null) { titleTmp.fontSize = 24; titleTmp.fontStyle = FontStyles.Bold; }

            // Widgets
            Sprite sprSlotSlate = Resources.Load<Sprite>("UI/spr_panel_slot_slate");
            Sprite sprIconCoin = Resources.Load<Sprite>("UI/spr_icon_coin");
            Sprite sprIconSkill = Resources.Load<Sprite>("UI/spr_icon_skill");
            Sprite sprIconSettings = Resources.Load<Sprite>("UI/spr_icon_settings");

            Transform widgetsT = headerObj.transform.Find("HeaderWidgets");
            GameObject widgetsObj = null;
            if (widgetsT != null)
            {
                if (widgetsT.GetComponent<RectTransform>() == null)
                {
                    DestroyImmediate(widgetsT.gameObject);
                }
                else
                {
                    widgetsObj = widgetsT.gameObject;
                }
            }
            if (widgetsObj == null)
            {
                widgetsObj = new GameObject("HeaderWidgets", typeof(RectTransform));
                widgetsObj.transform.SetParent(headerObj.transform, false);
            }
            RectTransform wRect = widgetsObj.GetComponent<RectTransform>();
            if (wRect == null) wRect = widgetsObj.AddComponent<RectTransform>();
            wRect.anchorMin = new Vector2(1f, 0.5f); wRect.anchorMax = new Vector2(1f, 0.5f); wRect.pivot = new Vector2(1f, 0.5f);
            wRect.anchoredPosition = Vector2.zero;
            wRect.sizeDelta = new Vector2(400f, 50f);

            if (widgetsObj.transform.Find("CoinWidget") == null)
                CreateWidgetPill(widgetsObj.transform, "CoinWidget", sprIconCoin, "3,750 +", new Vector2(-230f, 0f), new Color(0.98f, 0.75f, 0.15f, 1f), sprSlotSlate);

            if (widgetsObj.transform.Find("SkillWidget") == null)
                CreateWidgetPill(widgetsObj.transform, "SkillWidget", sprIconSkill, "3 SKILL +", new Vector2(-90f, 0f), new Color(0.2f, 0.85f, 0.95f, 1f), sprSlotSlate);

            if (widgetsObj.transform.Find("BtnSettings") == null)
                CreateIconBtn(widgetsObj.transform, "BtnSettings", sprIconSettings, new Vector2(25f, 0f), new Vector2(46f, 46f), sprSlotSlate);
        }

        private void SetupLeftColumnUI()
        {
            Sprite sprPanel = Resources.Load<Sprite>("UI/spr_panel_glass_neon");
            Sprite sprBtnGreen = Resources.Load<Sprite>("UI/spr_btn_ready_green");
            Sprite sprMap1 = Resources.Load<Sprite>("UI/spr_map1_thumb");
            Sprite sprMap2 = Resources.Load<Sprite>("UI/spr_map2_thumb");

            // 1. Room Code Card
            GameObject codeCard = GameObject.Find("RoomCodeCard");
            if (codeCard != null)
            {
                Image bg = codeCard.GetComponent<Image>();
                if (bg != null && sprPanel != null) { bg.sprite = sprPanel; bg.type = Image.Type.Sliced; }
            }

            // 2. Map Selection Card
            GameObject mapCard = GameObject.Find("MapSelectionCard");
            if (mapCard != null)
            {
                Image bg = mapCard.GetComponent<Image>();
                if (bg != null && sprPanel != null) { bg.sprite = sprPanel; bg.type = Image.Type.Sliced; }

                Transform m1ImgT = mapCard.transform.Find("Map1Item/ImgPreview");
                if (m1ImgT != null)
                {
                    Image img = m1ImgT.GetComponent<Image>();
                    if (img != null && sprMap1 != null) { img.sprite = sprMap1; img.color = Color.white; }
                }

                Transform m2ImgT = mapCard.transform.Find("Map2Item/ImgMap2Preview");
                if (m2ImgT != null)
                {
                    Image img = m2ImgT.GetComponent<Image>();
                    if (img != null && sprMap2 != null) { img.sprite = sprMap2; img.color = Color.white; }
                }
            }

            // 3. SẴN SÀNG Button
            GameObject startBtn = GameObject.Find("BtnStartGame");
            if (startBtn != null)
            {
                Image bg = startBtn.GetComponent<Image>();
                if (bg != null && sprBtnGreen != null) { bg.sprite = sprBtnGreen; bg.type = Image.Type.Sliced; bg.color = Color.white; }
                TextMeshProUGUI txt = startBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null)
                {
                    txt.text = "SẴN SÀNG";
                    txt.fontSize = 32;
                    txt.fontStyle = FontStyles.Bold;
                    txt.color = Color.white;
                }
            }
        }

        private void SetupRightPlayerListUI()
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            GameObject roomPanel = GameObject.Find("RoomPanel");
            Transform parent = roomPanel != null ? roomPanel.transform : canvas.transform;

            GameObject playerListObj = GameObject.Find("PlayerListPanel");
            if (playerListObj != null && playerListObj.GetComponent<RectTransform>() == null)
            {
                DestroyImmediate(playerListObj);
                playerListObj = null;
            }
            if (playerListObj == null)
            {
                playerListObj = new GameObject("PlayerListPanel", typeof(RectTransform));
                playerListObj.transform.SetParent(parent, false);
            }
            RectTransform pRect = playerListObj.GetComponent<RectTransform>();
            if (pRect == null) pRect = playerListObj.AddComponent<RectTransform>();
            pRect.anchorMin = new Vector2(1f, 0.5f); pRect.anchorMax = new Vector2(1f, 0.5f); pRect.pivot = new Vector2(1f, 0.5f);
            pRect.anchoredPosition = new Vector2(-60f, -25f);
            pRect.sizeDelta = new Vector2(320f, 480f);

            Sprite sprSlotCyan = Resources.Load<Sprite>("UI/spr_panel_slot_cyan");
            Sprite sprSlotOrange = Resources.Load<Sprite>("UI/spr_panel_slot_orange");
            Sprite sprSlotSlate = Resources.Load<Sprite>("UI/spr_panel_slot_slate");
            Sprite sprIconWifi = Resources.Load<Sprite>("UI/spr_icon_wifi");

            Sprite[] sprAvatars = new Sprite[] {
                Resources.Load<Sprite>("UI/spr_avatar_0"),
                Resources.Load<Sprite>("UI/spr_avatar_1"),
                Resources.Load<Sprite>("UI/spr_avatar_2"),
                Resources.Load<Sprite>("UI/spr_avatar_3")
            };
            Sprite[] slotBgs = new Sprite[] { sprSlotCyan, sprSlotOrange, sprSlotCyan, sprSlotSlate };
            string[] pNames = new string[] { "nawushoky", "namimana", "cutyy9881", "maromann" };

            float startSlotY = 175f;
            float stepSlotY = 115f;

            for (int i = 0; i < 4; i++)
            {
                Transform slotT = playerListObj.transform.Find($"PlayerSlot_{i}");
                if (slotT == null)
                {
                    CreatePlayerCard(playerListObj.transform, $"PlayerSlot_{i}", pNames[i], sprAvatars[i], sprIconWifi, slotBgs[i], new Vector2(0f, startSlotY - (i * stepSlotY)), new Vector2(310f, 96f));
                }
                else
                {
                    Image bg = slotT.GetComponent<Image>();
                    if (bg != null && slotBgs[i] != null) { bg.sprite = slotBgs[i]; bg.type = Image.Type.Sliced; }
                    Transform avT = slotT.Find("Avatar");
                    if (avT != null && sprAvatars[i] != null)
                    {
                        Image avImg = avT.GetComponent<Image>();
                        if (avImg != null) { avImg.sprite = sprAvatars[i]; avImg.color = Color.white; }
                    }
                    Transform wifiT = slotT.Find("WifiIcon");
                    if (wifiT != null && sprIconWifi != null)
                    {
                        Image wImg = wifiT.GetComponent<Image>();
                        if (wImg != null) { wImg.sprite = sprIconWifi; wImg.color = Color.white; }
                    }
                }
            }
        }

        private static void CreatePlayerCard(Transform parent, string name, string playerName, Sprite avatar, Sprite wifi, Sprite bgSpr, Vector2 pos, Vector2 size)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            Image bg = obj.AddComponent<Image>();
            if (bgSpr != null) { bg.sprite = bgSpr; bg.type = Image.Type.Sliced; }
            bg.color = Color.white;

            // Avatar
            if (avatar != null)
            {
                GameObject avObj = new GameObject("Avatar", typeof(RectTransform));
                avObj.transform.SetParent(obj.transform, false);
                RectTransform avRect = avObj.GetComponent<RectTransform>();
                avRect.anchorMin = new Vector2(0f, 0.5f); avRect.anchorMax = new Vector2(0f, 0.5f); avRect.pivot = new Vector2(0f, 0.5f);
                avRect.anchoredPosition = new Vector2(16f, 0f);
                avRect.sizeDelta = new Vector2(64f, 64f);
                Image avImg = avObj.AddComponent<Image>();
                avImg.sprite = avatar;
                avImg.preserveAspect = true;
            }

            CreateTMPText(obj.transform, "TxtName", playerName, new Vector2(10f, 0f), new Vector2(160f, 35f), 17, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);

            if (wifi != null)
            {
                GameObject wObj = new GameObject("WifiIcon", typeof(RectTransform));
                wObj.transform.SetParent(obj.transform, false);
                RectTransform wRect = wObj.GetComponent<RectTransform>();
                wRect.anchorMin = new Vector2(1f, 0.5f); wRect.anchorMax = new Vector2(1f, 0.5f); wRect.pivot = new Vector2(1f, 0.5f);
                wRect.anchoredPosition = new Vector2(-16f, 0f);
                wRect.sizeDelta = new Vector2(28f, 28f);
                Image wImg = wObj.AddComponent<Image>();
                wImg.sprite = wifi;
                wImg.preserveAspect = true;
            }
        }

        private static void CreateWidgetPill(Transform parent, string name, Sprite icon, string text, Vector2 pos, Color txtColor, Sprite bgSpr)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(130f, 44f);

            Image bg = obj.AddComponent<Image>();
            if (bgSpr != null) { bg.sprite = bgSpr; bg.type = Image.Type.Sliced; }
            bg.color = Color.white;

            if (icon != null)
            {
                GameObject iObj = new GameObject("Icon", typeof(RectTransform));
                iObj.transform.SetParent(obj.transform, false);
                RectTransform iRect = iObj.GetComponent<RectTransform>();
                iRect.anchorMin = new Vector2(0f, 0.5f); iRect.anchorMax = new Vector2(0f, 0.5f); iRect.pivot = new Vector2(0f, 0.5f);
                iRect.anchoredPosition = new Vector2(10f, 0f);
                iRect.sizeDelta = new Vector2(26f, 26f);
                Image iImg = iObj.AddComponent<Image>();
                iImg.sprite = icon;
                iImg.preserveAspect = true;
            }

            CreateTMPText(obj.transform, "Text", text, new Vector2(18f, 0f), new Vector2(90f, 35f), 15, txtColor, TextAlignmentOptions.Center, FontStyles.Bold);
        }

        private static void CreateIconBtn(Transform parent, string name, Sprite icon, Vector2 pos, Vector2 size, Sprite bgSpr)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            Image bg = obj.AddComponent<Image>();
            if (bgSpr != null) { bg.sprite = bgSpr; bg.type = Image.Type.Sliced; }
            else bg.color = Color.clear;

            obj.AddComponent<Button>();

            if (icon != null)
            {
                GameObject iObj = new GameObject("Icon", typeof(RectTransform));
                iObj.transform.SetParent(obj.transform, false);
                RectTransform iRect = iObj.GetComponent<RectTransform>();
                iRect.anchorMin = Vector2.zero; iRect.anchorMax = Vector2.one;
                iRect.sizeDelta = Vector2.zero;
                Image iImg = iObj.AddComponent<Image>();
                iImg.sprite = icon;
                iImg.preserveAspect = true;
            }
        }

        private static TextMeshProUGUI CreateTMPText(Transform parent, string name, string text, Vector2 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align, FontStyles style = FontStyles.Normal)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            return tmp;
        }
    }
}
