using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.UI
{
    /// <summary>
    /// UI Presenter cho một ô hiển thị Status Buff (Icon + Radial Cooldown Fill + Text thời gian).
    /// Thiết kế chuẩn Dark Glassmorphism, viền Outline Cyan sắc nét (KHÔNG dùng quad đặc che icon).
    /// </summary>
    public class StatusBuffSlotUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Image iconImage;
        [SerializeField] private Image cooldownOverlay;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI labelText;
        [SerializeField] private Outline borderOutline;

        public void InitReferences(Image icon, Image cooldown, Outline outline, TextMeshProUGUI timer, TextMeshProUGUI label)
        {
            iconImage = icon;
            cooldownOverlay = cooldown;
            borderOutline = outline;
            timerText = timer;
            labelText = label;

            SanitizeSlotVisuals();
        }

        private void Awake()
        {
            SanitizeSlotVisuals();
        }

        /// <summary>
        /// Dọn dẹp bất kỳ quad màu cyan đặc cũ nào có thể còn sót lại từ prefab hoặc scene cũ.
        /// </summary>
        private void SanitizeSlotVisuals()
        {
            // Đảm bảo Image trên chính slotGO luôn là nền tối #0D131D
            Image bg = GetComponent<Image>();
            if (bg != null)
            {
                bg.color = new Color(13f / 255f, 19f / 255f, 29f / 255f, 0.94f);
            }

            // Loại bỏ bất kỳ Image con nào không phải icon hay cooldown mà có màu cyan đặc
            Image[] allImages = GetComponentsInChildren<Image>(true);
            foreach (var img in allImages)
            {
                if (img == null || img == bg || img == iconImage || img == cooldownOverlay) continue;
                if (img.sprite == null && img.color.g > 0.8f && img.color.b > 0.8f)
                {
                    img.enabled = false; // Tắt khối vuông cyan đặc
                }
            }
        }

        /// <summary>
        /// Cập nhật dữ liệu cho ô Buff.
        /// </summary>
        /// <param name="icon">Icon hiển thị của Buff</param>
        /// <param name="remaining">Thời gian còn lại (giây). Nếu <= 0 nghĩa là buff vĩnh viễn/đến khi tiêu hao</param>
        /// <param name="totalDuration">Tổng thời gian hiệu lực ban đầu để tính % Radial Fill</param>
        /// <param name="label">Nhãn chữ hiển thị ngắn (vd: '+30%', 'HỒI LỰC')</param>
        public void SetBuff(Sprite icon, float remaining, float totalDuration, string label = null)
        {
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            // 1. Icon
            if (iconImage != null)
            {
                if (icon != null)
                {
                    iconImage.sprite = icon;
                    iconImage.color = Color.white;
                    iconImage.enabled = true;
                }
                else
                {
                    iconImage.enabled = false;
                }
            }

            // 2. Radial Cooldown Fill (đổ mờ tròn theo chiều kim đồng hồ)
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

            // 3. Text đếm ngược hoặc giá trị buff (Nằm gọn bên trong ô slot 36x36px)
            if (timerText != null)
            {
                if (remaining > 0f)
                {
                    timerText.overflowMode = TMPro.TextOverflowModes.Overflow;
                    timerText.text = $"{Mathf.CeilToInt(remaining)}s";
                    timerText.color = new Color(250f / 255f, 204f / 255f, 21f / 255f, 1f); // Vàng chanh #FACC15
                    timerText.enabled = true;
                }
                else if (!string.IsNullOrEmpty(label))
                {
                    // Buff passive không có timer (như găng tay): hiện "+30%" ngay trong ô slot
                    timerText.text = label;
                    timerText.color = new Color(0f / 255f, 255f / 255f, 163f / 255f, 1f); // Xanh neon #00FFA3
                    timerText.enabled = true;
                }
                else
                {
                    timerText.enabled = false;
                }
            }

            // Ẩn vĩnh viễn text thò ra ngoài đáy để không đè vào TaskList
            if (labelText != null)
            {
                labelText.enabled = false;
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
