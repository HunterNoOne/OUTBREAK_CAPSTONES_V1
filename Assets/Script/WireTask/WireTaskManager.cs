using UnityEngine;
using System;

namespace Outbreak.WireTask
{
    /// <summary>
    /// Quản lý logic nhiệm vụ nối dây: 4 màu dây (Đỏ, Vàng, Xanh, Cam).
    /// Phải nối đúng cả 4 màu thì hoàn thành. Nối sai thì reset để làm lại.
    /// Script này là pure logic, không phụ thuộc vào network.
    /// </summary>
    public class WireTaskManager : MonoBehaviour
    {
        private static WireTaskManager _fallbackInstance;

        /// <summary>
        /// Trả về WireTaskManager của E-Box đang mở trên UI hiện tại.
        /// Đảm bảo tính tương thích ngược cho các component UI / Connector
        /// mà vẫn giữ mỗi E-Box hoàn toàn độc lập với nhau.
        /// </summary>
        public static WireTaskManager Instance
        {
            get
            {
                if (WireTaskUI.CurrentManager != null)
                    return WireTaskUI.CurrentManager;

                if (_fallbackInstance == null)
                    _fallbackInstance = FindFirstObjectByType<WireTaskManager>();

                return _fallbackInstance;
            }
            set => _fallbackInstance = value;
        }

        // ── Màu sắc 4 dây ────────────────────────────────────────────────
        public enum WireColor
        {
            Red    = 0,
            Yellow = 1,
            Blue   = 2,
            Orange = 3
        }

        // ── Kết quả nối 1 đôi dây ────────────────────────────────────────
        public enum ConnectionResult
        {
            Correct,
            Wrong
        }

        // ── Trạng thái nhiệm vụ ───────────────────────────────────────────
        private bool[] _connected;      // true nếu màu tương ứng đã nối đúng
        private bool   _isCompleted;

        public bool IsCompleted => _isCompleted;

        // ── Events ────────────────────────────────────────────────────────
        /// Gọi khi kết quả nối 1 đôi dây được xác định
        public event Action<WireColor, ConnectionResult> OnWireConnected;

        /// Gọi khi toàn bộ 4 dây được nối đúng → nhiệm vụ hoàn thành
        public event Action OnWireTaskCompleted;

        /// Gọi khi nhiệm vụ bị reset (nối sai)
        public event Action OnWireTaskReset;

        // ─────────────────────────────────────────────────────────────────

        private void Awake()
        {
            ResetTask();
        }

        private void OnDestroy()
        {
            if (_fallbackInstance == this) _fallbackInstance = null;
        }

        /// <summary>
        /// Reset toàn bộ trạng thái nối dây. Gọi khi mở lại panel hoặc nối sai.
        /// </summary>
        public void ResetTask()
        {
            _connected   = new bool[4];
            _isCompleted = false;
            OnWireTaskReset?.Invoke();
        }

        /// <summary>
        /// Gọi khi người chơi thả dây (leftColor → rightColor).
        /// Nếu đúng màu → đánh dấu. Nếu sai → reset toàn bộ để làm lại.
        /// </summary>
        /// <param name="draggedColor">Màu dây được kéo từ bên trái</param>
        /// <param name="targetColor">Màu socket ở bên phải mà người chơi thả vào</param>
        public void TryConnect(WireColor draggedColor, WireColor targetColor)
        {
            if (_isCompleted) return;

            if (draggedColor == targetColor)
            {
                // Đúng màu
                _connected[(int)draggedColor] = true;
                OnWireConnected?.Invoke(draggedColor, ConnectionResult.Correct);

                Debug.Log($"[WireTask] Nối đúng: {draggedColor}");

                if (CheckAllConnected())
                {
                    _isCompleted = true;
                    OnWireTaskCompleted?.Invoke();
                    Debug.Log("[WireTask] Hoàn thành nhiệm vụ nối dây!");
                }
            }
            else
            {
                // Sai màu → reset toàn bộ
                Debug.Log($"[WireTask] Nối sai: kéo {draggedColor} vào socket {targetColor}. Reset lại!");
                OnWireConnected?.Invoke(draggedColor, ConnectionResult.Wrong);
                // Reset sau 1 frame để event Wrong được xử lý trước
                ResetTask();
            }
        }

        /// <summary>Kiểm tra xem tất cả 4 màu đã được nối đúng chưa.</summary>
        private bool CheckAllConnected()
        {
            for (int i = 0; i < _connected.Length; i++)
            {
                if (!_connected[i]) return false;
            }
            return true;
        }

        /// <summary>Kiểm tra 1 màu cụ thể đã nối đúng chưa.</summary>
        public bool IsColorConnected(WireColor color)
        {
            return _connected[(int)color];
        }

        /// <summary>Số lượng dây đã nối đúng.</summary>
        public int ConnectedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _connected.Length; i++)
                    if (_connected[i]) count++;
                return count;
            }
        }
    }
}
