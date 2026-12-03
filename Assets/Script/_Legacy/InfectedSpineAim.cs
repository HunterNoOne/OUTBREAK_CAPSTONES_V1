using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace Outbreak.Infected
{
    /// <summary>
    /// Lúc Infected đánh thường: bẻ thân trên (các xương Spine) theo góc ngẩng / cúi của camera,
    /// để cú vung tay luôn đi theo hướng nhìn — ngẩng camera lên thì đánh lên, cúi xuống thì đánh xuống.
    /// Chạy sau Animator (LateUpdate) và trước PlayerCamera.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class InfectedSpineAim : NetworkBehaviour
    {
        [Tooltip("Tên state đánh thường trong layer thân trên của Animator")]
        [SerializeField] private string attackStateName = "Attack";
        [SerializeField] private string upperBodyLayerName = "Upper Body Attack";

        [Tooltip("Góc ngẩng tối đa (độ)")]
        [SerializeField, Range(0f, 89f)] private float maxLookUp = 60f;
        [Tooltip("Góc cúi tối đa (độ) — để thấp hơn để thân không che camera")]
        [SerializeField, Range(0f, 89f)] private float maxLookDown = 35f;
        [Tooltip("Thời gian bật / tắt bẻ thân (giây)")]
        [SerializeField, Min(0.01f)] private float blendTime = 0.12f;

        [Networked] private float AimPitch { get; set; }

        private static readonly string[] SpineBoneNames =
        {
            "mixamorig:Spine", "mixamorig:Spine1", "mixamorig:Spine2",
        };

        private Animator _animator;
        private int _upperBodyLayer = -1;
        private int _attackStateHash;
        private readonly List<Transform> _spineBones = new List<Transform>();
        private float _weight;

        public override void Spawned()
        {
            _attackStateHash = Animator.StringToHash(attackStateName);
            BindAnimator();
        }

        public override void FixedUpdateNetwork()
        {
            // Host ghi góc ngẩng để máy khác cũng thấy Infected đánh theo hướng nhìn
            if (HasStateAuthority && GetInput(out NetworkInputData input))
                AimPitch = input.Pitch;
        }

        private void LateUpdate()
        {
            if (Object == null || !Object.IsValid) return;

            Animator active = InfectedAnimatorResolver.Find(gameObject, true);
            if (active != _animator) BindAnimator();
            if (_animator == null || _spineBones.Count == 0) return;

            bool attacking = IsAttacking();
            _weight = Mathf.MoveTowards(_weight, attacking ? 1f : 0f, Time.deltaTime / blendTime);
            if (_weight <= 0f) return;

            float pitch = GetPitch();
            pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, pitch), -maxLookUp, maxLookDown) * _weight;

            // Chia đều góc cho các đốt sống, xoay quanh trục ngang của thân
            float perBone = pitch / _spineBones.Count;
            Vector3 axis = transform.right;
            foreach (Transform bone in _spineBones)
                bone.rotation = Quaternion.AngleAxis(perBone, axis) * bone.rotation;
        }

        private float GetPitch()
        {
            // Máy đang điều khiển dùng góc camera ngay frame này cho khỏi trễ
            if (HasInputAuthority && Runner != null && PlayerCamera.CurrentPitchs.TryGetValue(Runner, out float local))
                return local;
            return AimPitch;
        }

        private bool IsAttacking()
        {
            if (_upperBodyLayer < 0) return false;
            if (_animator.GetCurrentAnimatorStateInfo(_upperBodyLayer).shortNameHash == _attackStateHash)
                return true;
            return _animator.IsInTransition(_upperBodyLayer)
                   && _animator.GetNextAnimatorStateInfo(_upperBodyLayer).shortNameHash == _attackStateHash;
        }

        private void BindAnimator()
        {
            _animator = InfectedAnimatorResolver.Find(gameObject, true);
            _spineBones.Clear();
            _upperBodyLayer = -1;
            if (_animator == null) return;

            _upperBodyLayer = _animator.GetLayerIndex(upperBodyLayerName);
            foreach (string boneName in SpineBoneNames)
            {
                Transform bone = FindDeep(_animator.transform, boneName);
                if (bone != null) _spineBones.Add(bone);
            }
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                Transform found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
