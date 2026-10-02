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

    }
}