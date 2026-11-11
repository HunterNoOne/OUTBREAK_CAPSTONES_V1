using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Outbreak.Interaction
{

    [DisallowMultipleComponent]
    public class InteractableOutline : MonoBehaviour
    {
        // ── Inspector ──────────────────────────────────────────────────
        [Header("Outline Appearance")]
        [SerializeField] private Color  outlineColor = Color.white;
        [SerializeField, Range(0.001f, 0.05f)] private float outlineWidth = 0.012f;

        [Header("Pulse Animation")]
        [Tooltip("Tốc độ nhấp nháy theo sin wave. 0 = tắt pulse.")]
        [SerializeField, Range(0f, 10f)] private float pulseSpeed     = 2.5f;
        [Tooltip("Biên độ thay đổi độ rộng outline (0 = tĩnh, 0.5 = nháy rõ)")]
        [SerializeField, Range(0f, 0.8f)] private float pulseIntensity = 0.35f;

        // ── Runtime ────────────────────────────────────────────────────
        private Renderer[]             _renderers;
        private readonly List<GameObject> _outlineGOs = new();
        private Material               _outlineMat;
        private bool                   _active;

        // ── Pipeline detection ─────────────────────────────────────────
        private enum Pipeline { BuiltIn, URP, HDRP }
        private Pipeline _pipeline;

        // ── HDRP layer state ───────────────────────────────────────────
        private const  string HdrpLayer       = "OutlineHDRP";
        private        int[]  _originalLayers;   // lưu layer gốc của từng renderer

        // ── Shader ────────────────────────────────────────────────────
        private const string ShaderName = "Outbreak/InteractableOutline";

        // Cached shader property IDs (tránh string lookup mỗi frame)
        private static readonly int PropColor = Shader.PropertyToID("_OutlineColor");
        private static readonly int PropWidth = Shader.PropertyToID("_OutlineWidth");

        // ─────────────────────────────────────────────────────────────────
        private void Awake()
        {
            _renderers = CollectOwnRenderers();
            _pipeline  = DetectPipeline();
        }

        /// <summary>Renderer con, bỏ qua phần thuộc interactable lồng bên trong (chúng có outline riêng).</summary>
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

        // ─────────────────────────────────────────────────────────────────
        private void Update()
        {
            // Pulse animation: điều chỉnh OutlineWidth theo sin wave mỗi frame
            if (!_active || _outlineMat == null || pulseSpeed <= 0f) return;

            float t     = Mathf.Sin(Time.time * pulseSpeed) * 0.5f + 0.5f; // [0, 1]
            float width = Mathf.Lerp(outlineWidth * (1f - pulseIntensity),
                                     outlineWidth * (1f + pulseIntensity), t);
            _outlineMat.SetFloat(PropWidth, width);
        }

        // ── Public API ────────────────────────────────────────────────
        /// <summary>Bật hiệu ứng outline. Không làm gì nếu đang bật rồi.</summary>
        public void EnableOutline()
        {
            if (_active) return;
            _active = true;

            EnableStandard();
        }

        /// <summary>Tắt hiệu ứng outline. Không làm gì nếu đang tắt rồi.</summary>
        public void DisableOutline()
        {
            if (!_active) return;
            _active = false;

            DisableStandard();
        }

        // ── Standard Outline Pass ─────────────────────────────────────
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
                // Renderer đang ẩn (vd. phiếu công thức đã nhặt vào túi) → không vẽ "bóng" outline của nó.
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;

                Mesh mesh = GetMesh(r);
                if (mesh == null) continue;

                // Tạo child GameObject chỉ để render outline pass
                var go = new GameObject("__OutlinePass__")
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    layer     = r.gameObject.layer
                };
                go.transform.SetParent(r.transform, worldPositionStays: false);

                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;

                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial      = _outlineMat;
                mr.shadowCastingMode   = ShadowCastingMode.Off;
                mr.receiveShadows      = false;
                mr.lightProbeUsage     = LightProbeUsage.Off;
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

        /// <summary>
        /// Lấy Mesh từ renderer. Với SkinnedMeshRenderer bake mesh hiện tại một lần.
        /// </summary>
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
                name      = "InteractableOutline_Runtime",
                hideFlags = HideFlags.HideAndDontSave
            };
            _outlineMat.SetColor(PropColor, outlineColor);
            _outlineMat.SetFloat(PropWidth, outlineWidth);
        }

        // ── HDRP (layer-swap → Custom Pass picks up) ──────────────────
        private void EnableHDRP()
        {
            int layerId = LayerMask.NameToLayer(HdrpLayer);
            if (layerId < 0)
            {
                Debug.LogWarning(
                    $"[InteractableOutline] HDRP mode: Layer '{HdrpLayer}' chưa tồn tại.\n" +
                    "Tạo layer này trong Edit > Project Settings > Tags & Layers,\n" +
                    "sau đó thêm Custom Pass Volume (DrawRenderers) vào scene để render layer đó.\n" +
                    "Fallback về Standard mode.");
                EnableStandard();
                return;
            }

            // Lưu layer gốc, chuyển sang OutlineHDRP để Custom Pass pick up
            _originalLayers = new int[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                _originalLayers[i] = _renderers[i].gameObject.layer;
                SetLayerRecursive(_renderers[i].gameObject, layerId);
            }
        }

        private void DisableHDRP()
        {
            if (_originalLayers == null) { DisableStandard(); return; }

            for (int i = 0; i < _renderers.Length && i < _originalLayers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                SetLayerRecursive(_renderers[i].gameObject, _originalLayers[i]);
            }
            _originalLayers = null;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursive(child.gameObject, layer);
        }

        // ── Pipeline detection ────────────────────────────────────────
        private static Pipeline DetectPipeline()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp == null) return Pipeline.BuiltIn;

            string typeName = rp.GetType().FullName;
            if (typeName.Contains("HighDefinition")) return Pipeline.HDRP;
            if (typeName.Contains("Universal"))      return Pipeline.URP;
            return Pipeline.BuiltIn;
        }

        // ─────────────────────────────────────────────────────────────────
        private void OnDestroy()
        {
            // Dọn dẹp outline GameObjects và material instance
            DisableStandard();
            if (_outlineMat != null)
            {
                Destroy(_outlineMat);
                _outlineMat = null;
            }
        }
    }
}


