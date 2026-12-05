using UnityEngine;

namespace Outbreak.Interaction
{
    public class OutlineHighlighter : MonoBehaviour
    {
        private static OutlineHighlighter _instance;

        public static OutlineHighlighter Instance
        {
            get
            {
                if (_instance != null) return _instance;

                _instance = FindFirstObjectByType<OutlineHighlighter>();
                if (_instance != null) return _instance;

                var go = new GameObject("[OutlineHighlighter]")
                {
                    hideFlags = HideFlags.HideInHierarchy
                };
                _instance = go.AddComponent<OutlineHighlighter>();
                DontDestroyOnLoad(go);
                return _instance;
            }
        }

        private InteractableOutline _currentOutlined;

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

            var outline = target.GetComponentInParent<InteractableOutline>();
            if (outline != null && outline.gameObject != target.gameObject
                && outline.GetComponent<IInteractable>() is Component owner && owner != target)
                outline = null;
            if (outline == null)
                outline = target.GetComponentInChildren<InteractableOutline>(true);

            if (outline == null)
            {
                outline = target.gameObject.AddComponent<InteractableOutline>();
            }

            if (outline == _currentOutlined) return;

            ClearOutline();

            _currentOutlined = outline;
            _currentOutlined?.EnableOutline();
        }

        public void ClearOutline()
        {
            if (_currentOutlined == null) return;
            _currentOutlined.DisableOutline();
            _currentOutlined = null;
        }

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
