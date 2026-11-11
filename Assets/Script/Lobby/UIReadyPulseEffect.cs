using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Sci-Fi pulse/breathing effect for the READY button to attract user attention.
    /// Oscillates border alpha and subtle scale rhythmically.
    /// </summary>
    public class UIReadyPulseEffect : MonoBehaviour
    {
        [SerializeField] private Image glowImage;
        [SerializeField] private float pulseSpeed = 3.2f;
        [SerializeField] private float minAlpha = 0.35f;
        [SerializeField] private float maxAlpha = 0.95f;
        [SerializeField] private float minScale = 1.0f;
        [SerializeField] private float maxScale = 1.035f;

        private Color baseColor = Color.white;

        private void Awake()
        {
            if (glowImage == null)
                glowImage = GetComponent<Image>();

            if (glowImage != null)
                baseColor = glowImage.color;
        }

        private void Update()
        {
            float t = (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.5f;

            if (glowImage != null)
            {
                Color c = baseColor;
                c.a = Mathf.Lerp(minAlpha, maxAlpha, t);
                glowImage.color = c;
            }

            float s = Mathf.Lerp(minScale, maxScale, t);
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
