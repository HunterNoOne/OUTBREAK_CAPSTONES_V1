using UnityEngine;
using UnityEngine.UI;
using Outbreak.Player;

namespace Outbreak.UI
{
    /// <summary>
    /// Hiển thị thanh Pin trên đèn pin ĐANG CẦM TRÊN TAY.
    /// Gắn script này vào Canvas của Prefab Flashlight_Visual.
    /// </summary>
    public class FlashlightHeldUI : MonoBehaviour
    {
        public Slider batterySlider;
        private FlashlightController _flashlightController;

        private void Start()
        {
            // Tìm FlashlightController nằm trên Player đang cầm cái đèn pin này
            _flashlightController = GetComponentInParent<FlashlightController>();
            
            // Ẩn thanh slider pin vì đèn pin không còn cơ chế hao pin
            if (batterySlider != null)
            {
                batterySlider.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            // Đèn pin pin vô hạn, không cần cập nhật slider
        }
    }
}
