using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OUTBREAK.Game
{
    public sealed class InfectedOutbreakShell : MonoBehaviour
    {
        private const string ShellName = "__OutbreakShell";
        private static readonly Color Amber = new Color(1f, 0.32f, 0.05f, 0.9f);

        private readonly List<Transform> _shells = new();
        private Material _material;
        private bool _shown;

        public static void SetShown(GameObject host, bool shown)
        {
            if (host == null)
                return;
            InfectedOutbreakShell shell = host.GetComponent<InfectedOutbreakShell>();
            if (!shown)
            {
                if (shell != null)
                    shell.Hide();
                return;
            }

            if (shell == null)
                shell = host.AddComponent<InfectedOutbreakShell>();
            shell.Show();
        }

        private void Show()
        {
            if (_shown && _shells.Count > 0)
                return;
            Hide();
            _shown = true;
            _material = InfectedAbilityVisuals.CreateMaterial(Amber);
            _material.SetFloat("_CullMode", 1f);
            _material.SetFloat("_TransparentCullMode", 1f);
            _material.SetFloat("_OpaqueCullMode", 1f);
            _material.SetFloat("_DoubleSidedEnable", 0f);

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
            if (!_shown)
                return;
            float scale = 1.04f + Mathf.Sin(Time.time * 6f) * 0.012f;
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
