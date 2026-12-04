using Fusion;
using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Interaction
{
    [SelectionBase]
    public class SingleDrawerInteractable : NetworkInteractableObject
    {
        [Header("Drawer Info")]
        [SerializeField] private string drawerName = "Drawer";

        [Header("Animation Binding")]
        [SerializeField] private Animator targetAnimator;
        [SerializeField] private string animatorBoolParam = "TopOpen";

        [Header("Audio & Effects")]
        [SerializeField] private AudioClip openSound;
        [SerializeField] private AudioClip closeSound;
        [Range(0f, 1f)]
        [SerializeField] private float soundVolume = 0.8f;
        [SerializeField] private float noiseRadius = 12f;

        [Header("Items In Drawer (Vật Phẩm Trong Khay)")]
        [SerializeField] private bool disableInnerItemsWhenClosed = true;
        [SerializeField] private Transform itemsContainer;
        [SerializeField] private bool attachDroppedItems = false;

        [Networked] public NetworkBool NetworkedIsOpen { get; set; }

        private bool _localIsOpen;
        private AudioSource _audioSource;
        private bool _lastAppliedState;

        public string DrawerName => drawerName;
        public string AnimatorBoolParam => animatorBoolParam;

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

        private void Awake()
        {
            interactionType = InteractType.Instant;
            if (maxInteractionDistance < 3.2f)
                maxInteractionDistance = 3.2f;

            if (itemsContainer == null)
                itemsContainer = transform;

            if (targetAnimator == null) targetAnimator = GetComponentInParent<Animator>();
            if (targetAnimator == null) targetAnimator = GetComponent<Animator>();

            if (Application.isPlaying)
                _audioSource = GetComponent<AudioSource>();

            EnsureDrawerCollider();

            ApplyAnimationState(IsOpen, force: true);
            UpdateInnerItemColliders(IsOpen);
        }

        public override void Spawned()
        {
            base.Spawned();
            if (targetAnimator == null) targetAnimator = GetComponentInParent<Animator>();
            if (targetAnimator == null) targetAnimator = GetComponent<Animator>();
            ApplyAnimationState(IsOpen, force: true);
        }

        private void Update()
        {
            if (Object == null || !Object.IsValid)
            {
                if (_lastAppliedState != IsOpen)
                    ApplyAnimationState(IsOpen, force: false);
            }
        }

        public override void Render()
        {
            base.Render();
            if (Object != null && Object.IsValid)
            {
                if (_lastAppliedState != IsOpen)
                    ApplyAnimationState(IsOpen, force: false);
            }
        }

        public void ApplyAnimationState(bool open, bool force = false)
        {
            bool changed = _lastAppliedState != open;
            _lastAppliedState = open;

            if (targetAnimator != null && targetAnimator.runtimeAnimatorController != null)
            {
                if (!string.IsNullOrEmpty(animatorBoolParam))
                    targetAnimator.SetBool(animatorBoolParam, open);
            }

            if (!force && changed)
                PlaySound(open ? openSound : closeSound, soundVolume);

            UpdateInnerItemColliders(open);
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            return IsOpen ? $"[E] Close {drawerName}" : $"[E] Open {drawerName}";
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
                if (c != null && c.enabled && !c.isTrigger)
                {
                    Vector3 closest = (c is MeshCollider mc && !mc.convex) ? c.bounds.ClosestPoint(playerPos) : c.ClosestPoint(playerPos);
                    minDist = Mathf.Min(minDist, Vector3.Distance(closest, playerPos));
                }
            }

            return minDist <= Mathf.Max(maxInteractionDistance, 3.5f);
        }

        public override void OnInteract(PlayerController player)
        {
            if (Object != null && Object.IsValid)
            {
                if (!HasStateAuthority)
                {
                    RPC_ToggleDrawer();
                    return;
                }
            }

            PlayerRef sourcePlayer = player != null && player.Object != null ? player.Object.InputAuthority : default;
            ToggleDrawerInternal(sourcePlayer);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ToggleDrawer(RpcInfo info = default)
        {
            ToggleDrawerInternal(info.Source);
        }

        private void ToggleDrawerInternal(PlayerRef sourcePlayer)
        {
            IsOpen = !IsOpen;
            ApplyAnimationState(IsOpen, force: false);

            if (Object != null && Object.IsValid && HasStateAuthority)
                Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, noiseRadius, Outbreak.Game.NoiseType.DoorInteract, sourcePlayer);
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

        public void UpdateInnerItemColliders(bool open)
        {
            if (!disableInnerItemsWhenClosed) return;

            Transform rootContainer = itemsContainer != null ? itemsContainer : transform;

            var itemPickups = rootContainer.GetComponentsInChildren<ItemPickupInteractable>(true);
            foreach (var item in itemPickups)
            {
                if (item.gameObject != gameObject)
                {
                    Collider[] itemCols = item.GetComponentsInChildren<Collider>(true);
                    foreach (var c in itemCols)
                        c.enabled = open;
                }
            }
        }

        private void OnCollisionEnter(Collision collision) => AttachItemIfDropped(collision.collider);

        private void OnTriggerEnter(Collider other) => AttachItemIfDropped(other);

        private void AttachItemIfDropped(Collider other)
        {
            if (!attachDroppedItems || !IsOpen || other == null) return;

            var itemPickup = other.GetComponentInParent<ItemPickupInteractable>();
            if (itemPickup != null && itemPickup.transform.parent != transform)
            {
                itemPickup.transform.SetParent(transform, true);

                var rb = itemPickup.GetComponent<Rigidbody>();
                if (rb != null)
                    rb.isKinematic = true;
            }
        }

        public void EnsureDrawerCollider()
        {
            Collider col = GetComponent<Collider>();
            if (col == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                Renderer r = GetComponent<Renderer>();
                if (r == null) r = GetComponentInChildren<Renderer>();
                if (r != null)
                {
                    box.center = transform.InverseTransformPoint(r.bounds.center);
                    box.size = transform.InverseTransformVector(r.bounds.size);
                    box.size = new Vector3(Mathf.Abs(box.size.x), Mathf.Abs(box.size.y), Mathf.Abs(box.size.z));
                }
                else
                {
                    box.size = new Vector3(0.7f, 0.25f, 0.5f);
                    box.center = new Vector3(0f, 0f, 0.1f);
                }
            }
        }

        [ContextMenu("Thử Mở / Đóng Khay Này")]
        public void ToggleTest()
        {
            IsOpen = !IsOpen;
            ApplyAnimationState(IsOpen, force: true);
        }

        [HideInInspector] [SerializeField] private Vector3 _originalLocalPos;
        [HideInInspector] [SerializeField] private bool _hasRecordedOriginalPos = false;
        [HideInInspector] [SerializeField] private bool _isEditorPulledOut = false;

        public bool IsEditorPulledOut => _isEditorPulledOut;

        public void EditorPullOut(float distance = 0.36f)
        {
            if (!_hasRecordedOriginalPos)
            {
                _originalLocalPos = transform.localPosition;
                _hasRecordedOriginalPos = true;
            }

            transform.localPosition = new Vector3(_originalLocalPos.x, _originalLocalPos.y, _originalLocalPos.z + distance);
            _isEditorPulledOut = true;
        }

        public void EditorPushIn()
        {
            if (_hasRecordedOriginalPos)
                transform.localPosition = _originalLocalPos;
            _isEditorPulledOut = false;
        }
    }
}
