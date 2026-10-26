using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace OUTBREAK.Game
{
    /// <summary>
    /// Viền đỏ xuyên tường (X-Ray Red Outline) hiển thị quanh nhân vật Survivor/DCA khi đang sửa máy móc.
    /// Cho phép chính người chơi nhìn thấy, đồng thời Infected nhìn thấy xuyên qua nhiều lớp tường.
    /// Kỹ thuật Skinned Shell bám sát theo hoạt ảnh nhân vật trong HDRP DirectX 12.
    /// </summary>
    public sealed class SurvivorRepairXRayOutline : MonoBehaviour
    {
        private const string ShellName = "__RepairXRayShell";
        private static readonly Color NeonRed = new Color(1f, 0.05f, 0.02f, 0.95f);

        private readonly List<Transform> _shells = new List<Transform>();
        private Material _material;
        private bool _shown;

        public static void SetShown(GameObject host, bool shown)
        {
            if (host == null)
                return;

            SurvivorRepairXRayOutline shell = host.GetComponent<SurvivorRepairXRayOutline>();
            if (!shown)
            {
                if (shell != null)
                    shell.Hide();
                return;
            }

            if (shell == null)
                shell = host.AddComponent<SurvivorRepairXRayOutline>();

            shell.Show();
        }

        private void Show()
        {
            if (_shown && _shells.Count > 0)
                return;

            Hide();
            _shown = true;

            // Tạo Material HDRP/Unlit chuẩn gốc của dự án
            _material = InfectedAbilityVisuals.CreateMaterial(NeonRed);
            if (_material != null)
            {
                // Cấu hình xuyên tường 100% trong HDRP
                if (_material.HasProperty("_SurfaceType"))
                {
                    _material.SetFloat("_SurfaceType", 1f); // Transparent
                    _material.SetFloat("_BlendMode", 0f);  // Alpha
                    _material.SetFloat("_TransparentZWrite", 0f);
                    _material.SetFloat("_ZTestTransparent", (float)CompareFunction.Always); // Xuyên tường
                    _material.SetFloat("_TransparentCullMode", 0f); // Double-sided
                    _material.SetFloat("_CullMode", 0f);
                    _material.SetFloat("_DoubleSidedEnable", 1f);
                    _material.SetFloat("_EmissiveExposureWeight", 0f);
                }

                if (_material.HasProperty("_EmissiveColor"))
                {
                    _material.SetColor("_EmissiveColor", NeonRed * 3.5f);
                }

                HDMaterial.ValidateMaterial(_material);
            }

            foreach (SkinnedMeshRenderer source in GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                if (source == null || !source.enabled || source.sharedMesh == null || source.gameObject.name == ShellName)
                    continue;

                GameObject shellObject = new GameObject(ShellName);
                shellObject.layer = source.gameObject.layer;
                shellObject.transform.SetParent(source.transform, false);

                SkinnedMeshRenderer skin = shellObject.AddComponent<SkinnedMeshRenderer>();
                skin.sharedMesh = source.sharedMesh;
                skin.bones = source.bones;
                skin.rootBone = source.rootBone;
                skin.localBounds = source.localBounds;
                skin.quality = source.quality;
                skin.updateWhenOffscreen = true;
                skin.sharedMaterial = _material;
                skin.shadowCastingMode = ShadowCastingMode.Off;
                skin.receiveShadows = false;
                skin.lightProbeUsage = LightProbeUsage.Off;
                skin.reflectionProbeUsage = ReflectionProbeUsage.Off;

                _shells.Add(shellObject.transform);
            }
        }

        private void Update()
        {
            if (!_shown || _shells.Count == 0)
                return;

            // Hiệu ứng nhấp nháy / xung nhịp nhẹ quanh thân nhân vật
            float pulse = Mathf.Sin(Time.time * 5f);
            float scale = 1.035f + pulse * 0.012f;

            for (int i = 0; i < _shells.Count; i++)
            {
                if (_shells[i] != null)
                    _shells[i].localScale = new Vector3(scale, scale, scale);
            }
        }

        private void OnDestroy()
        {
            Hide();
        }

        private void OnDisable()
        {
            Hide();
        }

        private void Hide()
        {
            _shown = false;
            for (int i = 0; i < _shells.Count; i++)
            {
                if (_shells[i] != null)
                    Destroy(_shells[i].gameObject);
            }
            _shells.Clear();

            if (_material != null)
            {
                Destroy(_material);
                _material = null;
            }
        }
    }
}
