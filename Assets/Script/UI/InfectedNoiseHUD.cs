using UnityEngine;
using UnityEngine.UI;
using Outbreak.Game;
using OUTBREAK.Core;
using OUTBREAK.Game;
using Fusion;
using System.Collections;
using System.Collections.Generic;

namespace Outbreak.UI
{
    public class InfectedNoiseHUD : MonoBehaviour
    {
        [Header("Echolocation Noise Pulse")]
        [Tooltip("Material màu đỏ sáng lên khi có tiếng ồn")]
        [SerializeField] private Material echolocationRedMaterial;
        [SerializeField] private float noisePulseDuration = 2f;
        [SerializeField] private float noiseOutlineRadius = 15f;

        // Danh sách renderer hiện có trong scene (chỉ dùng cho pulse đỏ)
        private List<Renderer> allRenderers = new List<Renderer>();
        // ── FPS Opt: cache màu nền để không đọc property mỗi frame ──────────────────
        private Color _cachedBaseColor = Color.red;
        private bool _baseColorCached = false;
        // ── FPS Opt: danh sách reuse giảm GC alloc mỗi pulse ───────────────────────
        private readonly List<Renderer> _nearbyRenderers = new List<Renderer>();
        private readonly List<Material> _pulseMaterials = new List<Material>();

        private void OnEnable()
        {
            NoiseManager.OnNoiseReceived += HandleNoiseReceived;
            RefreshRendererList();
            // Cache màu một lần duy nhất
            if (!_baseColorCached && echolocationRedMaterial != null)
            {
                _cachedBaseColor = echolocationRedMaterial.HasProperty("_OutlineColor")
                    ? echolocationRedMaterial.GetColor("_OutlineColor")
                    : Color.red;
                _baseColorCached = true;
            }
        }

        private void OnDisable()
        {
            NoiseManager.OnNoiseReceived -= HandleNoiseReceived;
            allRenderers.Clear();
        }

        /// <summary>
        /// Cập nhật danh sách toàn bộ renderer trong scene để dùng cho pulse đỏ.
        /// </summary>
        private void RefreshRendererList()
        {
            allRenderers.Clear();
            allRenderers.AddRange(FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None));
            allRenderers.AddRange(FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None));
        }

        private bool IsLocalPlayerInfected()
        {
            PlayerState localPlayer = PlayerState.FindLocalPlayer();
            return localPlayer != null && localPlayer.IsInfected;
        }

        private void HandleNoiseReceived(NoiseEvent noiseEvent)
        {
            if (IsLocalPlayerInfected() && echolocationRedMaterial != null)
                StartCoroutine(NoiseOutlinePulse(noiseEvent.Position, noiseEvent.Intensity));
        }

        private IEnumerator NoiseOutlinePulse(Vector3 position, float intensity)
        {
            // ── FPS Opt: reuse list, không tạo new List mỗi lần pulse ────────────────
            _nearbyRenderers.Clear();
            _pulseMaterials.Clear();

            foreach (var r in allRenderers)
            {
                if (r == null) continue;
                if (Vector3.Distance(r.transform.position, position) <= noiseOutlineRadius)
                {
                    _nearbyRenderers.Add(r);

                    Material redMatInstance = new Material(echolocationRedMaterial);
                    _pulseMaterials.Add(redMatInstance);

                    Material[] mats = r.materials;
                    // ── FPS Opt: tái sử dụng mảng cũ thay vì new Material[] mỗi lần ──
                    var newMats = new Material[mats.Length + 1];
                    for (int i = 0; i < mats.Length; i++) newMats[i] = mats[i];
                    newMats[mats.Length] = redMatInstance;
                    r.materials = newMats;
                }
            }

            float timer = 0f;
            // ── FPS Opt: dùng màu đã cache, không đọc material property mỗi coroutine ──
            Color baseColor = _cachedBaseColor;

            while (timer < noisePulseDuration)
            {
                timer += Time.deltaTime;
                float alpha = Mathf.Lerp(intensity, 0f, timer / noisePulseDuration);

                Color c = baseColor;
                c.a = alpha;

                foreach (var m in _pulseMaterials)
                {
                    if (m != null && m.HasProperty("_OutlineColor"))
                        m.SetColor("_OutlineColor", c);
                }

                yield return null;
            }

            for (int i = 0; i < _nearbyRenderers.Count; i++)
            {
                var r = _nearbyRenderers[i];
                var matToRemove = _pulseMaterials[i];

                if (r != null && matToRemove != null)
                {
                    Material[] mats = r.materials;
                    List<Material> newMats = new List<Material>();
                    foreach (var m in mats)
                    {
                        if (m != null && m.GetInstanceID() != matToRemove.GetInstanceID())
                            newMats.Add(m);
                    }
                    r.materials = newMats.ToArray();
                }

                if (matToRemove != null) Destroy(matToRemove);
            }
        }
    }
}
