using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.WireTask
{
    [RequireComponent(typeof(Image))]
    public class WireSocket : MonoBehaviour
    {
        [Header("Socket Settings")]
        [Tooltip("Màu socket này — phải khớp với WireConnector cùng màu để nối đúng")]
        [SerializeField] public WireTaskManager.WireColor socketColor;

        [Header("Visual Feedback")]
        [Tooltip("Màu bình thường của socket")]
        [SerializeField] private Color normalColor = new Color(0.85f, 0.85f, 0.85f, 1f);

        [Tooltip("Màu khi đã được nối đúng")]
        [SerializeField] private Color connectedColor = new Color(0.3f, 1f, 0.3f, 1f);

        public WireTaskManager.WireColor SocketColor => socketColor;

        private Image _image;

        private void Awake()
        {
            _image = GetComponent<Image>();
            SetNormal();
        }

        private void OnEnable()
        {
            if (WireTaskManager.Instance != null)
                WireTaskManager.Instance.OnWireTaskReset += SetNormal;
        }

        private void OnDisable()
        {
            if (WireTaskManager.Instance != null)
                WireTaskManager.Instance.OnWireTaskReset -= SetNormal;
        }

        public void MarkConnected()
        {
            if (_image != null)
                _image.color = connectedColor;
        }

        public void SetNormal()
        {
            if (_image != null)
                _image.color = normalColor;
        }
    }
}
