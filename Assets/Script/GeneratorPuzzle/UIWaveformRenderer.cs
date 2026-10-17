using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    /// <summary>
    /// Component vẽ đường sóng sin trực tiếp trên Unity UI Canvas không cần Shader hay Texture.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class UIWaveformRenderer : MaskableGraphic
    {
        [Header("Wave Form Settings")]
        [Tooltip("Tần số (số chu kỳ sóng hiển thị trên khung)")]
        [Range(0.5f, 12f)]
        public float frequency = 3f;

        [Tooltip("Biên độ sóng (chiều cao sóng tính theo pixel)")]
        [Range(0f, 100f)]
        public float amplitude = 35f;

        [Tooltip("Độ dời pha (rad)")]
        public float phase = 0f;

        [Tooltip("Tốc độ cuộn sóng thời gian thực (giúp sóng chuyển động sống động)")]
        public float scrollSpeed = 3f;

        [Header("Render Quality")]
        [Tooltip("Độ dày nét vẽ (pixel)")]
        [Range(1f, 10f)]
        public float lineThickness = 3.5f;

        [Tooltip("Số điểm lấy mẫu để tạo đường cong mượt")]
        [Range(30, 150)]
        public int resolution = 90;

        private void Update()
        {
            if (scrollSpeed != 0f)
            {
                phase += scrollSpeed * Time.deltaTime;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            Rect rect = rectTransform.rect;
            float width = rect.width;
            float height = rect.height;

            if (width <= 0 || height <= 0 || resolution < 2) return;

            float step = width / (resolution - 1);
            float startX = rect.xMin;
            float centerY = rect.center.y;

            Vector2[] points = new Vector2[resolution];
            for (int i = 0; i < resolution; i++)
            {
                float x = startX + i * step;
                float t = (float)i / (resolution - 1);
                float y = centerY + Mathf.Sin(t * frequency * Mathf.PI * 2f + phase) * amplitude;
                points[i] = new Vector2(x, y);
            }

            // Vẽ dải Ribbon nối các điểm lại với nhau
            for (int i = 0; i < resolution - 1; i++)
            {
                Vector2 p1 = points[i];
                Vector2 p2 = points[i + 1];

                Vector2 dir = (p2 - p1).normalized;
                Vector2 normal = new Vector2(-dir.y, dir.x) * (lineThickness * 0.5f);

                int startIndex = vh.currentVertCount;

                vh.AddVert(p1 - normal, color, Vector2.zero);
                vh.AddVert(p1 + normal, color, Vector2.zero);
                vh.AddVert(p2 + normal, color, Vector2.zero);
                vh.AddVert(p2 - normal, color, Vector2.zero);

                vh.AddTriangle(startIndex, startIndex + 1, startIndex + 2);
                vh.AddTriangle(startIndex + 2, startIndex + 3, startIndex);
            }
        }
    }
}
