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

        private void OnEnable()
        {
            NoiseManager.OnNoiseReceived += HandleNoiseReceived;
            RefreshRendererList();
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
            List<Renderer> nearbyRenderers = new List<Renderer>();
            List<Material> pulseMaterials = new List<Material>();

            foreach (var r in allRenderers)
            {
                if (r == null) continue;
                if (Vector3.Distance(r.transform.position, position) <= noiseOutlineRadius)
                {
                    nearbyRenderers.Add(r);

                    Material redMatInstance = new Material(echolocationRedMaterial);
                    pulseMaterials.Add(redMatInstance);

                    Material[] mats = r.materials;
                    var newMats = new Material[mats.Length + 1];
                    for (int i = 0; i < mats.Length; i++) newMats[i] = mats[i];
                    newMats[mats.Length] = redMatInstance;
                    r.materials = newMats;
                }
            }

            float timer = 0f;
            Color baseColor = echolocationRedMaterial.HasProperty("_OutlineColor")
                ? echolocationRedMaterial.GetColor("_OutlineColor")
                : Color.red;

            while (timer < noisePulseDuration)
            {
                timer += Time.deltaTime;
                float alpha = Mathf.Lerp(intensity, 0f, timer / noisePulseDuration);

                Color c = baseColor;
                c.a = alpha;

                foreach (var m in pulseMaterials)
                {
                    if (m != null && m.HasProperty("_OutlineColor"))
                        m.SetColor("_OutlineColor", c);
                }

                yield return null;
            }

            for (int i = 0; i < nearbyRenderers.Count; i++)
            {
                var r = nearbyRenderers[i];
                var matToRemove = pulseMaterials[i];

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
