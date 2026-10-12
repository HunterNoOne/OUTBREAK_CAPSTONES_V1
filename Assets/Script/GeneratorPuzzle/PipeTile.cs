using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    /// <summary>
    /// Gắn script này vào từng ô (Tile) trên lưới UI.
    /// Nó quản lý góc xoay và các cổng kết nối (Up, Right, Down, Left).
    /// </summary>
    public class PipeTile : MonoBehaviour
    {
        [Header("Pipe Exits (Up, Right, Down, Left)")]
        public bool exitUp;
        public bool exitRight;
        public bool exitDown;
        public bool exitLeft;

        [Header("UI Reference")]
        public Image pipeImage;
        public Color defaultColor = Color.white;
        public Color poweredColor = Color.green;

        private RectTransform rectTransform;
        public bool isPowered = false;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            if (pipeImage != null) pipeImage.color = defaultColor;
        }

        // Gọi khi người chơi click vào UI Button của ô này
        public void RotatePipe()
        {
            // Xoay hình ảnh 90 độ
            rectTransform.Rotate(0, 0, -90f);

            // Cập nhật lại các cổng kết nối theo chiều kim đồng hồ
            bool temp = exitLeft;
            exitLeft = exitDown;
            exitDown = exitRight;
            exitRight = exitUp;
            exitUp = temp;

            // Báo cho Manager kiểm tra lại toàn bộ mạng lưới
            Stage1_Routing.Instance.CheckNetwork();
        }

        public void SetPowered(bool powered)
        {
            isPowered = powered;
            if (pipeImage != null)
            {
                pipeImage.color = powered ? poweredColor : defaultColor;
            }
        }
    }
}
