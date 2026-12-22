using System.Collections.Generic;
using Fusion;
using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Interaction
{
    public enum AnimationControlMode
    {
        BoolParameter,
        TriggerParameter,
        PlayStateName
    }

    [SelectionBase]
    public class CabinetDrawerInteractable : NetworkInteractableObject, ILocalClientInteractable
    {
        [Header("Animation Component")]
        [SerializeField] private Animator animator;
        [SerializeField] private Animation legacyAnimation;

        [Header("Animator Parameters")]
        [SerializeField] private AnimationControlMode controlMode = AnimationControlMode.BoolParameter;
        [SerializeField] private string boolParamName = "IsOpen";
        [SerializeField] private string openActionName = "Open";
        [SerializeField] private string closeActionName = "Close";

        [Header("Audio & Game Effects")]
        [SerializeField] private AudioClip openSound;
        [SerializeField] private AudioClip closeSound;
        [Range(0f, 1f)]
        [SerializeField] private float soundVolume = 0.8f;
        [SerializeField] private float noiseRadius = 15f;

        [Header("Item Protection")]
        [SerializeField] private bool disableInnerCollidersWhenClosed = true;
        [SerializeField] private List<Collider> innerItemColliders = new();

        [Networked] public NetworkBool NetworkedIsOpen { get; set; }
        [Networked] public NetworkBool NetworkedTopOpen { get; set; }
        [Networked] public NetworkBool NetworkedBottomOpen { get; set; }

        private bool _localIsOpen;
        private bool _localTopOpen;
        private bool _localBottomOpen;
        private AudioSource _audioSource;
        private bool _lastAppliedState;
        private bool _lastAppliedTopOpen;
        private bool _lastAppliedBottomOpen;

        public Animator CurrentAnimator => animator;
        public AnimationControlMode ControlMode => controlMode;
        public string BoolParamName => boolParamName;
        public string OpenActionName => openActionName;
        public string CloseActionName => closeActionName;

        public bool IsOpen
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsOpen : _localIsOpen;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (HasStateAuthority)
                        NetworkedIsOpen = value;
                }
                else
                {
                    _localIsOpen = value;
                }
            }
        }

        private bool TopOpen
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedTopOpen : _localTopOpen;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (HasStateAuthority)
                        NetworkedTopOpen = value;
                }
                else
                {
                    _localTopOpen = value;
                }
            }
        }

        private bool BottomOpen
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedBottomOpen : _localBottomOpen;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (HasStateAuthority)
                        NetworkedBottomOpen = value;
                }
                else
                {
                    _localBottomOpen = value;
                }
            }
        }

        private bool HasDualDrawers =>
            animator != null && HasAnimatorParameter(animator, "TopOpen") && HasAnimatorParameter(animator, "BottomOpen");

        private void Awake()
        {
            interactionType = InteractType.Instant;
            if (maxInteractionDistance < 3.2f)
                maxInteractionDistance = 3.2f;

            if (animator == null) animator = GetComponent<Animator>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (legacyAnimation == null) legacyAnimation = GetComponent<Animation>();
            if (legacyAnimation == null) legacyAnimation = GetComponentInChildren<Animation>();

            if (Application.isPlaying)
                _audioSource = GetComponent<AudioSource>();

            EnsureInteractionCollider();

            ApplyAnimationState(IsOpen, force: true);
            UpdateInnerItemColliders(IsOpen);
        }

        public override void Spawned()
        {
            base.Spawned();
            if (animator == null) animator = GetComponent<Animator>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            ApplyAnimationState(IsOpen, force: true);
        }

        private void Update()
        {
            if (Object == null || !Object.IsValid)
                SyncDrawerVisuals();
        }

        public override void Render()
        {
            base.Render();
            if (Object != null && Object.IsValid)
                SyncDrawerVisuals();
        }

        private void SyncDrawerVisuals()
        {
            if (HasDualDrawers)
            {
                bool topChanged = _lastAppliedTopOpen != TopOpen;
                bool bottomChanged = _lastAppliedBottomOpen != BottomOpen;
                if (topChanged || bottomChanged)
                    ApplyDualDrawerState(TopOpen, BottomOpen, topChanged, bottomChanged, force: false);
            }
            else if (_lastAppliedState != IsOpen)
            {
                ApplyAnimationState(IsOpen, force: false);
            }
        }

        public void ApplyAnimationState(bool open, bool force = false)
        {
            if (HasDualDrawers)
            {
                bool top = force ? TopOpen : open;
                bool bottom = force ? BottomOpen : open;
                ApplyDualDrawerState(top, bottom, top != _lastAppliedTopOpen, bottom != _lastAppliedBottomOpen, force);
                return;
            }

            bool changed = _lastAppliedState != open;
            _lastAppliedState = open;

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                switch (controlMode)
                {
                    case AnimationControlMode.BoolParameter:
                        if (!string.IsNullOrEmpty(boolParamName) && HasAnimatorParameter(animator, boolParamName))
                            animator.SetBool(boolParamName, open);
                        break;

                    case AnimationControlMode.TriggerParameter:
                        string trigger = open ? openActionName : closeActionName;
                        if (!string.IsNullOrEmpty(trigger))
                            animator.SetTrigger(trigger);
                        break;

                    case AnimationControlMode.PlayStateName:
                        string state = open ? openActionName : closeActionName;
                        if (!string.IsNullOrEmpty(state))
                            animator.Play(state, 0, 0f);
                        break;
                }
            }

            if (legacyAnimation != null)
            {
                string clipName = open ? openActionName : closeActionName;
                if (!string.IsNullOrEmpty(clipName) && legacyAnimation[clipName] != null)
                    legacyAnimation.Play(clipName);
            }

            if (!force && changed)
                PlaySound(open ? openSound : closeSound, soundVolume);

            UpdateInnerItemColliders(open);
        }

        private void ApplyDualDrawerState(bool topOpen, bool bottomOpen, bool topChanged, bool bottomChanged, bool force)
        {
            _lastAppliedTopOpen = topOpen;
            _lastAppliedBottomOpen = bottomOpen;
            _lastAppliedState = topOpen || bottomOpen;

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetBool("TopOpen", topOpen);
                animator.SetBool("BottomOpen", bottomOpen);
                if (!string.IsNullOrEmpty(boolParamName) && HasAnimatorParameter(animator, boolParamName))
                    animator.SetBool(boolParamName, _lastAppliedState);
            }

            if (!force)
            {
                if (topChanged)
                    PlaySound(topOpen ? openSound : closeSound, soundVolume);
                else if (bottomChanged)
                    PlaySound(bottomOpen ? openSound : closeSound, soundVolume);
            }

            UpdateInnerItemColliders(_lastAppliedState);
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (HasDualDrawers)
            {
                if (IsAimingAtTopHalf(player))
                    return TopOpen ? "[E] Close Top Drawer" : "[E] Open Top Drawer";

                return BottomOpen ? "[E] Close Bottom Drawer" : "[E] Open Bottom Drawer";
            }

            return IsOpen ? "[E] Close Drawer" : "[E] Open Drawer";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (player == null) return false;

            var playerState = player.GetComponent<PlayerState>();
            if (playerState != null && playerState.IsIncapacitated) return false;

            Vector3 playerPos = player.transform.position;
            float minDist = Vector3.Distance(transform.position, playerPos);

            Collider[] colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                var c = colliders[i];
                if (c != null && c.enabled)
                {
                    Vector3 closest = (c is MeshCollider mc && !mc.convex) ? c.bounds.ClosestPoint(playerPos) : c.ClosestPoint(playerPos);
                    minDist = Mathf.Min(minDist, Vector3.Distance(closest, playerPos));
                }
            }

            return minDist <= Mathf.Max(maxInteractionDistance, 3.5f);
        }

        public void OnLocalInteract(PlayerController player)
        {
            bool aimTop = HasDualDrawers && IsAimingAtTopHalf(player);

            if (Object != null && Object.IsValid)
            {
                if (!HasStateAuthority)
                {
                    RPC_ToggleOpen(aimTop);
                    return;
                }
            }

            PlayerRef sourcePlayer = player != null && player.Object != null ? player.Object.InputAuthority : default;
            ToggleOpenInternal(aimTop, sourcePlayer);
        }

        public override void OnInteract(PlayerController player)
        {
            OnLocalInteract(player);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ToggleOpen(bool aimTop, RpcInfo info = default)
        {
            ToggleOpenInternal(aimTop, info.Source);
        }

        private void ToggleOpenInternal(bool aimTop, PlayerRef sourcePlayer)
        {
            if (HasDualDrawers)
            {
                bool newState;
                if (aimTop)
                {
                    newState = !TopOpen;
                    TopOpen = newState;
                }
                else
                {
                    newState = !BottomOpen;
                    BottomOpen = newState;
                }

                IsOpen = TopOpen || BottomOpen;
                SyncDrawerVisuals();

                if (Object != null && Object.IsValid && HasStateAuthority)
                    Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, noiseRadius, Outbreak.Game.NoiseType.DoorInteract, sourcePlayer);

                return;
            }

            IsOpen = !IsOpen;
            ApplyAnimationState(IsOpen, force: false);

            if (Object != null && Object.IsValid && HasStateAuthority)
                Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, noiseRadius, Outbreak.Game.NoiseType.DoorInteract, sourcePlayer);
        }

        private static readonly RaycastHit[] _aimRaycastBuffer = new RaycastHit[16];
        private Camera _cachedMainCamera;
        private Collider _cachedRootCollider;
        private Renderer _cachedChildRenderer;
        private bool _cachedComponentsResolved;

        private bool IsAimingAtTopHalf(PlayerController player)
        {
            Camera cam = _cachedMainCamera != null && _cachedMainCamera.isActiveAndEnabled
                ? _cachedMainCamera
                : (_cachedMainCamera = Camera.main);
            if (cam != null)
            {
                if (!_cachedComponentsResolved)
                {
                    _cachedComponentsResolved = true;
                    _cachedRootCollider = GetComponent<Collider>();
                    _cachedChildRenderer = GetComponentInChildren<Renderer>();
                }

                Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                if (_cachedRootCollider != null && _cachedRootCollider.Raycast(ray, out RaycastHit hit, 6f))
                    return hit.point.y >= _cachedRootCollider.bounds.center.y;

                int hitCount = Physics.RaycastNonAlloc(ray, _aimRaycastBuffer, 6f);
                bool result = true;
                for (int i = 0; i < hitCount; i++)
                {
                    var h = _aimRaycastBuffer[i];
                    if (h.transform != null && (h.transform.IsChildOf(transform) || h.transform == transform))
                    {
                        float centerY = _cachedChildRenderer != null ? _cachedChildRenderer.bounds.center.y : transform.position.y;
                        result = h.point.y >= centerY;
                        break;
                    }
                }
                if (hitCount > 0)
                    System.Array.Clear(_aimRaycastBuffer, 0, hitCount);
                return result;
            }
            return true;
        }

        private bool HasAnimatorParameter(Animator anim, string paramName)
        {
            if (anim == null || anim.runtimeAnimatorController == null || string.IsNullOrEmpty(paramName)) return false;
            foreach (var p in anim.parameters)
            {
                if (p.name == paramName) return true;
            }
            return false;
        }

        private void PlaySound(AudioClip clip, float vol)
        {
            if (clip == null) return;

            float sfxVolume = PlayerPrefs.GetFloat(AudioSettingsController.PREF_SFX_VOLUME, 1f);
            float finalVolume = Mathf.Clamp01(vol * sfxVolume);
            if (finalVolume <= 0.001f) return;

            if (_audioSource != null)
                _audioSource.PlayOneShot(clip, finalVolume);
            else
                AudioSource.PlayClipAtPoint(clip, transform.position, finalVolume);
        }

        private void UpdateInnerItemColliders(bool open)
        {
            if (!disableInnerCollidersWhenClosed) return;

            if (HasDualDrawers)
            {
                Transform topTr = transform.Find("Top-Drawer_3");
                Transform btmTr = transform.Find("Bottom-Drawer_0");

                if (topTr != null) SetItemCollidersInBranch(topTr, TopOpen);
                if (btmTr != null) SetItemCollidersInBranch(btmTr, BottomOpen);
            }
            else
            {
                SetItemCollidersInBranch(transform, open);
            }

            for (int i = 0; i < innerItemColliders.Count; i++)
            {
                var col = innerItemColliders[i];
                if (col != null)
                    col.enabled = open;
            }
        }

        private void SetItemCollidersInBranch(Transform branch, bool enabled)
        {
            if (branch == null) return;
            var pickups = branch.GetComponentsInChildren<ItemPickupInteractable>(true);
            foreach (var p in pickups)
            {
                if (p.gameObject != gameObject)
                {
                    Collider[] cols = p.GetComponentsInChildren<Collider>(true);
                    foreach (var c in cols)
                        c.enabled = enabled;
                }
            }
        }

        public void EnsureInteractionCollider()
        {
            Collider col = GetComponent<Collider>();
            if (col == null) col = GetComponentInChildren<Collider>();
            if (col == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                Renderer[] renderers = GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    Bounds b = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                        b.Encapsulate(renderers[i].bounds);
                    box.center = transform.InverseTransformPoint(b.center);
                    box.size = transform.InverseTransformVector(b.size);
                    box.size = new Vector3(Mathf.Abs(box.size.x), Mathf.Abs(box.size.y), Mathf.Abs(box.size.z));
                }
                else
                {
                    box.size = new Vector3(0.8f, 0.9f, 0.6f);
                    box.center = new Vector3(0f, 0.45f, 0f);
                }
            }
        }

        [ContextMenu("Thử Mở / Đóng (Test Animation)")]
        public void ToggleTestInEditor()
        {
            IsOpen = !IsOpen;
            TopOpen = IsOpen;
            BottomOpen = IsOpen;
            ApplyAnimationState(IsOpen, force: true);
        }

        [ContextMenu("Tự Động Tìm Animator")]
        public void AutoFindAnimator()
        {
            animator = GetComponent<Animator>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator == null) animator = GetComponentInParent<Animator>();

            legacyAnimation = GetComponent<Animation>();
            if (legacyAnimation == null) legacyAnimation = GetComponentInChildren<Animation>();
            if (legacyAnimation == null) legacyAnimation = GetComponentInParent<Animation>();
        }
    }
}
