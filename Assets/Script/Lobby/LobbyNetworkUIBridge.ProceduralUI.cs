using System;
using System.Collections;
using System.Collections.Generic;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace OUTBREAK.Lobby
{
    public partial class LobbyNetworkUIBridge
    {
        #region Ensure Structure Dynamically (Panel_RoomActions & Map Cards)

        public void EnsurePanelRoomActions()
        {
            Transform root = panelRoom != null ? panelRoom.transform : transform;
            Transform existing = root.Find("Panel_RoomActions") ?? transform.Find("Panel_RoomActions");
            if (existing != null)
            {
                panelRoomActions = existing.gameObject;
                RectTransform exRect = panelRoomActions.GetComponent<RectTransform>();
                if (exRect != null)
                {
                    exRect.anchoredPosition = new Vector2(60f, -95f);
                    exRect.sizeDelta = new Vector2(360f, 42f);
                }

                Image exBg = panelRoomActions.GetComponent<Image>();
                if (exBg != null)
                {
                    exBg.color = new Color(0.027f, 0.082f, 0.125f, 0.85f); // #071520
                }

                btnCreateRoomAction = panelRoomActions.transform.Find("Btn_CreateRoom")?.GetComponent<Button>();
                if (btnCreateRoomAction != null)
                {
                    RectTransform cbR = btnCreateRoomAction.GetComponent<RectTransform>();
                    if (cbR != null)
                    {
                        cbR.anchoredPosition = new Vector2(6f, 0f);
                        cbR.sizeDelta = new Vector2(105f, 30f);
                    }
                    Image cbI = btnCreateRoomAction.GetComponent<Image>();
                    if (cbI != null) cbI.color = new Color(0.12f, 0.72f, 0.48f, 0.95f); // Emerald Ready Green

                    btnCreateRoomAction.onClick.RemoveListener(OnCreateRoomClicked);
                    btnCreateRoomAction.onClick.AddListener(OnCreateRoomClicked);
                }

                Transform divT = panelRoomActions.transform.Find("Divider");
                if (divT != null)
                {
                    RectTransform divR = divT.GetComponent<RectTransform>();
                    if (divR != null)
                    {
                        divR.anchoredPosition = new Vector2(118f, 0f);
                        divR.sizeDelta = new Vector2(1.2f, 20f);
                    }
                    Image divI = divT.GetComponent<Image>();
                    if (divI != null) divI.color = new Color(0.0f, 0.90f, 1.0f, 0.35f);
                }

                inputJoinCode = panelRoomActions.transform.Find("Input_JoinCode")?.GetComponent<TMP_InputField>();
                if (inputJoinCode != null)
                {
                    RectTransform inR = inputJoinCode.GetComponent<RectTransform>();
                    if (inR != null)
                    {
                        inR.anchoredPosition = new Vector2(125f, 0f);
                        inR.sizeDelta = new Vector2(178f, 30f);
                    }
                    Image inI = inputJoinCode.GetComponent<Image>();
                    if (inI != null) inI.color = Color.clear; // Nền hoàn toàn trong suốt

                    if (inputJoinCode.placeholder is TextMeshProUGUI phT)
                    {
                        phT.text = "NHẬP MÃ...";
                        phT.fontSize = 11.5f;
                        phT.alignment = TextAlignmentOptions.Center;
                        phT.color = new Color(0.45f, 0.65f, 0.75f, 0.55f);
                    }
                    if (inputJoinCode.textComponent != null)
                    {
                        inputJoinCode.textComponent.fontSize = 13.5f;
                        inputJoinCode.textComponent.alignment = TextAlignmentOptions.Center;
                        inputJoinCode.textComponent.color = new Color(0f, 0.90f, 1f, 1f);
                    }
                }

                btnJoinRoomAction = panelRoomActions.transform.Find("Btn_JoinRoom")?.GetComponent<Button>();
                if (btnJoinRoomAction != null)
                {
                    RectTransform jbR = btnJoinRoomAction.GetComponent<RectTransform>();
                    if (jbR != null)
                    {
                        jbR.anchorMin = new Vector2(1f, 0.5f);
                        jbR.anchorMax = new Vector2(1f, 0.5f);
                        jbR.pivot = new Vector2(1f, 0.5f);
                        jbR.anchoredPosition = new Vector2(-6f, 0f);
                        jbR.sizeDelta = new Vector2(44f, 30f);
                    }
                    Image jbI = btnJoinRoomAction.GetComponent<Image>();
                    if (jbI != null) jbI.color = new Color(0.0f, 0.72f, 0.85f, 0.95f);

                    btnJoinRoomAction.onClick.RemoveListener(OnJoinRoomClicked);
                    btnJoinRoomAction.onClick.AddListener(OnJoinRoomClicked);
                }
                return;
            }

            // Tạo động Panel_RoomActions (Chuẩn phong cách Sci-Fi Glassmorphism 360x42)
            GameObject actionsObj = new GameObject("Panel_RoomActions", typeof(RectTransform));
            actionsObj.transform.SetParent(root, false);
            panelRoomActions = actionsObj;

            RectTransform rect = actionsObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(60f, -95f);
            rect.sizeDelta = new Vector2(360f, 42f);

            Image bg = actionsObj.AddComponent<Image>();
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.027f, 0.082f, 0.125f, 0.85f); // #071520 kính mờ

            // 1. Nút Tạo Phòng (Capsule, xanh ngọc neon / xanh lá cùng tone nút Bắt đầu trận)
            GameObject createBtnObj = new GameObject("Btn_CreateRoom", typeof(RectTransform));
            createBtnObj.transform.SetParent(actionsObj.transform, false);
            RectTransform cbRect = createBtnObj.GetComponent<RectTransform>();
            cbRect.anchorMin = new Vector2(0f, 0.5f);
            cbRect.anchorMax = new Vector2(0f, 0.5f);
            cbRect.pivot = new Vector2(0f, 0.5f);
            cbRect.anchoredPosition = new Vector2(6f, 0f);
            cbRect.sizeDelta = new Vector2(105f, 30f);

            Image cbImg = createBtnObj.AddComponent<Image>();
            cbImg.type = Image.Type.Sliced;
            cbImg.color = new Color(0.12f, 0.72f, 0.48f, 0.95f); // Emerald Ready Green

            btnCreateRoomAction = createBtnObj.AddComponent<Button>();
            btnCreateRoomAction.targetGraphic = cbImg;
            ColorBlock cbColors = btnCreateRoomAction.colors;
            cbColors.normalColor = Color.white;
            cbColors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cbColors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btnCreateRoomAction.colors = cbColors;
            createBtnObj.AddComponent<UIButtonHoverEffect>();

            GameObject cbTxtObj = new GameObject("Text", typeof(RectTransform));
            cbTxtObj.transform.SetParent(createBtnObj.transform, false);
            RectTransform cbtRect = cbTxtObj.GetComponent<RectTransform>();
            cbtRect.anchorMin = Vector2.zero;
            cbtRect.anchorMax = Vector2.one;
            cbtRect.offsetMin = Vector2.zero;
            cbtRect.offsetMax = Vector2.zero;
            TextMeshProUGUI cbTxt = cbTxtObj.AddComponent<TextMeshProUGUI>();
            cbTxt.text = "TẠO PHÒNG";
            cbTxt.fontSize = 12f;
            cbTxt.fontStyle = FontStyles.Bold;
            cbTxt.color = Color.white;
            cbTxt.alignment = TextAlignmentOptions.Center;
            cbTxt.textWrappingMode = TextWrappingModes.NoWrap;

            // 2. Vạch ngăn cách mỏng màu cyan mờ
            GameObject dividerObj = new GameObject("Divider", typeof(RectTransform));
            dividerObj.transform.SetParent(actionsObj.transform, false);
            RectTransform divRect = dividerObj.GetComponent<RectTransform>();
            divRect.anchorMin = new Vector2(0f, 0.5f);
            divRect.anchorMax = new Vector2(0f, 0.5f);
            divRect.pivot = new Vector2(0.5f, 0.5f);
            divRect.anchoredPosition = new Vector2(118f, 0f);
            divRect.sizeDelta = new Vector2(1.2f, 20f);
            Image divImg = dividerObj.AddComponent<Image>();
            divImg.color = new Color(0.0f, 0.90f, 1.0f, 0.35f);
            divImg.raycastTarget = false;

            // 3. Input Mã Phòng: Nền hoàn toàn trong suốt, chữ in hoa căn giữa, placeholder "NHẬP MÃ..."
            GameObject inputObj = new GameObject("Input_JoinCode", typeof(RectTransform));
            inputObj.transform.SetParent(actionsObj.transform, false);
            RectTransform inRect = inputObj.GetComponent<RectTransform>();
            inRect.anchorMin = new Vector2(0f, 0.5f);
            inRect.anchorMax = new Vector2(0f, 0.5f);
            inRect.pivot = new Vector2(0f, 0.5f);
            inRect.anchoredPosition = new Vector2(125f, 0f);
            inRect.sizeDelta = new Vector2(178f, 30f);

            Image inImg = inputObj.AddComponent<Image>();
            inImg.color = Color.clear; // Nền hoàn toàn trong suốt

            inputJoinCode = inputObj.AddComponent<TMP_InputField>();
            inputJoinCode.characterLimit = 8;
            inputJoinCode.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;

            // Placeholder Text
            GameObject phObj = new GameObject("Placeholder", typeof(RectTransform));
            phObj.transform.SetParent(inputObj.transform, false);
            RectTransform phRect = phObj.GetComponent<RectTransform>();
            phRect.anchorMin = Vector2.zero;
            phRect.anchorMax = Vector2.one;
            phRect.offsetMin = new Vector2(4f, 0f);
            phRect.offsetMax = new Vector2(-4f, 0f);
            TextMeshProUGUI phTxt = phObj.AddComponent<TextMeshProUGUI>();
            phTxt.text = "NHẬP MÃ...";
            phTxt.fontSize = 11.5f;
            phTxt.fontStyle = FontStyles.Italic;
            phTxt.color = new Color(0.45f, 0.65f, 0.75f, 0.55f);
            phTxt.alignment = TextAlignmentOptions.Center;
            inputJoinCode.placeholder = phTxt;

            // Text
            GameObject txtAreaObj = new GameObject("Text", typeof(RectTransform));
            txtAreaObj.transform.SetParent(inputObj.transform, false);
            RectTransform taRect = txtAreaObj.GetComponent<RectTransform>();
            taRect.anchorMin = Vector2.zero;
            taRect.anchorMax = Vector2.one;
            taRect.offsetMin = new Vector2(4f, 0f);
            taRect.offsetMax = new Vector2(-4f, 0f);
            TextMeshProUGUI inText = txtAreaObj.AddComponent<TextMeshProUGUI>();
            inText.fontSize = 13.5f;
            inText.fontStyle = FontStyles.Bold;
            inText.color = new Color(0f, 0.90f, 1f, 1f);
            inText.alignment = TextAlignmentOptions.Center;
            inputJoinCode.textComponent = inText;

            // 4. Nút Vào Phòng: Nút nhỏ bo góc phải có chữ "VÀO", màu neon đồng bộ
            GameObject joinBtnObj = new GameObject("Btn_JoinRoom", typeof(RectTransform));
            joinBtnObj.transform.SetParent(actionsObj.transform, false);
            RectTransform jbRect = joinBtnObj.GetComponent<RectTransform>();
            jbRect.anchorMin = new Vector2(1f, 0.5f);
            jbRect.anchorMax = new Vector2(1f, 0.5f);
            jbRect.pivot = new Vector2(1f, 0.5f);
            jbRect.anchoredPosition = new Vector2(-6f, 0f);
            jbRect.sizeDelta = new Vector2(44f, 30f);

            Image jbImg = joinBtnObj.AddComponent<Image>();
            jbImg.type = Image.Type.Sliced;
            jbImg.color = new Color(0.0f, 0.72f, 0.85f, 0.95f); // Cyan neon

            btnJoinRoomAction = joinBtnObj.AddComponent<Button>();
            btnJoinRoomAction.targetGraphic = jbImg;
            ColorBlock jbColors = btnJoinRoomAction.colors;
            jbColors.normalColor = Color.white;
            jbColors.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
            jbColors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btnJoinRoomAction.colors = jbColors;
            joinBtnObj.AddComponent<UIButtonHoverEffect>();

            GameObject jbTxtObj = new GameObject("Text", typeof(RectTransform));
            jbTxtObj.transform.SetParent(joinBtnObj.transform, false);
            RectTransform jbtRect = jbTxtObj.GetComponent<RectTransform>();
            jbtRect.anchorMin = Vector2.zero;
            jbtRect.anchorMax = Vector2.one;
            jbtRect.offsetMin = Vector2.zero;
            jbtRect.offsetMax = Vector2.zero;
            TextMeshProUGUI jbTxt = jbTxtObj.AddComponent<TextMeshProUGUI>();
            jbTxt.text = "VÀO";
            jbTxt.fontSize = 12f;
            jbTxt.fontStyle = FontStyles.Bold;
            jbTxt.color = Color.white;
            jbTxt.alignment = TextAlignmentOptions.Center;
            jbTxt.textWrappingMode = TextWrappingModes.NoWrap;

            // Wire Listeners
            btnCreateRoomAction.onClick.AddListener(OnCreateRoomClicked);
            btnJoinRoomAction.onClick.AddListener(OnJoinRoomClicked);
        }

        public void EnsureMapCardStructure(Button btn, string defaultBadgeText)
        {
            if (btn == null) return;
            btn.transition = Selectable.Transition.None;

            // Đảm bảo nền card giữ nguyên màu chuẩn, không bị ám cyan
            Image cardBg = btn.GetComponent<Image>();
            if (cardBg != null)
            {
                cardBg.color = Color.white;
            }

            // Dọn dẹp viền đặc cũ che mất ảnh thumbnail nếu có
            Transform oldBorder = btn.transform.Find("Selection_Border");
            if (oldBorder != null && oldBorder.Find("Edge_Top") == null)
            {
                Destroy(oldBorder.gameObject);
                oldBorder = null;
            }
            Transform oldHighlight = btn.transform.Find("Border_Highlight");
            if (oldHighlight != null && oldHighlight.Find("Edge_Top") == null)
            {
                Destroy(oldHighlight.gameObject);
                oldHighlight = null;
            }

            // Đảm bảo Image_Thumbnail không bao giờ bị đổi màu và gán sprite sạch
            Transform thumbT = btn.transform.Find("Image_Thumbnail");
            if (thumbT != null)
            {
                Image thumbImg = thumbT.GetComponent<Image>();
                if (thumbImg != null)
                {
                    thumbImg.color = Color.white;
                    if (btn == btnMapResearchLab || btn.name.Contains("ResearchLab"))
                    {
                        Sprite cleanSprite = Resources.Load<Sprite>("UI/Map1_Thumbnail_Clean") ?? Resources.Load<Sprite>("UI/spr_map1_thumb");
                        if (cleanSprite != null)
                        {
                            thumbImg.sprite = cleanSprite;
                        }
                    }
                }
            }

            // Đảm bảo Selection_Outline với 4 cạnh mỏng (ruột rỗng 100% trong suốt)
            Transform outlineT = btn.transform.Find("Selection_Outline");
            if (outlineT == null)
            {
                GameObject outlineObj = new GameObject("Selection_Outline", typeof(RectTransform));
                outlineObj.transform.SetParent(btn.transform, false);
                RectTransform outRect = outlineObj.GetComponent<RectTransform>();
                outRect.anchorMin = Vector2.zero;
                outRect.anchorMax = Vector2.one;
                outRect.offsetMin = Vector2.zero;
                outRect.offsetMax = Vector2.zero;

                Color outlineColor = new Color(0.0f, 0.96f, 1.0f, 1.0f); // Neon Cyan

                CreateCardEdgeLine(outlineObj.transform, "Edge_Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 3.5f), outlineColor);
                CreateCardEdgeLine(outlineObj.transform, "Edge_Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 3.5f), outlineColor);
                CreateCardEdgeLine(outlineObj.transform, "Edge_Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(3.5f, 0f), outlineColor);
                CreateCardEdgeLine(outlineObj.transform, "Edge_Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(3.5f, 0f), outlineColor);

                outlineT = outlineObj.transform;
            }

            // Đảm bảo Badge hiển thị
            Transform badgeT = btn.transform.Find("Badge");
            if (badgeT == null)
            {
                Transform legacyBadge = btn.transform.Find("Badge_Default") ?? btn.transform.Find("Badge_Selected");
                if (legacyBadge != null)
                {
                    legacyBadge.name = "Badge";
                    badgeT = legacyBadge;
                }
                else
                {
                    GameObject badgeObj = new GameObject("Badge", typeof(RectTransform));
                    badgeObj.transform.SetParent(btn.transform, false);
                    RectTransform bRect = badgeObj.GetComponent<RectTransform>();
                    bRect.anchorMin = new Vector2(1f, 1f);
                    bRect.anchorMax = new Vector2(1f, 1f);
                    bRect.pivot = new Vector2(1f, 1f);
                    bRect.anchoredPosition = new Vector2(-10f, -10f);
                    bRect.sizeDelta = new Vector2(96f, 24f);

                    Image bImg = badgeObj.AddComponent<Image>();
                    bImg.type = Image.Type.Sliced;
                    bImg.color = new Color(0.08f, 0.14f, 0.22f, 0.85f);
                    bImg.raycastTarget = false;

                    GameObject bTxtObj = new GameObject("Text", typeof(RectTransform));
                    bTxtObj.transform.SetParent(badgeObj.transform, false);
                    RectTransform btRect = bTxtObj.GetComponent<RectTransform>();
                    btRect.anchorMin = Vector2.zero;
                    btRect.anchorMax = Vector2.one;
                    btRect.offsetMin = Vector2.zero;
                    btRect.offsetMax = Vector2.zero;

                    TextMeshProUGUI btTxt = bTxtObj.AddComponent<TextMeshProUGUI>();
                    btTxt.text = defaultBadgeText;
                    btTxt.fontSize = 11;
                    btTxt.fontStyle = FontStyles.Bold;
                    btTxt.color = new Color(0.7f, 0.8f, 0.9f, 0.85f);
                    btTxt.alignment = TextAlignmentOptions.Center;
                    btTxt.textWrappingMode = TextWrappingModes.NoWrap;

                    badgeT = badgeObj.transform;
                }
            }
        }

        private static void CreateCardEdgeLine(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 size, Color color)
        {
            GameObject edge = new GameObject(name, typeof(RectTransform));
            edge.transform.SetParent(parent, false);
            RectTransform r = edge.GetComponent<RectTransform>();
            r.anchorMin = aMin;
            r.anchorMax = aMax;
            r.pivot = pivot;
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = size;
            Image img = edge.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private void ApplyMapCardState(Button btn, bool isSelected, string defaultBadgeText)
        {
            if (btn == null) return;
            btn.transition = Selectable.Transition.None;

            // 1. Viền sáng Selection_Outline (4 cạnh, ruột rỗng trong suốt)
            Transform outlineT = btn.transform.Find("Selection_Outline") ?? btn.transform.Find("Selection_Border");
            if (outlineT != null)
            {
                outlineT.gameObject.SetActive(isSelected);
            }

            // 2. Bảo vệ ảnh Thumbnail: Luôn giữ nguyên màu trắng, không đổi màu
            Transform thumbT = btn.transform.Find("Image_Thumbnail");
            if (thumbT != null)
            {
                Image thumbImg = thumbT.GetComponent<Image>();
                if (thumbImg != null)
                {
                    thumbImg.color = Color.white;
                }
            }

            // 3. Bảo vệ nền Card_Background: Luôn giữ Color.white để hiển thị sprite tối chuẩn
            Image mainImg = btn.GetComponent<Image>();
            if (mainImg != null)
            {
                mainImg.color = Color.white;
            }

            // 4. Badge: Cập nhật text và màu nền badge
            Transform badgeT = btn.transform.Find("Badge");
            if (badgeT != null)
            {
                TextMeshProUGUI txt = badgeT.GetComponentInChildren<TextMeshProUGUI>(true);
                if (txt != null)
                {
                    txt.text = isSelected ? "ĐÃ CHỌN" : defaultBadgeText;
                    txt.color = isSelected ? Color.white : new Color(0.7f, 0.8f, 0.9f, 0.85f);
                }

                Image bImg = badgeT.GetComponent<Image>();
                if (bImg != null)
                {
                    bImg.color = isSelected ? new Color(0.0f, 0.75f, 0.85f, 0.95f) : new Color(0.08f, 0.14f, 0.22f, 0.85f);
                }
            }

            // Hỗ trợ cả cấu trúc 2 badge riêng biệt nếu có trong scene
            Transform badgeSelT = btn.transform.Find("Badge_Selected");
            if (badgeSelT != null) badgeSelT.gameObject.SetActive(isSelected);
            Transform badgeDefT = btn.transform.Find("Badge_Default");
            if (badgeDefT != null) badgeDefT.gameObject.SetActive(!isSelected);
        }

        #endregion

        #region Ensure Structure Dynamically (Panel_PlayerList & Full Roster)

        public void EnsurePanelPlayerListStructure()
        {
            Transform root = panelRoom != null ? panelRoom.transform : transform;
            Transform plTransform = root.Find("Panel_PlayerList") ?? transform.Find("Panel_PlayerList");
            if (plTransform == null)
            {
                Transform[] allChildren = root.GetComponentsInChildren<Transform>(true);
                foreach (var c in allChildren)
                {
                    if (c.name == "Panel_PlayerList")
                    {
                        plTransform = c;
                        break;
                    }
                }
            }

            if (plTransform == null)
            {
                GameObject plObj = new GameObject("Panel_PlayerList", typeof(RectTransform));
                plObj.transform.SetParent(root, false);
                plTransform = plObj.transform;
            }

            RectTransform plRect = plTransform.GetComponent<RectTransform>();
            if (plRect != null)
            {
                plRect.anchorMin = new Vector2(1f, 0.5f);
                plRect.anchorMax = new Vector2(1f, 0.5f);
                plRect.pivot = new Vector2(1f, 0.5f);
                plRect.anchoredPosition = new Vector2(-50f, 0f);
                plRect.sizeDelta = new Vector2(380f, 460f);
            }

            // Gỡ bỏ VerticalLayoutGroup hoặc ContentSizeFitter trực tiếp trên Panel_PlayerList nếu có từ scene cũ
            VerticalLayoutGroup oldVLG = plTransform.GetComponent<VerticalLayoutGroup>();
            if (oldVLG != null) Destroy(oldVLG);
            ContentSizeFitter oldCSF = plTransform.GetComponent<ContentSizeFitter>();
            if (oldCSF != null) Destroy(oldCSF);

            TMP_FontAsset commonFont = txtReady != null ? txtReady.font : null;

            // 1. Header_PlayerList (Chiều cao 54px)
            Transform headerT = plTransform.Find("Header_PlayerList");
            if (headerT == null)
            {
                GameObject hObj = new GameObject("Header_PlayerList", typeof(RectTransform));
                hObj.transform.SetParent(plTransform, false);
                headerT = hObj.transform;
            }
            RectTransform hRT = headerT.GetComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0f, 1f);
            hRT.anchorMax = new Vector2(1f, 1f);
            hRT.pivot = new Vector2(0.5f, 1f);
            hRT.anchoredPosition = Vector2.zero;
            hRT.sizeDelta = new Vector2(0f, 54f);

            // Title "DANH SÁCH PHÒNG ({activeCount})"
            Transform titleT = headerT.Find("Txt_HeaderTitle");
            if (titleT == null)
            {
                GameObject tObj = new GameObject("Txt_HeaderTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
                tObj.transform.SetParent(headerT, false);
                titleT = tObj.transform;
            }
            txtPlayerListHeader = titleT.GetComponent<TextMeshProUGUI>();
            if (commonFont != null) txtPlayerListHeader.font = commonFont;
            txtPlayerListHeader.text = "DANH SÁCH PHÒNG (0)";
            txtPlayerListHeader.fontSize = 16f;
            txtPlayerListHeader.fontStyle = FontStyles.Bold;
            txtPlayerListHeader.color = Color.white;
            txtPlayerListHeader.alignment = TextAlignmentOptions.Left;
            txtPlayerListHeader.raycastTarget = false;
            RectTransform tRT = txtPlayerListHeader.rectTransform;
            tRT.anchorMin = new Vector2(0f, 0.5f);
            tRT.anchorMax = new Vector2(1f, 0.5f);
            tRT.pivot = new Vector2(0f, 0.5f);
            tRT.anchoredPosition = new Vector2(8f, 10f);
            tRT.sizeDelta = new Vector2(-60f, 24f);

            // Subtitle "(Tối thiểu 4 người để bắt đầu)"
            Transform subT = headerT.Find("Txt_HeaderSubtitle");
            if (subT == null)
            {
                GameObject sObj = new GameObject("Txt_HeaderSubtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
                sObj.transform.SetParent(headerT, false);
                subT = sObj.transform;
            }
            txtPlayerListSubtitle = subT.GetComponent<TextMeshProUGUI>();
            if (commonFont != null) txtPlayerListSubtitle.font = commonFont;
            txtPlayerListSubtitle.text = "(Tối thiểu 4 người để bắt đầu)";
            txtPlayerListSubtitle.fontSize = 11.5f;
            txtPlayerListSubtitle.fontStyle = FontStyles.Normal;
            txtPlayerListSubtitle.color = new Color(0.55f, 0.75f, 0.9f, 0.85f);
            txtPlayerListSubtitle.alignment = TextAlignmentOptions.Left;
            txtPlayerListSubtitle.raycastTarget = false;
            RectTransform sRT = txtPlayerListSubtitle.rectTransform;
            sRT.anchorMin = new Vector2(0f, 0.5f);
            sRT.anchorMax = new Vector2(1f, 0.5f);
            sRT.pivot = new Vector2(0f, 0.5f);
            sRT.anchoredPosition = new Vector2(8f, -12f);
            sRT.sizeDelta = new Vector2(-60f, 18f);

            // Btn_ExpandRoster (Mở Modal chi tiết)
            Transform btnExpT = headerT.Find("Btn_ExpandRoster");
            if (btnExpT == null)
            {
                GameObject expObj = new GameObject("Btn_ExpandRoster", typeof(RectTransform), typeof(Image), typeof(Button));
                expObj.transform.SetParent(headerT, false);
                btnExpT = expObj.transform;
            }

            // Xóa Text icon cũ nếu có để tránh cảnh báo missing glyph font chữ
            Transform oldIconTxt = btnExpT.Find("Icon");
            if (oldIconTxt != null)
            {
                if (Application.isPlaying) Destroy(oldIconTxt.gameObject);
                else DestroyImmediate(oldIconTxt.gameObject);
            }

            Transform expIconT = btnExpT.Find("Icon_Expand");
            if (expIconT == null)
            {
                GameObject expIconObj = new GameObject("Icon_Expand", typeof(RectTransform), typeof(Image));
                expIconObj.transform.SetParent(btnExpT, false);
                expIconT = expIconObj.transform;
            }
            Image expIconImg = expIconT.GetComponent<Image>();
            expIconImg.sprite = LobbyPlayerRosterModal.GetOrCreateExpandIconSprite();
            expIconImg.color = new Color(0f, 0.96f, 1f, 0.95f);
            expIconImg.raycastTarget = false;
            RectTransform eitRT = expIconT.GetComponent<RectTransform>();
            eitRT.anchorMin = Vector2.zero; eitRT.anchorMax = Vector2.one;
            eitRT.offsetMin = new Vector2(8f, 8f); eitRT.offsetMax = new Vector2(-8f, -8f);
            btnExpandRoster = btnExpT.GetComponent<Button>();
            RectTransform expRT = btnExpandRoster.GetComponent<RectTransform>();
            expRT.anchorMin = new Vector2(1f, 0.5f);
            expRT.anchorMax = new Vector2(1f, 0.5f);
            expRT.pivot = new Vector2(1f, 0.5f);
            expRT.anchoredPosition = new Vector2(-6f, 0f);
            expRT.sizeDelta = new Vector2(34f, 34f);

            Image expImg = btnExpandRoster.GetComponent<Image>();
            expImg.sprite = LobbyPlayerRosterModal.CreateRoundedSprite(32, 8,
                new Color(0.06f, 0.14f, 0.22f, 0.9f),
                new Color(0f, 0.96f, 1f, 0.4f),
                1.2f);
            expImg.type = Image.Type.Sliced;
            expImg.color = Color.white;

            btnExpandRoster.onClick.RemoveAllListeners();
            btnExpandRoster.onClick.AddListener(() =>
            {
                if (rosterModal != null) rosterModal.Open();
            });

            // 2. Scroll_PlayerList (Dọc, Chiều rộng 360, Chiều cao 380)
            Transform scrollT = plTransform.Find("Scroll_PlayerList");
            if (scrollT == null)
            {
                GameObject sObj = new GameObject("Scroll_PlayerList", typeof(RectTransform), typeof(ScrollRect));
                sObj.transform.SetParent(plTransform, false);
                scrollT = sObj.transform;
            }
            scrollPlayerList = scrollT.GetComponent<ScrollRect>();
            RectTransform scrRT = scrollPlayerList.GetComponent<RectTransform>();
            scrRT.anchorMin = new Vector2(0f, 0f);
            scrRT.anchorMax = new Vector2(1f, 1f);
            scrRT.pivot = new Vector2(0.5f, 0.5f);
            scrRT.offsetMin = new Vector2(0f, 10f);
            scrRT.offsetMax = new Vector2(0f, -60f);

            Transform vpT = scrollT.Find("Viewport");
            if (vpT == null)
            {
                GameObject vpObj = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
                vpObj.transform.SetParent(scrollT, false);
                vpT = vpObj.transform;
            }
            RectTransform vpRT = vpT.GetComponent<RectTransform>();
            vpRT.anchorMin = Vector2.zero;
            vpRT.anchorMax = Vector2.one;
            vpRT.offsetMin = Vector2.zero;
            vpRT.offsetMax = Vector2.zero;

            Transform cT = vpT.Find("Content");
            if (cT == null)
            {
                GameObject cObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                cObj.transform.SetParent(vpT, false);
                cT = cObj.transform;
            }
            playerListContent = cT.GetComponent<RectTransform>();
            playerListContent.anchorMin = new Vector2(0f, 1f);
            playerListContent.anchorMax = new Vector2(1f, 1f);
            playerListContent.pivot = new Vector2(0.5f, 1f);
            playerListContent.anchoredPosition = Vector2.zero;
            playerListContent.sizeDelta = new Vector2(0f, 0f);

            VerticalLayoutGroup vlg = playerListContent.GetComponent<VerticalLayoutGroup>();
            if (vlg == null) vlg = playerListContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.spacing = 8f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = playerListContent.GetComponent<ContentSizeFitter>();
            if (csf == null) csf = playerListContent.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            scrollPlayerList.viewport = vpRT;
            scrollPlayerList.content = playerListContent;
            scrollPlayerList.horizontal = false;
            scrollPlayerList.vertical = true;
            scrollPlayerList.movementType = ScrollRect.MovementType.Clamped;

            // Di dời các slot cũ vào Content nếu có
            List<Transform> oldSlots = new List<Transform>();
            for (int i = 0; i < plTransform.childCount; i++)
            {
                Transform child = plTransform.GetChild(i);
                if (child != headerT && child != scrollT)
                {
                    oldSlots.Add(child);
                }
            }
            foreach (var s in oldSlots)
            {
                s.SetParent(playerListContent, false);
            }

            // Gán LayoutElement cho từng slot bên trong Content
            for (int i = 0; i < playerListContent.childCount; i++)
            {
                Transform slotT = playerListContent.GetChild(i);
                LayoutElement le = slotT.GetComponent<LayoutElement>();
                if (le == null) le = slotT.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 78f;
                le.preferredHeight = 78f;
                le.flexibleHeight = 0f;
                le.minWidth = 340f;
                le.preferredWidth = 360f;
            }

            // 3. Modal Roster (Modal_FullPlayerRoster)
            if (rosterModal == null)
            {
                Transform mObj = transform.Find("Modal_FullPlayerRoster");
                if (mObj == null && transform.parent != null)
                    mObj = transform.parent.Find("Modal_FullPlayerRoster");

                if (mObj == null)
                {
                    GameObject newModalObj = new GameObject("Modal_FullPlayerRoster", typeof(RectTransform));
                    newModalObj.transform.SetParent(transform, false);
                    rosterModal = newModalObj.AddComponent<LobbyPlayerRosterModal>();
                }
                else
                {
                    rosterModal = mObj.GetComponent<LobbyPlayerRosterModal>() ?? mObj.gameObject.AddComponent<LobbyPlayerRosterModal>();
                }
            }

            if (rosterModal != null)
            {
                rosterModal.OnKickRequested = HandleKickPlayer;
            }

            EnsureToastStructure();
        }

        private PlayerSlotUI CreateDynamicPlayerSlot(Transform parent, int index)
        {
            GameObject slotObj = new GameObject($"Slot_{index}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            slotObj.transform.SetParent(parent, false);

            RectTransform slotRT = slotObj.GetComponent<RectTransform>();
            slotRT.sizeDelta = new Vector2(360f, 78f);

            LayoutElement le = slotObj.GetComponent<LayoutElement>();
            le.minHeight = 78f;
            le.preferredHeight = 78f;
            le.flexibleHeight = 0f;
            le.minWidth = 340f;
            le.preferredWidth = 360f;

            Image slotBg = slotObj.GetComponent<Image>();
            slotBg.sprite = LobbyPlayerRosterModal.CreateRoundedSprite(48, 12,
                new Color(0.027f, 0.082f, 0.125f, 0.85f),
                new Color(0f, 0.96f, 1f, 0.25f),
                1.2f);
            slotBg.type = Image.Type.Sliced;
            slotBg.color = Color.white;

            TMP_FontAsset font = txtReady != null ? txtReady.font : null;

            // Avatar Tròn
            GameObject avObj = new GameObject("Avatar", typeof(RectTransform), typeof(Image));
            avObj.transform.SetParent(slotObj.transform, false);
            RectTransform avRT = avObj.GetComponent<RectTransform>();
            avRT.anchorMin = new Vector2(0f, 0.5f);
            avRT.anchorMax = new Vector2(0f, 0.5f);
            avRT.pivot = new Vector2(0f, 0.5f);
            avRT.anchoredPosition = new Vector2(16f, 0f);
            avRT.sizeDelta = new Vector2(50f, 50f);
            Image avImg = avObj.GetComponent<Image>();
            avImg.sprite = LobbyPlayerRosterModal.GetOrCreateCircleSprite(48);
            avImg.color = Color.white;

            GameObject plusObj = new GameObject("Txt_Plus", typeof(RectTransform), typeof(TextMeshProUGUI));
            plusObj.transform.SetParent(avObj.transform, false);
            TextMeshProUGUI plusTxt = plusObj.GetComponent<TextMeshProUGUI>();
            if (font != null) plusTxt.font = font;
            plusTxt.text = "+";
            plusTxt.fontSize = 26f;
            plusTxt.fontStyle = FontStyles.Bold;
            plusTxt.color = new Color(0.4f, 0.6f, 0.75f, 0.6f);
            plusTxt.alignment = TextAlignmentOptions.Center;
            plusTxt.raycastTarget = false;
            RectTransform plusRT = plusTxt.rectTransform;
            plusRT.anchorMin = Vector2.zero; plusRT.anchorMax = Vector2.one;
            plusRT.offsetMin = Vector2.zero; plusRT.offsetMax = Vector2.zero;
            plusObj.SetActive(false);

            // Name
            GameObject nameObj = new GameObject("Txt_PlayerName", typeof(RectTransform), typeof(TextMeshProUGUI));
            nameObj.transform.SetParent(slotObj.transform, false);
            TextMeshProUGUI nameTxt = nameObj.GetComponent<TextMeshProUGUI>();
            if (font != null) nameTxt.font = font;
            nameTxt.text = "Player Name";
            nameTxt.fontSize = 15f;
            nameTxt.fontStyle = FontStyles.Bold;
            nameTxt.color = Color.white;
            nameTxt.alignment = TextAlignmentOptions.Left;
            nameTxt.textWrappingMode = TextWrappingModes.NoWrap;
            nameTxt.overflowMode = TextOverflowModes.Ellipsis;
            nameTxt.raycastTarget = false;
            RectTransform nameRT = nameTxt.rectTransform;
            nameRT.anchorMin = new Vector2(0f, 0.5f);
            nameRT.anchorMax = new Vector2(1f, 0.5f);
            nameRT.pivot = new Vector2(0f, 0.5f);
            nameRT.anchoredPosition = new Vector2(80f, 12f);
            nameRT.sizeDelta = new Vector2(-180f, 24f);

            // Status
            GameObject stObj = new GameObject("Txt_Status", typeof(RectTransform), typeof(TextMeshProUGUI));
            stObj.transform.SetParent(slotObj.transform, false);
            TextMeshProUGUI stTxt = stObj.GetComponent<TextMeshProUGUI>();
            if (font != null) stTxt.font = font;
            stTxt.text = "ĐANG CHUẨN BỊ";
            stTxt.fontSize = 12f;
            stTxt.fontStyle = FontStyles.Bold;
            stTxt.color = new Color(0f, 1f, 0.533f);
            stTxt.alignment = TextAlignmentOptions.Left;
            stTxt.raycastTarget = false;
            RectTransform stRT = stTxt.rectTransform;
            stRT.anchorMin = new Vector2(0f, 0.5f);
            stRT.anchorMax = new Vector2(1f, 0.5f);
            stRT.pivot = new Vector2(0f, 0.5f);
            stRT.anchoredPosition = new Vector2(80f, -12f);
            stRT.sizeDelta = new Vector2(-180f, 20f);

            // Ping Icon
            GameObject pingObj = new GameObject("Image_Ping", typeof(RectTransform), typeof(Image));
            pingObj.transform.SetParent(slotObj.transform, false);
            RectTransform pRT = pingObj.GetComponent<RectTransform>();
            pRT.anchorMin = new Vector2(1f, 0.5f);
            pRT.anchorMax = new Vector2(1f, 0.5f);
            pRT.pivot = new Vector2(1f, 0.5f);
            pRT.anchoredPosition = new Vector2(-16f, -12f);
            pRT.sizeDelta = new Vector2(20f, 20f);
            Image pImg = pingObj.GetComponent<Image>();
            pImg.color = new Color(0f, 1f, 0.533f, 0.95f);
            pImg.raycastTarget = false;

            // Host Badge
            GameObject hbObj = new GameObject("Badge_Host", typeof(RectTransform), typeof(Image));
            hbObj.transform.SetParent(slotObj.transform, false);
            RectTransform hbRT = hbObj.GetComponent<RectTransform>();
            hbRT.anchorMin = new Vector2(1f, 0.5f);
            hbRT.anchorMax = new Vector2(1f, 0.5f);
            hbRT.pivot = new Vector2(1f, 0.5f);
            hbRT.anchoredPosition = new Vector2(-14f, 13f);
            hbRT.sizeDelta = new Vector2(76f, 18f);

            Image hbImg = hbObj.GetComponent<Image>();
            hbImg.sprite = LobbyPlayerRosterModal.CreateRoundedSprite(32, 8,
                new Color(0.9f, 0.55f, 0.05f, 0.85f),
                new Color(1f, 0.85f, 0.3f, 1f),
                1f);
            hbImg.type = Image.Type.Sliced;

            GameObject hbTxtGO = new GameObject("Txt_Host", typeof(RectTransform), typeof(TextMeshProUGUI));
            hbTxtGO.transform.SetParent(hbObj.transform, false);
            TextMeshProUGUI hbTxt = hbTxtGO.GetComponent<TextMeshProUGUI>();
            if (font != null) hbTxt.font = font;
            hbTxt.text = "CHỦ PHÒNG";
            hbTxt.fontSize = 9.5f;
            hbTxt.fontStyle = FontStyles.Bold;
            hbTxt.color = Color.white;
            hbTxt.alignment = TextAlignmentOptions.Center;
            hbTxt.raycastTarget = false;
            RectTransform hbtRT = hbTxt.rectTransform;
            hbtRT.anchorMin = Vector2.zero; hbtRT.anchorMax = Vector2.one;
            hbtRT.offsetMin = Vector2.zero; hbtRT.offsetMax = Vector2.zero;
            hbObj.SetActive(false);

            PlayerSlotUI slot = new PlayerSlotUI
            {
                rootSlot = slotObj,
                txtPlayerName = nameTxt,
                txtStatus = stTxt,
                imgAvatar = avImg,
                imgPing = pImg,
                badgeHost = hbObj
            };
            return slot;
        }

        private void EnsureToastStructure()
        {
            if (toastPanel != null && txtToastMessage != null) return;

            Transform existingToast = transform.Find("Toast_Notification");
            if (existingToast != null)
            {
                toastPanel = existingToast.gameObject;
                txtToastMessage = toastPanel.GetComponentInChildren<TextMeshProUGUI>(true);
                return;
            }

            GameObject toastObj = new GameObject("Toast_Notification", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            toastObj.transform.SetParent(transform, false);

            RectTransform rt = toastObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -70f);
            rt.sizeDelta = new Vector2(460f, 44f);

            Image bg = toastObj.GetComponent<Image>();
            bg.sprite = LobbyPlayerRosterModal.CreateRoundedSprite(32, 10,
                new Color(0.043f, 0.09f, 0.14f, 0.95f),
                new Color(0f, 0.96f, 1f, 0.5f),
                1.5f);
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;

            CanvasGroup cg = toastObj.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;

            GameObject txtObj = new GameObject("Txt_ToastMessage", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(toastObj.transform, false);

            TextMeshProUGUI tm = txtObj.GetComponent<TextMeshProUGUI>();
            if (txtReady != null) tm.font = txtReady.font;
            tm.text = "";
            tm.fontSize = 13.5f;
            tm.fontStyle = FontStyles.Bold;
            tm.color = new Color(1f, 0.85f, 0.4f, 1f);
            tm.alignment = TextAlignmentOptions.Center;
            tm.textWrappingMode = TextWrappingModes.NoWrap;

            RectTransform txtRT = tm.rectTransform;
            txtRT.anchorMin = Vector2.zero;
            txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = new Vector2(16f, 0f);
            txtRT.offsetMax = new Vector2(-16f, 0f);

            toastPanel = toastObj;
            txtToastMessage = tm;
            toastPanel.SetActive(false);
        }

        public void ShowToast(string message, Color? textColor = null)
        {
            EnsureToastStructure();
            if (toastPanel == null || txtToastMessage == null) return;

            if (activeToastCoroutine != null)
            {
                StopCoroutine(activeToastCoroutine);
                activeToastCoroutine = null;
            }

            activeToastCoroutine = StartCoroutine(AnimateToastRoutine(message, textColor ?? new Color(1f, 0.85f, 0.35f, 1f)));
        }

        private IEnumerator AnimateToastRoutine(string msg, Color textColor)
        {
            toastPanel.SetActive(true);
            CanvasGroup cg = toastPanel.GetComponent<CanvasGroup>();
            RectTransform rt = toastPanel.GetComponent<RectTransform>();

            txtToastMessage.text = msg;
            txtToastMessage.color = textColor;

            float elapsed = 0f;
            float inDuration = 0.2f;
            Vector2 startPos = new Vector2(0f, -50f);
            Vector2 endPos = new Vector2(0f, -75f);

            while (elapsed < inDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / inDuration);
                if (cg != null) cg.alpha = Mathf.SmoothStep(0f, 1f, t);
                if (rt != null) rt.anchoredPosition = Vector2.Lerp(startPos, endPos, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }

            if (cg != null) cg.alpha = 1f;
            if (rt != null) rt.anchoredPosition = endPos;

            yield return new WaitForSecondsRealtime(2.5f);

            elapsed = 0f;
            float outDuration = 0.25f;
            while (elapsed < outDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / outDuration);
                if (cg != null) cg.alpha = Mathf.SmoothStep(1f, 0f, t);
                if (rt != null) rt.anchoredPosition = Vector2.Lerp(endPos, startPos, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }

            if (cg != null) cg.alpha = 0f;
            toastPanel.SetActive(false);
            activeToastCoroutine = null;
        }

        public void HandleKickPlayer(PlayerRef targetPlayer)
        {
            if (!IsHost)
            {
                ShowToast("Chỉ Host mới có quyền Kick người chơi!");
                return;
            }

            NetworkRunner runner = (networkManager != null) ? networkManager.runner : registeredRunner;
            if (runner != null && runner.IsRunning && runner.IsServer)
            {
                if (targetPlayer == runner.LocalPlayer)
                {
                    ShowToast("Bạn không thể tự kick chính mình!");
                    return;
                }

                Debug.Log($"<color=#FF5555>[LobbyUIBridge] Host đang kick người chơi {targetPlayer.PlayerId}...</color>");
                try
                {
                    runner.Disconnect(targetPlayer);
                    ShowToast($"Đã kick người chơi #{targetPlayer.PlayerId} ra khỏi phòng!");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[LobbyUIBridge] Lỗi khi kick người chơi: {ex.Message}");
                }

                RefreshPlayerListUI();
            }
            else
            {
                ShowToast("Runner không khả dụng để Kick!");
            }
        }

        #endregion
    }
}