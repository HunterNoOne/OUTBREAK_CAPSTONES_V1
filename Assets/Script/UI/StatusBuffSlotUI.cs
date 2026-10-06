using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.UI
{
    /// <summary>
    /// UI Presenter cho một ô hiển thị Status Buff (Icon + Radial Cooldown Fill + Text thời gian).
    /// Hoàn toàn sử dụng các tham chiếu kéo từ Inspector, KHÔNG tự sinh GameObject.
    /// </summary>
    public class StatusBuffSlotUI : MonoBehaviour
    {
        [Header("UI References (Kéo từ Inspector)")]
        [SerializeField] private Image iconImage;
        [SerializeField] private Image cooldownOverlay;
        [SerializeField] private Image borderImage;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI labelText;

        [Header("Colors")]
        [SerializeField] private Color defaultBorderColor = new Color(0f, 0.96f, 1f, 0.8f); // Cyan Neon #00F5FF

        public void InitReferences(Image icon, Image cooldown, Image border, TextMeshProUGUI timer, TextMeshProUGUI label)
        {
            iconImage = icon;
            cooldownOverlay = cooldown;
            borderImage = border;
            timerText = timer;
            labelText = label;
        }

        /// <summary>
        /// Cập nhật dữ liệu cho ô Buff.
        /// </summary>
        /// <param name="icon">Icon hiển thị của Buff</param>
        /// <param name="remaining">Thời gian còn lại (giây). Nếu <= 0 nghĩa là buff vĩnh viễn/đến khi tiêu hao</param>
        /// <param name="totalDuration">Tổng thời gian hiệu lực ban đầu để tính % Radial Fill</param>
        /// <param name="label">Nhãn chữ hiển thị ngắn (vd: '30%', 'KHÁNG')</param>
        public void SetBuff(Sprite icon, float remaining, float totalDuration, string label = null)
        {
            if (gameObject.activeSelf == false)
            {
                gameObject.SetActive(true);
            }

            if (iconImage != null && icon != null)
            {
                iconImage.sprite = icon;
                iconImage.enabled = true;
            }

            // Radial Cooldown Fill (đổ mờ tròn theo chiều kim đồng hồ)
            if (cooldownOverlay != null)
            {
                if (totalDuration > 0f && remaining > 0f)
                {
                    cooldownOverlay.enabled = true;
                    cooldownOverlay.fillAmount = Mathf.Clamp01(1f - (remaining / totalDuration));
                }
                else
                {
                    cooldownOverlay.enabled = false;
                }
            }

            // Text thời gian đếm ngược
            if (timerText != null)
            {
                if (remaining > 0f)
                {
                    timerText.text = remaining >= 10f ? $"{remaining:F0}s" : $"{remaining:F1}s";
                    timerText.enabled = true;
                }
                else
                {
                    timerText.enabled = false;
                }
            }

            // Nhãn chữ phụ
            if (labelText != null)
            {
                if (!string.IsNullOrEmpty(label))
                {
                    labelText.text = label;
                    labelText.enabled = true;
                }
                else
                {
                    labelText.enabled = false;
                }
            }

            if (borderImage != null)
            {
                borderImage.color = defaultBorderColor;
            }
        }

        /// <summary>
        /// Ẩn ô Buff này khi hiệu ứng kết thúc.
        /// </summary>
        public void Hide()
        {
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
