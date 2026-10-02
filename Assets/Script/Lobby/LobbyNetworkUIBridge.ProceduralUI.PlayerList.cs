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