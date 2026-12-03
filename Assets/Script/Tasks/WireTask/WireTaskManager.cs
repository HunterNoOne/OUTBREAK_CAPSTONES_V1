using System;
using UnityEngine;

namespace Outbreak.WireTask
{
    public class WireTaskManager : MonoBehaviour
    {
        private static WireTaskManager _fallbackInstance;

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

        public enum WireColor
        {
            Red = 0,
            Yellow = 1,
            Blue = 2,
            Orange = 3
        }

        public enum ConnectionResult
        {
            Correct,
            Wrong
        }

        private bool[] _connected;
        private bool _isCompleted;

        public bool IsCompleted => _isCompleted;

        public event Action<WireColor, ConnectionResult> OnWireConnected;
        public event Action OnWireTaskCompleted;
        public event Action OnWireTaskReset;

        private void Awake()
        {
            ResetTask();
        }

        private void OnDestroy()
        {
            if (_fallbackInstance == this) _fallbackInstance = null;
        }

        public void ResetTask()
        {
            _connected = new bool[4];
            _isCompleted = false;
            OnWireTaskReset?.Invoke();
        }

        public void TryConnect(WireColor draggedColor, WireColor targetColor)
        {
            if (_isCompleted) return;

            if (draggedColor == targetColor)
            {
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
                Debug.Log($"[WireTask] Nối sai: kéo {draggedColor} vào socket {targetColor}. Reset lại!");
                OnWireConnected?.Invoke(draggedColor, ConnectionResult.Wrong);
                ResetTask();
            }
        }

        private bool CheckAllConnected()
        {
            for (int i = 0; i < _connected.Length; i++)
            {
                if (!_connected[i]) return false;
            }
            return true;
        }

        public bool IsColorConnected(WireColor color)
        {
            return _connected[(int)color];
        }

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
