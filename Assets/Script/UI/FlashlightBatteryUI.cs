using UnityEngine;
using UnityEngine.UI;
using Outbreak.Interaction;

namespace Outbreak.UI
{
    /// <summary>
    /// Hiển thị thanh Pin (Slider) trên World Space Canvas của cái đèn pin rơi dưới đất.
    /// Gắn script này vào Canvas hoặc UI nằm trên Prefab của Đèn Pin.
    /// </summary>
    public class FlashlightBatteryUI : MonoBehaviour
    {
        [Tooltip("Kéo script ItemPickupInteractable của Prefab đèn pin vào đây")]
        public ItemPickupInteractable interactable;
        
        [Tooltip("Kéo Slider (World Space) vào đây")]
        public Slider batterySlider;

        private void Update()
        {
            if (interactable != null && batterySlider != null)
            {
                // Cập nhật thanh pin dựa trên dữ liệu mạng (NetworkDurability)
                batterySlider.value = interactable.NetworkDurability;
            }
        }
    }
}
