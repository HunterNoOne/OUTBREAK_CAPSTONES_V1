using UnityEngine;

namespace OUTBREAK.Lobby
{
    public class VendingScreenFaceAnimator : MonoBehaviour
    {
        [SerializeField] private Renderer screenRenderer;
        [SerializeField] private int materialIndex = 0;
        [SerializeField] private int columns = 6;
        [SerializeField] private int rows = 1;
        [SerializeField] private float secondsPerFace = 0.8f;
        [SerializeField] private bool randomizeOrder = false;
        [SerializeField] private bool uvAlreadyMappedToSingleFrame = true;
        [SerializeField] private float customStepX = 0.151f;

        private Material _runtimeMaterial;
        private float _timer;
        private int _currentFrame;

        private void Start()
        {
            if (screenRenderer == null)
            {
                screenRenderer = GetComponent<Renderer>();
            }

            if (screenRenderer == null) return;

            var materials = screenRenderer.materials;
            if (materialIndex < 0 || materialIndex >= materials.Length) return;

            _runtimeMaterial = materials[materialIndex];
            ApplyFrame(0);
        }

        private void Update()
        {
            if (_runtimeMaterial == null || columns <= 0 || rows <= 0) return;

            int totalFrames = columns * rows;
            if (totalFrames <= 1) return;

            _timer += Time.deltaTime;
            if (_timer < secondsPerFace) return;
            _timer = 0f;

            _currentFrame = randomizeOrder
                ? Random.Range(0, totalFrames)
                : (_currentFrame + 1) % totalFrames;

            ApplyFrame(_currentFrame);
        }

        private void ApplyFrame(int frameIndex)
        {
            int col = frameIndex % columns;
            int row = (rows - 1) - (frameIndex / columns);

            float stepX = customStepX > 0f ? customStepX : (1f / columns);
            float stepY = 1f / rows;

            Vector2 scale = uvAlreadyMappedToSingleFrame ? Vector2.one : new Vector2(stepX, stepY);
            Vector2 offset = new Vector2(col * stepX, row * stepY);

            SetTextureST("_BaseColorMap", scale, offset);
            SetTextureST("_EmissiveColorMap", scale, offset);
            SetTextureST("_MainTex", scale, offset);
        }

        private void SetTextureST(string propertyName, Vector2 scale, Vector2 offset)
        {
            if (_runtimeMaterial.HasProperty(propertyName))
            {
                _runtimeMaterial.SetTextureScale(propertyName, scale);
                _runtimeMaterial.SetTextureOffset(propertyName, offset);
            }
        }
    }
}
