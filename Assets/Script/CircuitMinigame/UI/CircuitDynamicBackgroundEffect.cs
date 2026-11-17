using System;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.CircuitMinigame
{
    /// <summary>
    /// Hiệu ứng nền động mạch điện Sci-Fi (Animated Circuit PCB Trace Matrix):
    /// - Sinh texture họa tiết mạch điện PCB chuyên nghiệp với độ phân giải cao và chế độ WrapMode.Repeat.
    /// - Cuộn tia điện / dòng năng lượng trôi chậm mượt mà theo thời gian thực (Time.unscaledDeltaTime).
    /// - Hiệu ứng xung nhịp thở (Pulse Glow) đồng bộ với tần số mạch điều áp.
    /// - Không cấp phát rác bộ nhớ (Zero GC Alloc mỗi frame), tắt/bật theo Canvas.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class CircuitDynamicBackgroundEffect : MonoBehaviour
    {
        [Header("Appearance & Colors")]
        [Tooltip("Màu nền xanh đen sâu mờ (Tactical Dark Navy)")]
        public Color baseBackgroundColor = new Color(0.015f, 0.035f, 0.065f, 1.0f);

        [Tooltip("Màu đường mạch điện Cyber Cyan")]
        public Color circuitTraceColor = new Color(0.22f, 0.74f, 0.97f, 0.28f);

        [Tooltip("Màu xung điện năng lượng rực sáng")]
        public Color pulseHighlightColor = new Color(0.65f, 0.95f, 1.0f, 0.50f);

        [Header("Animation Settings")]
        [Tooltip("Tốc độ trôi của mạch điện theo trục UV (X, Y)")]
        public Vector2 driftSpeed = new Vector2(0.012f, 0.008f);

        [Tooltip("Tần số nhịp thở năng lượng (Hz)")]
        public float pulseFrequency = 0.8f;

        [Tooltip("Mức độ co giãn UV trên toàn màn hình")]
        public Vector2 uvTileSize = new Vector2(4.5f, 2.5f);

        private RawImage _rawImage;
        private static Texture2D _sharedCircuitPcbTexture;
        private float _timeAccumulator;
        private Rect _uvRect;

        private void Awake()
        {
            _rawImage = GetComponent<RawImage>();
            EnsureSharedTexture();
            if (_rawImage != null)
            {
                _rawImage.texture = _sharedCircuitPcbTexture;
                _rawImage.color = baseBackgroundColor;
                _rawImage.raycastTarget = false;
            }
            _uvRect = new Rect(0, 0, uvTileSize.x, uvTileSize.y);
        }

        private void OnEnable()
        {
            EnsureSharedTexture();
            if (_rawImage != null && _rawImage.texture == null)
            {
                _rawImage.texture = _sharedCircuitPcbTexture;
            }
        }

        private void Update()
        {
            if (_rawImage == null) return;

            float dt = Time.unscaledDeltaTime;
            _timeAccumulator += dt;

            // 1. Trôi tọa độ UV mượt mà tạo cảm giác dòng năng lượng lưu thông qua bo mạch
            _uvRect.x = Mathf.Repeat(_uvRect.x + driftSpeed.x * dt, 1000f);
            _uvRect.y = Mathf.Repeat(_uvRect.y + driftSpeed.y * dt, 1000f);
            _uvRect.width = uvTileSize.x;
            _uvRect.height = uvTileSize.y;
            _rawImage.uvRect = _uvRect;

            // 2. Nhịp thở năng lượng phát quang nhẹ (Subtle Glow Pulse)
            float sinVal = 0.5f + 0.5f * Mathf.Sin(_timeAccumulator * Mathf.PI * 2f * pulseFrequency);
            Color currentColor = Color.Lerp(circuitTraceColor, pulseHighlightColor, sinVal);
            currentColor.a = Mathf.Lerp(circuitTraceColor.a, pulseHighlightColor.a, sinVal);

            // Hòa trộn sắc độ với nền sâu (Hoàn toàn mờ đục 100%, không trong suốt)
            _rawImage.color = new Color(
                baseBackgroundColor.r + currentColor.r * currentColor.a,
                baseBackgroundColor.g + currentColor.g * currentColor.a,
                baseBackgroundColor.b + currentColor.b * currentColor.a,
                1.0f
            );
        }

        private static void EnsureSharedTexture()
        {
            if (_sharedCircuitPcbTexture != null) return;

            const int size = 256;
            _sharedCircuitPcbTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Procedural_Circuit_PCB_Grid",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat
            };

            Color[] pixels = new Color[size * size];
            Color clearColor = new Color(0f, 0f, 0f, 0f);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clearColor;

            // Vẽ các đường mạch dẫn (Traces & Bus lines) và mắt hàn (Pads/Nodes)
            Color trace = new Color(1f, 1f, 1f, 0.85f);
            Color dimTrace = new Color(1f, 1f, 1f, 0.35f);

            // 1. Lưới bus chính
            for (int x = 0; x < size; x++)
            {
                // Đường ngang chính
                SetPixelSafe(pixels, size, x, 64, trace);
                SetPixelSafe(pixels, size, x, 192, trace);
                SetPixelSafe(pixels, size, x, 128, dimTrace);

                // Đường phụ mờ
                if (x % 32 < 24)
                {
                    SetPixelSafe(pixels, size, x, 32, dimTrace);
                    SetPixelSafe(pixels, size, x, 224, dimTrace);
                }
            }

            for (int y = 0; y < size; y++)
            {
                // Đường dọc chính
                SetPixelSafe(pixels, size, 64, y, trace);
                SetPixelSafe(pixels, size, 192, y, trace);
                SetPixelSafe(pixels, size, 128, y, dimTrace);

                if (y % 32 < 24)
                {
                    SetPixelSafe(pixels, size, 32, y, dimTrace);
                    SetPixelSafe(pixels, size, 224, y, dimTrace);
                }
            }

            // 2. Các đoạn mạch chéo góc 45 độ (45-degree chamfer traces)
            for (int d = 0; d < 32; d++)
            {
                SetPixelSafe(pixels, size, 64 + d, 64 - d, trace);
                SetPixelSafe(pixels, size, 192 - d, 192 + d, trace);
                SetPixelSafe(pixels, size, 64 - d, 192 + d, trace);
                SetPixelSafe(pixels, size, 192 + d, 64 - d, trace);
            }

            // 3. Các mắt hàn tròn (Via / Solder Pads)
            int[] nodeCoords = { 32, 64, 128, 192, 224 };
            foreach (int nx in nodeCoords)
            {
                foreach (int ny in nodeCoords)
                {
                    DrawPad(pixels, size, nx, ny, 3, trace);
                }
            }

            // 4. Các điểm tụ / chip vi xử lý mini rải rác
            DrawMicroChip(pixels, size, 96, 96, 12, 12, trace);
            DrawMicroChip(pixels, size, 160, 160, 12, 12, trace);

            _sharedCircuitPcbTexture.SetPixels(pixels);
            _sharedCircuitPcbTexture.Apply(false, true); // make unreadable to save RAM
        }

        private static void SetPixelSafe(Color[] pix, int size, int x, int y, Color c)
        {
            int px = (x % size + size) % size;
            int py = (y % size + size) % size;
            pix[py * size + px] = c;
        }

        private static void DrawPad(Color[] pix, int size, int cx, int cy, int radius, Color c)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (dx * dx + dy * dy <= radius * radius)
                    {
                        // Lỗ xuyên via ở tâm rỗng
                        if (dx * dx + dy * dy <= 1)
                            SetPixelSafe(pix, size, cx + dx, cy + dy, new Color(0, 0, 0, 0));
                        else
                            SetPixelSafe(pix, size, cx + dx, cy + dy, c);
                    }
                }
            }
        }

        private static void DrawMicroChip(Color[] pix, int size, int cx, int cy, int w, int h, Color c)
        {
            for (int y = cy - h / 2; y <= cy + h / 2; y++)
            {
                for (int x = cx - w / 2; x <= cx + w / 2; x++)
                {
                    if (x == cx - w / 2 || x == cx + w / 2 || y == cy - h / 2 || y == cy + h / 2)
                        SetPixelSafe(pix, size, x, y, c);
                }
            }
            // Chân chip (Pins)
            for (int p = -w / 2 + 2; p <= w / 2 - 2; p += 3)
            {
                SetPixelSafe(pix, size, cx + p, cy - h / 2 - 2, c);
                SetPixelSafe(pix, size, cx + p, cy + h / 2 + 2, c);
            }
        }
    }
}
