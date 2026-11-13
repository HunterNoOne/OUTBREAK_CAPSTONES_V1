using UnityEngine;

namespace Outbreak.Interaction
{

    public class OutlineHighlighter : MonoBehaviour
    {
        // ── Singleton ──────────────────────────────────────────────────
        private static OutlineHighlighter _instance;

        public static OutlineHighlighter Instance
        {
            get
            {
                if (_instance != null) return _instance;

                // Tìm instance đã tồn tại trong scene trước
                _instance = FindFirstObjectByType<OutlineHighlighter>();
                if (_instance != null) return _instance;

                // Tự tạo nếu chưa có
                var go = new GameObject("[OutlineHighlighter]")
                {
                    hideFlags = HideFlags.HideInHierarchy
                };
                _instance = go.AddComponent<OutlineHighlighter>();
                DontDestroyOnLoad(go);
                return _instance;
            }
        }

        // Object đang được highlight (null = không có ai)
        private InteractableOutline _currentOutlined;

        // ─────────────────────────────────────────────────────────────────
        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }


        public void SetOutline(Component target)
        {
            if (target == null) { ClearOutline(); return; }

            // Tìm InteractableOutline trên object hoặc parent
            var outline = target.GetComponentInParent<InteractableOutline>();
            // Interactable lồng trong interactable khác (vd. phiếu công thức con của trạm NV8):
            // không mượn outline của cha, nếu không cả nhóm (mọi phiếu + Blender) cùng sáng.
            if (outline != null && outline.gameObject != target.gameObject
                && outline.GetComponent<IInteractable>() is Component owner && owner != target)
                outline = null;
            if (outline == null)
                outline = target.GetComponentInChildren<InteractableOutline>(true);

            // Nếu đối tượng tương tác chưa có InteractableOutline, tự động thêm vào
            if (outline == null)
            {
                outline = target.gameObject.AddComponent<InteractableOutline>();
            }

            // Không làm gì nếu đây là object đang được highlight rồi
            if (outline == _currentOutlined) return;

            // Tắt outline cũ
            ClearOutline();

            // Bật outline mới
            _currentOutlined = outline;
            _currentOutlined?.EnableOutline();
        }

        /// <summary>Tắt outline của object hiện tại (nếu có).</summary>
        public void ClearOutline()
        {
            if (_currentOutlined == null) return;
            _currentOutlined.DisableOutline();
            _currentOutlined = null;
        }

        // ─────────────────────────────────────────────────────────────────
        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
                ClearOutline();
            }
        }
    }
}
