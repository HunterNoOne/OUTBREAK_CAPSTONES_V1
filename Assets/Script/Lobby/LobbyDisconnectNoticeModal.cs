using System;
using OUTBREAK.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Simple Sci-Fi modal popup displayed in Lobby when returning from a match or room
    /// due to a Host disconnect / failed Host Migration.
    /// </summary>
    public class LobbyDisconnectNoticeModal : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private TextMeshProUGUI txtTitle;
        [SerializeField] private TextMeshProUGUI txtMessage;
        [SerializeField] private Button btnOk;

        public bool IsOpen => rootPanel != null && rootPanel.activeSelf;

        private Action _onClosed;

        public static LobbyDisconnectNoticeModal GetOrCreate(Transform parentCanvas = null)
        {
            var existing = FindFirstObjectByType<LobbyDisconnectNoticeModal>(FindObjectsInactive.Include);
            if (existing != null) return existing;

            // Load Prefab from Resources/UI/LobbyDisconnectNoticeModal if present (editable in Unity Editor)
            var prefab = Resources.Load<LobbyDisconnectNoticeModal>("UI/LobbyDisconnectNoticeModal");
            if (prefab != null)
            {
                var inst = Instantiate(prefab);
                inst.name = "LobbyDisconnectNoticeModal";
                return inst;
            }

            Canvas canvas = null;
            if (parentCanvas != null)
                canvas = parentCanvas.GetComponentInParent<Canvas>();

            GameObject modalHost = new GameObject("LobbyDisconnectNoticeModal");
            if (canvas != null)
            {
                modalHost.transform.SetParent(canvas.transform, false);
            }
            else
            {
                var overlayCanvas = modalHost.AddComponent<Canvas>();
                overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                overlayCanvas.sortingOrder = 1000;
                var scaler = modalHost.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                modalHost.AddComponent<GraphicRaycaster>();
            }

            var modal = modalHost.AddComponent<LobbyDisconnectNoticeModal>();
            modal.BuildDefaultUI();
            return modal;
        }

        private void Awake()
        {
            if (rootPanel == null)
                BuildDefaultUI();

            if (btnOk != null)
            {
                btnOk.onClick.RemoveListener(Close);
                btnOk.onClick.AddListener(Close);
            }

            if (rootPanel != null)
                rootPanel.SetActive(false);
        }

        public void Show(string title, string message, Action onClosed = null)
        {
            if (rootPanel == null)
                BuildDefaultUI();

            _onClosed = onClosed;

            if (txtTitle != null)
            {
                bool isVi = string.IsNullOrEmpty(title) || title.Contains("MẤT KẾT NỐI") || title.Contains("THÔNG BÁO");
                txtTitle.text = isVi ? "HOST DISCONNECTED" : title;
            }

            if (txtMessage != null)
            {
                bool isVi = string.IsNullOrEmpty(message) || message.Contains("Host đã ngắt kết nối");
                txtMessage.text = isVi
                    ? "The host disconnected during the match.\nYou have been returned to the Lobby."
                    : message;
            }

            gameObject.SetActive(true);
            if (rootPanel != null)
                rootPanel.SetActive(true);

            transform.SetAsLastSibling();

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Close()
        {
            if (rootPanel != null)
                rootPanel.SetActive(false);

            var cb = _onClosed;
            _onClosed = null;
            cb?.Invoke();
        }

        private void BuildDefaultUI()
        {
            var theme = OutbreakUITheme.Load();

            // Fullscreen dim overlay
            var overlayObj = new GameObject("DisconnectNoticeOverlay", typeof(RectTransform), typeof(Image));
            overlayObj.transform.SetParent(transform, false);
            var overlayRect = overlayObj.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            var overlayImg = overlayObj.GetComponent<Image>();
            overlayImg.color = new Color(0.08f, 0.09f, 0.10f, 0.78f);
            overlayImg.raycastTarget = true;
            rootPanel = overlayObj;

            // Center card (UI_Kit panel.png)
            var cardObj = new GameObject("Card", typeof(RectTransform), typeof(Image));
            cardObj.transform.SetParent(overlayObj.transform, false);
            var cardRect = cardObj.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(560f, 290f);
            var cardImg = cardObj.GetComponent<Image>();
            if (theme != null && theme.panel != null)
            {
                cardImg.sprite = theme.panel;
                cardImg.type = Image.Type.Sliced;
                cardImg.color = Color.white;
            }
            else
            {
                cardImg.color = new Color32(0x2E, 0x33, 0x38, 0xFF);
            }

            // Title
            var titleObj = new GameObject("TxtTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(cardObj.transform, false);
            var titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -28f);
            titleRect.sizeDelta = new Vector2(-48f, 44f);
            txtTitle = titleObj.GetComponent<TextMeshProUGUI>();
            if (theme != null && theme.fontHeading != null) txtTitle.font = theme.fontHeading;
            txtTitle.fontSize = 28f;
            txtTitle.fontStyle = FontStyles.Bold;
            txtTitle.alignment = TextAlignmentOptions.Center;
            txtTitle.color = theme != null ? theme.colorDanger : new Color32(0xB8, 0x3A, 0x2E, 0xFF);

            // Message
            var msgObj = new GameObject("TxtMessage", typeof(RectTransform), typeof(TextMeshProUGUI));
            msgObj.transform.SetParent(cardObj.transform, false);
            var msgRect = msgObj.GetComponent<RectTransform>();
            msgRect.anchorMin = new Vector2(0f, 0.5f);
            msgRect.anchorMax = new Vector2(1f, 0.5f);
            msgRect.pivot = new Vector2(0.5f, 0.5f);
            msgRect.anchoredPosition = new Vector2(0f, 6f);
            msgRect.sizeDelta = new Vector2(-64f, 105f);
            txtMessage = msgObj.GetComponent<TextMeshProUGUI>();
            if (theme != null && theme.fontBody != null) txtMessage.font = theme.fontBody;
            txtMessage.fontSize = 20f;
            txtMessage.alignment = TextAlignmentOptions.Center;
            txtMessage.color = theme != null ? theme.colorText : new Color32(0xE8, 0xE4, 0xD8, 0xFF);
            txtMessage.textWrappingMode = TextWrappingModes.Normal;

            // OK Button (UI_Kit btn_primary)
            var btnObj = new GameObject("BtnOK", typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(cardObj.transform, false);
            var btnRect = btnObj.GetComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(0.5f, 0f);
            btnRect.anchorMax = new Vector2(0.5f, 0f);
            btnRect.pivot = new Vector2(0.5f, 0f);
            btnRect.anchoredPosition = new Vector2(0f, 28f);
            btnRect.sizeDelta = new Vector2(190f, 50f);
            var btnImg = btnObj.GetComponent<Image>();
            btnOk = btnObj.GetComponent<Button>();
            if (theme != null && theme.btnPrimary != null)
            {
                theme.ApplyPrimaryButton(btnOk, btnImg);
            }
            else
            {
                btnImg.color = new Color32(0xE0, 0xA8, 0x2E, 0xFF);
                btnOk.targetGraphic = btnImg;
            }
            btnOk.onClick.AddListener(Close);

            var btnTxtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            btnTxtObj.transform.SetParent(btnObj.transform, false);
            var btnTxtRect = btnTxtObj.GetComponent<RectTransform>();
            btnTxtRect.anchorMin = Vector2.zero;
            btnTxtRect.anchorMax = Vector2.one;
            btnTxtRect.offsetMin = new Vector2(0f, 2f);
            btnTxtRect.offsetMax = Vector2.zero;
            var btnTxt = btnTxtObj.GetComponent<TextMeshProUGUI>();
            if (theme != null && theme.fontHeading != null) btnTxt.font = theme.fontHeading;
            btnTxt.color = theme != null ? theme.colorTextDark : new Color32(0x18, 0x1B, 0x1E, 0xFF);
            btnTxt.text = "OK";
            btnTxt.fontSize = 20f;
            btnTxt.fontStyle = FontStyles.Bold;
            btnTxt.alignment = TextAlignmentOptions.Center;
            btnTxt.color = Color.white;
        }
    }
}
