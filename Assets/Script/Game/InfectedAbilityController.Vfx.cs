using UnityEngine;

namespace OUTBREAK.Game
{
    public sealed partial class InfectedAbilityController
    {
        [Header("Skill VFX Prefabs")]
        [SerializeField] private InfectedVfxLibrary vfxLibrary;
        private InfectedVfxInstance _feverChargeFx, _trailChargeFx, _handLeftFx, _handRightFx, _outbreakChargeFx;
        private Animator _vfxAnimator;
        private Transform _leftHand, _rightHand;
        private bool _wasOutbreakFxActive;

        private InfectedVfxLibrary VfxLibrary
        {
            get
            {
                if (vfxLibrary == null) vfxLibrary = Resources.Load<InfectedVfxLibrary>("Effects/InfectedVfxLibrary");
                return vfxLibrary;
            }
        }

        private void ResolveVfxBones()
        {
            PlayerController player = GetComponent<PlayerController>();
            Animator animator = player != null ? player.InfectedVisualAnimator
                : Outbreak.Infected.InfectedAnimatorResolver.Find(gameObject, true);
            if (animator == _vfxAnimator) return;
            ReleaseFx(ref _feverChargeFx);
            ReleaseFx(ref _handLeftFx);
            ReleaseFx(ref _handRightFx);
            _vfxAnimator = animator;
            _leftHand = _rightHand = null;
            if (animator == null) return;
            foreach (Transform bone in animator.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name.EndsWith("LeftHand", System.StringComparison.OrdinalIgnoreCase)) _leftHand = bone;
                if (bone.name.EndsWith("RightHand", System.StringComparison.OrdinalIgnoreCase)) _rightHand = bone;
            }
        }

        private void UpdateSkillVfx()
        {
            InfectedVfxLibrary library = VfxLibrary;
            if (library == null) return;
            ResolveVfxBones();
            bool alive = _state != null && _state.IsNetworkReady && _state.IsInfected && !_state.IsIncapacitated;
            SetLoopFx(ref _feverChargeFx, library.feverCast, alive && FeverCasting,
                _rightHand != null ? _rightHand.position : transform.position + Vector3.up, _rightHand);
            SetLoopFx(ref _trailChargeFx, library.trailCharge, alive && Ready(TrailWindupTimer),
                transform.position + Vector3.up * 0.1f);
            SetLoopFx(ref _handLeftFx, library.paralysisHand, alive && ParalysisArmed && _leftHand != null,
                _leftHand != null ? _leftHand.position : transform.position, _leftHand);
            SetLoopFx(ref _handRightFx, library.paralysisHand, alive && ParalysisArmed && _rightHand != null,
                _rightHand != null ? _rightHand.position : transform.position, _rightHand);
            SetLoopFx(ref _outbreakChargeFx, library.outbreakCharge, alive && IsOutbreakWindingUp,
                transform.position + Vector3.up * 0.8f);
            bool active = alive && IsOutbreakActive;
            if (active && !_wasOutbreakFxActive)
                PlayVfxBurst(library.outbreakBurst, transform.position + Vector3.up * 0.7f);
            _wasOutbreakFxActive = active;
        }

        private void SetLoopFx(ref InfectedVfxInstance effect, GameObject prefab, bool active,
            Vector3 position, Transform anchor = null)
        {
            if (!active) { ReleaseFx(ref effect); return; }
            if (effect == null) effect = InfectedVfxInstance.Spawn(prefab, position, Quaternion.identity, anchor);
            if (effect != null) effect.transform.position = position;
        }

        private static void ReleaseFx(ref InfectedVfxInstance effect)
        {
            if (effect != null) effect.StopAndRelease();
            effect = null;
        }

        private void PlayVfxBurst(GameObject prefab, Vector3 position)
        {
            InfectedVfxInstance.Spawn(prefab, position, Quaternion.identity, oneShot: true);
        }

        private void ClearSkillVfx()
        {
            foreach (InfectedVfxInstance effect in new[] { _feverChargeFx, _trailChargeFx, _handLeftFx, _handRightFx, _outbreakChargeFx })
                if (effect != null) Destroy(effect.gameObject);
            _feverChargeFx = _trailChargeFx = _handLeftFx = _handRightFx = _outbreakChargeFx = null;
            _wasOutbreakFxActive = false;
            if (_trailVisuals != null)
                foreach (GameObject segment in _trailVisuals) if (segment != null) Destroy(segment);
            _trailVisuals = null;
        }

        [Fusion.Rpc(Fusion.RpcSources.StateAuthority, Fusion.RpcTargets.All)]
        private void RPC_PlayParalysisImpact(Vector3 position)
        {
            if (VfxLibrary != null) PlayVfxBurst(VfxLibrary.paralysisImpact, position);
        }
    }
}
