using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Handles copying the room code to system clipboard with visual flash feedback.
    /// </summary>
    public class CopyRoomCodeButton : MonoBehaviour
    {
        [SerializeField] private Button targetButton;
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI txtRoomCode;
        [SerializeField] private TextMeshProUGUI txtFeedback;

        private Color originalColor = Color.white;
        private Coroutine flashRoutine;

        private void Awake()
        {
            if (targetButton == null) targetButton = GetComponent<Button>();
            if (iconImage == null) iconImage = GetComponentInChildren<Image>();
            if (iconImage != null) originalColor = iconImage.color;
        }

        private void Start()
        {
            if (targetButton != null)
            {
                targetButton.onClick.AddListener(OnCopyClicked);
            }
        }

        public void Setup(Button btn, Image icon, TextMeshProUGUI roomCodeText, TextMeshProUGUI feedbackText)
        {
            targetButton = btn;
            iconImage = icon;
            txtRoomCode = roomCodeText;
            txtFeedback = feedbackText;
            if (iconImage != null) originalColor = iconImage.color;
        }

        public void OnCopyClicked()
        {
            string codeToCopy = GetRoomCode();
            if (!string.IsNullOrEmpty(codeToCopy))
            {
                GUIUtility.systemCopyBuffer = codeToCopy;
                Debug.Log($"<color=#00FFA3>[Lobby] Đã sao chép mã phòng vào clipboard: {codeToCopy}</color>");
            }

            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashFeedbackRoutine());
        }

        private string GetRoomCode()
        {
            if (txtRoomCode != null)
            {
                string raw = txtRoomCode.text;
                if (raw.Contains(":"))
                {
                    var parts = raw.Split(':');
                    if (parts.Length > 1) return parts[1].Trim();
                }
                return raw.Trim();
            }

            return "OUT-2026";
        }

        private IEnumerator FlashFeedbackRoutine()
        {
            if (iconImage != null)
            {
                iconImage.color = new Color(0.13f, 0.95f, 0.55f, 1f); // Bright Emerald
            }

            if (txtFeedback != null)
            {
                txtFeedback.text = "ĐÃ SAO CHÉP!";
                txtFeedback.gameObject.SetActive(true);
            }

            yield return new WaitForSecondsRealtime(0.25f);

            yield return new WaitForSecondsRealtime(1.2f);
            if (iconImage != null) iconImage.color = originalColor;

            if (txtFeedback != null)
            {
                txtFeedback.gameObject.SetActive(false);
            }
        }
    }
}
