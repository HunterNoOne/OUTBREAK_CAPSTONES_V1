using UnityEngine;
using UnityEngine.EventSystems;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Smooth hover scale and tactile click effect for buttons in the Lobby UI.
    /// Supports hover scaling (1.04x) and pressed scaling (0.95f) with unscaled time lerp.
    /// </summary>
    public class UIButtonHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float hoverScale = 1.04f;
        [SerializeField] private float pressedScale = 0.95f;
        [SerializeField] private float transitionSpeed = 16f;

        private Vector3 targetScale = Vector3.one;
        private Vector3 initialScale = Vector3.one;
        private bool isHovered = false;
        private bool isPressed = false;

        private void Awake()
        {
            initialScale = transform.localScale;
            targetScale = initialScale;
        }

        private void OnEnable()
        {
            targetScale = initialScale;
            transform.localScale = initialScale;
            isHovered = false;
            isPressed = false;
        }

        private void Update()
        {
            if (transform.localScale != targetScale)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * transitionSpeed);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;
            if (!isPressed)
            {
                targetScale = initialScale * hoverScale;
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            if (!isPressed)
            {
                targetScale = initialScale;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            isPressed = true;
            targetScale = initialScale * pressedScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isPressed = false;
            targetScale = isHovered ? (initialScale * hoverScale) : initialScale;
        }
    }
}
