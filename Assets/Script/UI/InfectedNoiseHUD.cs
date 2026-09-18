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
        [Header("UI References")]
        [Tooltip("Container (Panel) chứa các mũi tên chỉ hướng (nằm ở giữa màn hình)")]
        [SerializeField] private RectTransform indicatorContainer;
        [Tooltip("Prefab của mũi tên (Cần có RectTransform và Image mũi tên chỉ lên trên)")]
        [SerializeField] private GameObject indicatorPrefab;
        
        [Header("Settings")]
        [SerializeField] private float displayDuration = 3f;
        [SerializeField] private float indicatorRadius = 150f; // Khoảng cách từ tâm màn hình đến mũi tên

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
            // Tìm NetworkRunner trong scene
            var runner = FindAnyObjectByType<NetworkRunner>();
            if (runner == null || runner.LocalPlayer == PlayerRef.None)
            {
                Debug.LogWarning("[InfectedNoiseHUD] Không tìm thấy NetworkRunner hoặc LocalPlayer chưa sẵn sàng.");
                return false;
            }

            PlayerRole localRole = PlayerRoleRegistry.GetRole(runner.LocalPlayer);
            return localRole == PlayerRole.Infected;
        }

        private void ActivateEcholocationVision()
        {
            if (echolocationWhiteMaterial == null || echolocationBlackMaterial == null) 
            {
                Debug.LogWarning("[InfectedNoiseHUD] Chưa gán đủ Material Đen và Trắng cho Echolocation!");
                return;
            }
            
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
            if (indicatorPrefab == null || indicatorContainer == null)
            {
                Debug.LogWarning("[InfectedNoiseHUD] Chưa gán Prefab hoặc Container trong Inspector!");
                return;
            }

            // Kích hoạt hiệu ứng Radar viền đỏ tại vị trí tiếng ồn
            if (echolocationRedMaterial != null)
            {
                StartCoroutine(NoiseOutlinePulse(noiseEvent.Position, noiseEvent.Intensity));
            }

            GameObject indicatorObj = Instantiate(indicatorPrefab, indicatorContainer);
            RectTransform indicatorRect = indicatorObj.GetComponent<RectTransform>();
            Image indicatorImage = indicatorObj.GetComponent<Image>();

            if (indicatorImage != null)
            {
                switch (noiseEvent.Type)
                {
                    case NoiseType.GeneratorRepairing:
                        indicatorImage.color = Color.yellow;
                        break;
                    case NoiseType.GeneratorFail:
                    case NoiseType.GeneratorComplete:
                        indicatorImage.color = Color.red;
                        break;
                    case NoiseType.DoorInteract:
                        indicatorImage.color = new Color(1f, 0.5f, 0f); // Cam
                        break;
                }
            }

            StartCoroutine(ShowIndicatorCoroutine(indicatorRect, noiseEvent.Position, displayDuration));
        }

        private IEnumerator ShowIndicatorCoroutine(RectTransform indicatorRect, Vector3 targetWorldPos, float duration)
        {
            float timer = 0f;
            CanvasGroup canvasGroup = indicatorRect.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = indicatorRect.gameObject.AddComponent<CanvasGroup>();

            while (timer < duration)
            {
                timer += Time.deltaTime;
                
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    // Hướng nhìn của Camera
                    Vector3 camForward = mainCam.transform.forward;
                    camForward.y = 0;
                    camForward.Normalize();

                    // Hướng từ Camera đến vị trí phát ra tiếng động
                    Vector3 dirToTarget = (targetWorldPos - mainCam.transform.position);
                    dirToTarget.y = 0;
                    dirToTarget.Normalize();

                    // Góc giữa hướng nhìn và mục tiêu
                    float angle = Vector3.SignedAngle(camForward, dirToTarget, Vector3.up);

                    // Xoay mũi tên (-angle vì trong UI 2D xoay âm = cùng chiều kim đồng hồ)
                    indicatorRect.localEulerAngles = new Vector3(0, 0, -angle);
                    
                    // Di chuyển mũi tên ra xa tâm màn hình một chút
                    float rad = (90f - angle) * Mathf.Deg2Rad; 
                    float x = Mathf.Cos(rad) * indicatorRadius;
                    float y = Mathf.Sin(rad) * indicatorRadius;
                    indicatorRect.anchoredPosition = new Vector2(x, y);

                    // Fade out từ từ ở 1 giây cuối
                    if (duration - timer < 1f)
                    {
                        canvasGroup.alpha = (duration - timer);
                    }
                }

                yield return null;
            }

            Destroy(indicatorRect.gameObject);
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
