using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public partial class DatLobbySceneEnhancer
    {
        private void SetupCanvasScaler()
        {
            OUTBREAK.UI.UICanvasStandardizer.StandardizeAllCanvases();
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
