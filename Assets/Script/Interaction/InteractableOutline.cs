using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Outbreak.Interaction
{
    [DisallowMultipleComponent]
    public class InteractableOutline : MonoBehaviour
    {
        [Header("Outline Appearance")]
        [SerializeField] private Color outlineColor = Color.white;
        [SerializeField, Range(0.001f, 0.05f)] private float outlineWidth = 0.012f;

        [Header("Pulse Animation")]
        [Tooltip("Tốc độ nhấp nháy theo sin wave. 0 = tắt pulse.")]
        [SerializeField, Range(0f, 10f)] private float pulseSpeed = 2.5f;
        [Tooltip("Biên độ thay đổi độ rộng outline (0 = tĩnh, 0.5 = nháy rõ)")]
        [SerializeField, Range(0f, 0.8f)] private float pulseIntensity = 0.35f;

        private Renderer[] _renderers;
        private readonly List<GameObject> _outlineGOs = new();
        private Material _outlineMat;
        private bool _active;

        private const string ShaderName = "Outbreak/InteractableOutline";
        private static readonly int PropColor = Shader.PropertyToID("_OutlineColor");
        private static readonly int PropWidth = Shader.PropertyToID("_OutlineWidth");

        private void Awake()
        {
            _renderers = CollectOwnRenderers();
        }

        private Renderer[] CollectOwnRenderers()
        {
            var own = new List<Renderer>();
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                Component nested = r.GetComponentInParent<IInteractable>(true) as Component;
                if (nested != null && nested.transform != transform && nested.transform.IsChildOf(transform))
                    continue;
                own.Add(r);
            }
            return own.ToArray();
        }

        private void Update()
        {
            if (!_active || _outlineMat == null || pulseSpeed <= 0f) return;

            float t = Mathf.Sin(Time.time * pulseSpeed) * 0.5f + 0.5f;
            float width = Mathf.Lerp(outlineWidth * (1f - pulseIntensity),
                                     outlineWidth * (1f + pulseIntensity), t);
            _outlineMat.SetFloat(PropWidth, width);
        }

        public void EnableOutline()
        {
            if (_active) return;
            _active = true;
            EnableStandard();
        }

        public void DisableOutline()
        {
            if (!_active) return;
            _active = false;
            DisableStandard();
        }

        private void EnableStandard()
        {
            if (_renderers == null || _renderers.Length == 0)
            {
                _renderers = CollectOwnRenderers();
            }
            EnsureMaterial();
            if (_outlineMat == null) return;

            foreach (var r in _renderers)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;

                Mesh mesh = GetMesh(r);
                if (mesh == null) continue;

                var go = new GameObject("__OutlinePass__")
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    layer = r.gameObject.layer
                };
                go.transform.SetParent(r.transform, worldPositionStays: false);

                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;

                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _outlineMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

                _outlineGOs.Add(go);
            }
        }

        private void DisableStandard()
        {
            foreach (var go in _outlineGOs)
                if (go != null) Destroy(go);
            _outlineGOs.Clear();
        }

        private static Mesh GetMesh(Renderer r)
        {
            if (r is MeshRenderer)
            {
                var mf = r.GetComponent<MeshFilter>();
                return mf != null ? mf.sharedMesh : null;
            }
            if (r is SkinnedMeshRenderer smr)
            {
                var baked = new Mesh { name = "OutlineBaked" };
                smr.BakeMesh(baked, useScale: true);
                return baked;
            }
            return null;
        }

        private void EnsureMaterial()
        {
            if (_outlineMat != null) return;

            var shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogWarning(
                    $"[InteractableOutline] Shader '{ShaderName}' không tìm thấy.\n" +
                    "Đảm bảo file 'Assets/Shaders/InteractableOutline.shader' tồn tại trong project.");
                return;
            }

            _outlineMat = new Material(shader)
            {
                name = "InteractableOutline_Runtime",
                hideFlags = HideFlags.HideAndDontSave
            };
            _outlineMat.SetColor(PropColor, outlineColor);
            _outlineMat.SetFloat(PropWidth, outlineWidth);
        }

        private void OnDestroy()
        {
            DisableStandard();
            if (_outlineMat != null)
            {
                Destroy(_outlineMat);
                _outlineMat = null;
            }
        }
    }
}
