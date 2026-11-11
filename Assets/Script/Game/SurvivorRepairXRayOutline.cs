using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace OUTBREAK.Game
{
    /// <summary>
    /// Viền đỏ xuyên tường (X-Ray Red Outline) hiển thị quanh nhân vật Survivor/DCA khi đang sửa máy móc.
    /// Cho phép chính người chơi nhìn thấy, đồng thời Infected nhìn thấy xuyên qua nhiều lớp tường.
    /// Thiết kế tối ưu hóa FPS: Khởi tạo/cache sẵn Renderers một lần duy nhất lúc Awake, 
    /// chỉ bật/tắt (enabled = true/false), không AddComponent/Destroy sinh GC trong runtime.
    /// Hỗ trợ gán trực tiếp Material và Renderers trên Inspector.
    /// </summary>
    public sealed class SurvivorRepairXRayOutline : MonoBehaviour
    {
        private const string ShellName = "__RepairXRayShell";
        private static readonly Color NeonRed = new Color(1f, 0.05f, 0.02f, 0.95f);

        [Header("Material Settings")]
        [Tooltip("Material viền đỏ xuyên tường. Nếu để trống, script sẽ tự động tạo từ Shader HDRP lúc khởi động.")]
        [SerializeField] private Material outlineMaterial;

        [Header("Manual Target Renderers (Optional)")]
        [Tooltip("Danh sách SkinnedMeshRenderer của nhân vật cần outline. Nếu để trống, script sẽ tự quét lúc Awake.")]
        [SerializeField] private List<SkinnedMeshRenderer> targetRenderers = new List<SkinnedMeshRenderer>();

        [Header("Outline Scale & Animation")]
        [SerializeField] private float baseScale = 1.035f;
        [SerializeField] private float pulseSpeed = 5f;
        [SerializeField] private float pulseAmount = 0.012f;

        private readonly List<SkinnedMeshRenderer> _shellRenderers = new List<SkinnedMeshRenderer>();
        private readonly List<Transform> _shellTransforms = new List<Transform>();
        private Material _runtimeMaterial;
        private bool _isInitialized;
        private bool _shown;

        public static void SetShown(GameObject host, bool shown)
        {
            if (host == null)
                return;

            SurvivorRepairXRayOutline shell = host.GetComponent<SurvivorRepairXRayOutline>();
            if (shell == null)
            {
                // Fallback nếu chưa gắn sẵn trên prefab
                shell = host.AddComponent<SurvivorRepairXRayOutline>();
            }

            if (shown)
                shell.Show();
            else
                shell.Hide();
        }

        private void Awake()
        {
            InitializeShells();
        }

        private void InitializeShells()
        {
            if (_isInitialized)
                return;

            _isInitialized = true;

            // 1. Chuẩn bị Material
            if (outlineMaterial != null)
            {
                _runtimeMaterial = new Material(outlineMaterial);
                // Đảm bảo luôn xuyên tường và hiển thị 2 mặt dù inspector không hiện ZTest
                if (_runtimeMaterial.HasProperty("_ZTestTransparent"))
                    _runtimeMaterial.SetFloat("_ZTestTransparent", (float)CompareFunction.Always);
                if (_runtimeMaterial.HasProperty("_TransparentZWrite"))
                    _runtimeMaterial.SetFloat("_TransparentZWrite", 0f);
                if (_runtimeMaterial.HasProperty("_CullMode"))
                    _runtimeMaterial.SetFloat("_CullMode", 0f);
                if (_runtimeMaterial.HasProperty("_DoubleSidedEnable"))
                    _runtimeMaterial.SetFloat("_DoubleSidedEnable", 1f);
                HDMaterial.ValidateMaterial(_runtimeMaterial);
            }
            else
            {
                _runtimeMaterial = CreateDefaultOutlineMaterial();
            }

            // 2. Lấy danh sách Target Renderers nếu chưa được kéo tay
            if (targetRenderers == null || targetRenderers.Count == 0)
            {
                targetRenderers = new List<SkinnedMeshRenderer>();
                foreach (SkinnedMeshRenderer skin in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (skin != null && skin.sharedMesh != null && skin.gameObject.name != ShellName)
                    {
                        targetRenderers.Add(skin);
                    }
                }
            }

            // 3. Khởi tạo sẵn các Shell Meshes (chỉ làm 1 lần, tắt sẵn)
            for (int i = 0; i < targetRenderers.Count; i++)
            {
                SkinnedMeshRenderer source = targetRenderers[i];
                if (source == null || source.sharedMesh == null)
                    continue;

                // Kiểm tra xem đã có shell cũ dưới renderer này chưa (tránh trùng lặp)
                Transform existingShell = source.transform.Find(ShellName);
                GameObject shellObject;
                SkinnedMeshRenderer skin;

                if (existingShell != null)
                {
                    shellObject = existingShell.gameObject;
                    skin = shellObject.GetComponent<SkinnedMeshRenderer>();
                }
                else
                {
                    shellObject = new GameObject(ShellName);
                    shellObject.layer = source.gameObject.layer;
                    shellObject.transform.SetParent(source.transform, false);
                    skin = shellObject.AddComponent<SkinnedMeshRenderer>();
                }

                skin.sharedMesh = source.sharedMesh;
                skin.bones = source.bones;
                skin.rootBone = source.rootBone;
                skin.localBounds = source.localBounds;
                skin.quality = source.quality;
                skin.updateWhenOffscreen = true;
                skin.sharedMaterial = _runtimeMaterial;
                skin.shadowCastingMode = ShadowCastingMode.Off;
                skin.receiveShadows = false;
                skin.lightProbeUsage = LightProbeUsage.Off;
                skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
                skin.enabled = false; // Tắt sẵn khi chưa sửa máy

                _shellRenderers.Add(skin);
                _shellTransforms.Add(shellObject.transform);
            }
        }

        private Material CreateDefaultOutlineMaterial()
        {
            Material mat = InfectedAbilityVisuals.CreateMaterial(NeonRed);
            if (mat != null)
            {
                if (mat.HasProperty("_SurfaceType"))
                {
                    mat.SetFloat("_SurfaceType", 1f); // Transparent
                    mat.SetFloat("_BlendMode", 0f);  // Alpha
                    mat.SetFloat("_TransparentZWrite", 0f);
                    mat.SetFloat("_ZTestTransparent", (float)CompareFunction.Always); // Xuyên tường
                    mat.SetFloat("_TransparentCullMode", 0f); // Double-sided
                    mat.SetFloat("_CullMode", 0f);
                    mat.SetFloat("_DoubleSidedEnable", 1f);
                    mat.SetFloat("_EmissiveExposureWeight", 0f);
                }

                if (mat.HasProperty("_EmissiveColor"))
                {
                    mat.SetColor("_EmissiveColor", NeonRed * 3.5f);
                }

                HDMaterial.ValidateMaterial(mat);
            }
            return mat;
        }

        public void Show()
        {
            if (!_isInitialized)
                InitializeShells();

            _shown = true;
            for (int i = 0; i < _shellRenderers.Count; i++)
            {
                if (_shellRenderers[i] != null)
                    _shellRenderers[i].enabled = true;
            }
        }

        public void Hide()
        {
            _shown = false;
            for (int i = 0; i < _shellRenderers.Count; i++)
            {
                if (_shellRenderers[i] != null)
                    _shellRenderers[i].enabled = false;
            }
        }

        private void Update()
        {
            if (!_shown || _shellTransforms.Count == 0)
                return;

            float pulse = Mathf.Sin(Time.time * pulseSpeed);
            float scale = baseScale + pulse * pulseAmount;
            Vector3 scaleVec = new Vector3(scale, scale, scale);

            for (int i = 0; i < _shellTransforms.Count; i++)
            {
                if (_shellTransforms[i] != null)
                    _shellTransforms[i].localScale = scaleVec;
            }
        }

        private void OnDisable()
        {
            Hide();
        }

        private void OnDestroy()
        {
            Hide();
            if (_runtimeMaterial != null)
            {
                Destroy(_runtimeMaterial);
                _runtimeMaterial = null;
            }
        }
    }
}
