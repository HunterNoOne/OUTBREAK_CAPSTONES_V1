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
        [Header("Echolocation Vision")]
        [Tooltip("Material màu đen hoàn toàn để che khuất vật thể (Shader Unlit/Color - Đen)")]
        [SerializeField] private Material echolocationBlackMaterial;
        [Tooltip("Material màu trắng mờ luôn hiển thị")]
        [SerializeField] private Material echolocationWhiteMaterial;
        [Tooltip("Material màu đỏ sáng lên khi có tiếng ồn")]
        [SerializeField] private Material echolocationRedMaterial;
        [SerializeField] private float noisePulseDuration = 2f;
        [SerializeField] private float noiseOutlineRadius = 15f;

        private List<Renderer> allRenderers = new List<Renderer>();
        private Dictionary<Renderer, Material[]> originalMaterials = new Dictionary<Renderer, Material[]>();
        private CameraClearFlags oldClearFlags;
        private Color oldBackgroundColor;
        private Material oldSkybox;
        private Color oldAmbientLight;
        private bool oldFog;
        private Color oldFogColor;

        private void OnEnable()
        {
            NoiseManager.OnNoiseReceived += HandleNoiseReceived;

            // Chỉ kích hoạt Echolocation Vision nếu local player là Infected
            if (IsLocalPlayerInfected())
            {
                ActivateEcholocationVision();
            }
        }

        private void OnDisable()
        {
            NoiseManager.OnNoiseReceived -= HandleNoiseReceived;
            DeactivateEcholocationVision();
        }

        /// <summary>
        /// Kiểm tra xem local player hiện tại có role Infected không.
        /// </summary>
        private bool IsLocalPlayerInfected()
        {
            PlayerState localPlayer = PlayerState.FindLocalPlayer();
            return localPlayer != null && localPlayer.IsInfected;
        }

        private bool _visionActive;
        private float _nextRoleCheck;

        private void Update()
        {
            if (Time.unscaledTime < _nextRoleCheck) return;
            _nextRoleCheck = Time.unscaledTime + 0.5f;
            bool infected = IsLocalPlayerInfected();
            if (infected && !_visionActive) ActivateEcholocationVision();
            else if (!infected && _visionActive) DeactivateEcholocationVision();
        }
        private void ActivateEcholocationVision()
        {
            if (echolocationWhiteMaterial == null || echolocationBlackMaterial == null) 
            {
                Debug.LogWarning("[InfectedNoiseHUD] Chưa gán đủ Material Đen và Trắng cho Echolocation!");
                return;
            }
            
            _visionActive = true;
            allRenderers.Clear();
            originalMaterials.Clear();

            // Gom toàn bộ renderers trong scene
            var meshRenderers     = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            var skinnedRenderers  = FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None);
            allRenderers.AddRange(meshRenderers);
            allRenderers.AddRange(skinnedRenderers);

            // Lấy danh sách NetworkObject của các player KHÔNG phải Infected (DCA/Survivor)
            // để bỏ qua khi apply shader, tránh làm ảnh hưởng renderer của họ.
            var survivorRoots = GetSurvivorPlayerRoots();

            foreach (var r in allRenderers)
            {
                if (r == null) continue;
                if (r.gameObject.layer == LayerMask.NameToLayer("UI")) continue;

                // Bỏ qua renderer thuộc về Survivor / DCA player
                if (IsBelongToSurvivor(r.transform, survivorRoots)) continue;

                Material[] mats = r.materials;
                originalMaterials[r] = mats; // Lưu lại material gốc

                var newMats = new Material[mats.Length + 1];
                for (int i = 0; i < mats.Length; i++)
                {
                    newMats[i] = echolocationBlackMaterial; // Xóa texture, tô đen hoàn toàn
                }
                newMats[mats.Length] = echolocationWhiteMaterial; // Chỉ hiện viền trắng
                r.materials = newMats;
            }

            // Làm đen nền trời (Skybox)
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                oldClearFlags = mainCam.clearFlags;
                oldBackgroundColor = mainCam.backgroundColor;
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = Color.black;
            }

            oldSkybox = RenderSettings.skybox;
            RenderSettings.skybox = null; // Tắt hẳn Skybox để không bị chói do mặt trời

            oldAmbientLight = RenderSettings.ambientLight;
            RenderSettings.ambientLight = Color.black;

            oldFog = RenderSettings.fog;
            oldFogColor = RenderSettings.fogColor;
            RenderSettings.fog = true;
            RenderSettings.fogColor = Color.black;
        }

        private void DeactivateEcholocationVision()
        {
            if (!_visionActive) return;
            _visionActive = false;
            foreach (var r in allRenderers)
            {
                if (r == null) continue;
                
                // Khôi phục lại material gốc
                if (originalMaterials.TryGetValue(r, out Material[] origMats))
                {
                    r.materials = origMats;
                }
            }
            allRenderers.Clear();
            originalMaterials.Clear();

            // Khôi phục lại nền trời
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = oldClearFlags;
                mainCam.backgroundColor = oldBackgroundColor;
            }

            RenderSettings.skybox = oldSkybox;
            RenderSettings.ambientLight = oldAmbientLight;
            RenderSettings.fog = oldFog;
            RenderSettings.fogColor = oldFogColor;
        }

        /// <summary>
        /// Trả về danh sách root Transform của các player có role KHÔNG phải Infected (DCA/Survivor).
        /// </summary>
        private List<Transform> GetSurvivorPlayerRoots()
        {
            var roots = new List<Transform>();
            var runner = FindAnyObjectByType<NetworkRunner>();
            if (runner == null) return roots;

            var allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var pc in allPlayers)
            {
                if (pc.Object == null) continue;
                PlayerRole role = PlayerRoleRegistry.GetRole(pc.Object.InputAuthority);
                if (role != PlayerRole.Infected)
                {
                    roots.Add(pc.transform);
                }
            }
            return roots;
        }

        /// <summary>
        /// Kiểm tra xem transform này có nằm trong hierarchy của một Survivor/DCA player không.
        /// </summary>
        private bool IsBelongToSurvivor(Transform t, List<Transform> survivorRoots)
        {
            foreach (var root in survivorRoots)
            {
                if (t == root || t.IsChildOf(root))
                    return true;
            }
            return false;
        }

        private void HandleNoiseReceived(NoiseEvent noiseEvent)
        {
            // Direction arrows are replaced by world pulses in InfectedAbilityHUD.
            if (_visionActive && IsLocalPlayerInfected() && echolocationRedMaterial != null)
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
            Color baseColor = echolocationRedMaterial.HasProperty("_OutlineColor") ? echolocationRedMaterial.GetColor("_OutlineColor") : Color.red;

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
                        {
                            newMats.Add(m);
                        }
                    }
                    r.materials = newMats.ToArray();
                }
                
                if (matToRemove != null) Destroy(matToRemove);
            }
        }
    }
}
