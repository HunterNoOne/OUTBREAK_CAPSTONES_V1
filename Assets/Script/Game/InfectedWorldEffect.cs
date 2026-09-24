using UnityEngine;

namespace OUTBREAK.Game
{
    public sealed class InfectedWorldEffect : MonoBehaviour
    {
        private Material _material;
        private Color _color;
        private float _duration;
        private float _age;
        private float _growth;

        public void Initialize(Material material, float duration, float growth)
        {
            _material = material;
            _color = material.HasProperty("_UnlitColor") ? material.GetColor("_UnlitColor") : material.color;
            _duration = duration;
            _growth = growth;
        }

        private void Update()
        {
            if (_duration <= 0f) return;
            _age += Time.deltaTime;
            float progress = Mathf.Clamp01(_age / _duration);
            Color color = _color;
            color.a *= 1f - progress;
            InfectedAbilityVisuals.SetColor(_material, color);
            if (_growth > 0f) transform.localScale = Vector3.one * Mathf.Lerp(0.3f, _growth, progress);
            if (_age >= _duration) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}
