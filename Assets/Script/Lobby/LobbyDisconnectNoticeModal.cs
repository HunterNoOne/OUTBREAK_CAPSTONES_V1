using System;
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
                txtTitle.text = string.IsNullOrEmpty(title) ? "THÔNG BÁO" : title;

            if (txtMessage != null)
                txtMessage.text = string.IsNullOrEmpty(message) ? "Host đã ngắt kết nối." : message;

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
            // Fullscreen dim overlay
            var overlayObj = new GameObject("DisconnectNoticeOverlay", typeof(RectTransform), typeof(Image));
            overlayObj.transform.SetParent(transform, false);
            var overlayRect = overlayObj.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            var overlayImg = overlayObj.GetComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.72f);
            overlayImg.raycastTarget = true;
            rootPanel = overlayObj;

            // Center card
            var cardObj = new GameObject("Card", typeof(RectTransform), typeof(Image));
            cardObj.transform.SetParent(overlayObj.transform, false);
            var cardRect = cardObj.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(560f, 280f);
            var cardImg = cardObj.GetComponent<Image>();
            cardImg.color = new Color(0.08f, 0.11f, 0.16f, 0.96f);

            // Title
            var titleObj = new GameObject("TxtTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(cardObj.transform, false);
            var titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -26f);
            titleRect.sizeDelta = new Vector2(-48f, 44f);
            txtTitle = titleObj.GetComponent<TextMeshProUGUI>();
            txtTitle.fontSize = 26f;
            txtTitle.fontStyle = FontStyles.Bold;
            txtTitle.alignment = TextAlignmentOptions.Center;
            txtTitle.color = new Color(1f, 0.42f, 0.36f, 1f);

            // Message
            var msgObj = new GameObject("TxtMessage", typeof(RectTransform), typeof(TextMeshProUGUI));
            msgObj.transform.SetParent(cardObj.transform, false);
            var msgRect = msgObj.GetComponent<RectTransform>();
            msgRect.anchorMin = new Vector2(0f, 0.5f);
            msgRect.anchorMax = new Vector2(1f, 0.5f);
            msgRect.pivot = new Vector2(0.5f, 0.5f);
            msgRect.anchoredPosition = new Vector2(0f, 4f);
            msgRect.sizeDelta = new Vector2(-56f, 105f);
            txtMessage = msgObj.GetComponent<TextMeshProUGUI>();
            txtMessage.fontSize = 20f;
            txtMessage.alignment = TextAlignmentOptions.Center;
            txtMessage.color = new Color(0.9f, 0.94f, 0.98f, 1f);
            txtMessage.textWrappingMode = TextWrappingModes.Normal;

            // OK Button
            var btnObj = new GameObject("BtnOK", typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(cardObj.transform, false);
            var btnRect = btnObj.GetComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(0.5f, 0f);
            btnRect.anchorMax = new Vector2(0.5f, 0f);
            btnRect.pivot = new Vector2(0.5f, 0f);
            btnRect.anchoredPosition = new Vector2(0f, 26f);
            btnRect.sizeDelta = new Vector2(180f, 46f);
            var btnImg = btnObj.GetComponent<Image>();
            btnImg.color = new Color(0.14f, 0.55f, 0.85f, 1f);
            btnOk = btnObj.GetComponent<Button>();
            btnOk.targetGraphic = btnImg;
            btnOk.onClick.AddListener(Close);

            var btnTxtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            btnTxtObj.transform.SetParent(btnObj.transform, false);
            var btnTxtRect = btnTxtObj.GetComponent<RectTransform>();
            btnTxtRect.anchorMin = Vector2.zero;
            btnTxtRect.anchorMax = Vector2.one;
            btnTxtRect.offsetMin = Vector2.zero;
            btnTxtRect.offsetMax = Vector2.zero;
            var btnTxt = btnTxtObj.GetComponent<TextMeshProUGUI>();
            btnTxt.text = "OK";
            btnTxt.fontSize = 20f;
            btnTxt.fontStyle = FontStyles.Bold;
            btnTxt.alignment = TextAlignmentOptions.Center;
            btnTxt.color = Color.white;
        }
    }
}
