using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace Outbreak.Interaction
{
    /// <summary>
    /// Component gắn riêng trên từng ngăn kéo / khay đồ (ví dụ: Top-Drawer_3, Bottom-Drawer_0).
    /// Cho phép người chơi mở/đóng TỪNG KHAY RIÊNG BIỆT bằng phím [E].
    /// Đồ vật đặt bên trong khay sẽ trượt ra/vào theo khay và tự động bảo vệ khi đóng.
    /// </summary>
    [SelectionBase]
    public class SingleDrawerInteractable : NetworkInteractableObject
    {
        [Header("Drawer Info")]
        [Tooltip("Tên hiển thị khi người chơi nhắm vào (ví dụ: Ngăn Kéo Trên, Ngăn Kéo Dưới)")]
        [SerializeField] private string drawerName = "Drawer";

        [Header("Animation Binding")]
        [Tooltip("Animator chung của tủ đồ (nằm trên root armory_slider hoặc chính nó)")]
        [SerializeField] private Animator targetAnimator;

        [Tooltip("Tên tham số Bool trong Animator cho riêng ngăn này (ví dụ: TopOpen, BottomOpen)")]
        [SerializeField] private string animatorBoolParam = "TopOpen";

        [Header("Audio & Effects")]
        [Tooltip("Âm thanh khi kéo ngăn kéo ra")]
        [SerializeField] private AudioClip openSound;
        [Tooltip("Âm thanh khi đẩy ngăn kéo vào")]
        [SerializeField] private AudioClip closeSound;
        [Range(0f, 1f)]
        [SerializeField] private float soundVolume = 0.8f;

        [Tooltip("Bán kính phát tiếng động thu hút Infected khi mở ngăn kéo")]
        [SerializeField] private float noiseRadius = 12f;

        [Header("Items In Drawer (Vật Phẩm Trong Khay)")]
        [Tooltip("Tự động tắt Collider của vật phẩm bên trong khi khay đóng để người chơi không nhặt xuyên tủ")]
        [SerializeField] private bool disableInnerItemsWhenClosed = true;

        [Tooltip("Transform chứa các vật phẩm bên trong khay (mặc định là chính Transform này)")]
        [SerializeField] private Transform itemsContainer;

        [Tooltip("Khi vật phẩm rơi vào khay này, tự động gắn vào khay để trượt theo khay (Mặc định tắt)")]
        [SerializeField] private bool attachDroppedItems = false;

        [Networked] public NetworkBool NetworkedIsOpen { get; set; }

        private bool _localIsOpen = false;
        private AudioSource _audioSource;
        private bool _lastAppliedState = false;

        public string DrawerName => drawerName;
        public string AnimatorBoolParam => animatorBoolParam;

        public bool IsOpen
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsOpen : _localIsOpen;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (Runner != null && Runner.IsServer)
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
            {
                maxInteractionDistance = 3.2f;
            }

            if (itemsContainer == null)
            {
                itemsContainer = transform;
            }

            // Tự động tìm Animator trên tủ cha nếu chưa gán
            if (targetAnimator == null)
            {
                targetAnimator = GetComponentInParent<Animator>() ?? GetComponent<Animator>();
            }

            // Đảm bảo có AudioSource
            if (Application.isPlaying)
            {
                _audioSource = GetComponent<AudioSource>();
                if (_audioSource == null)
                {
                    _audioSource = gameObject.AddComponent<AudioSource>();
                    _audioSource.spatialBlend = 1.0f;
                    _audioSource.playOnAwake = false;
                    _audioSource.minDistance = 1.2f;
                    _audioSource.maxDistance = 18f;
                }
            }

            // Đảm bảo khay có Collider để tia [E] nhắm trúng
            EnsureDrawerCollider();

            // Cập nhật trạng thái đóng/mở ban đầu
            ApplyAnimationState(IsOpen, force: true);
            UpdateInnerItemColliders(IsOpen);
        }

        public override void Spawned()
        {
            base.Spawned();
            if (targetAnimator == null)
            {
                targetAnimator = GetComponentInParent<Animator>() ?? GetComponent<Animator>();
            }
            ApplyAnimationState(IsOpen, force: true);
        }

        private void Update()
        {
            if (Object == null || !Object.IsValid)
            {
                if (_lastAppliedState != IsOpen)
                {
                    ApplyAnimationState(IsOpen, force: false);
                }
            }
        }

        public override void Render()
        {
            base.Render();
            if (Object != null && Object.IsValid)
            {
                if (_lastAppliedState != IsOpen)
                {
                    ApplyAnimationState(IsOpen, force: false);
                }
            }
        }

        public void ApplyAnimationState(bool open, bool force = false)
        {
            _lastAppliedState = open;

            if (targetAnimator != null && targetAnimator.runtimeAnimatorController != null)
            {
                if (!string.IsNullOrEmpty(animatorBoolParam))
                {
                    targetAnimator.SetBool(animatorBoolParam, open);
                }
            }

            UpdateInnerItemColliders(open);
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            return IsOpen ? $"[E] Close {drawerName}" : $"[E] Open {drawerName}";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (player == null) return false;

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
                if (Runner != null && !Runner.IsServer)
                {
                    RPC_ToggleDrawer();
                    return;
                }
            }

            ToggleDrawerInternal(player);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ToggleDrawer(RpcInfo info = default)
        {
            ToggleDrawerInternal(null);
        }

        private void ToggleDrawerInternal(PlayerController player)
        {
            IsOpen = !IsOpen;
            ApplyAnimationState(IsOpen, force: false);

            AudioClip clipToPlay = IsOpen ? openSound : closeSound;
            PlaySound(clipToPlay, soundVolume);

            if (Runner != null && Runner.IsServer)
            {
                PlayerRef sourcePlayer = player != null && player.Object != null ? player.Object.InputAuthority : default;
                Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, noiseRadius, Outbreak.Game.NoiseType.DoorInteract, sourcePlayer);
            }

            Debug.Log($"[SingleDrawer] {drawerName} ({(IsOpen ? "MỞ RA" : "ĐÓNG LẠI")})");
        }

        private void PlaySound(AudioClip clip, float vol)
        {
            if (clip == null) return;

            if (_audioSource != null)
            {
                _audioSource.PlayOneShot(clip, vol);
            }
            else
            {
                AudioSource.PlayClipAtPoint(clip, transform.position, vol);
            }
        }

        /// <summary>
        /// Bật/tắt Collider của tất cả các món đồ bên trong ngăn kéo khi đóng/mở
        /// </summary>
        public void UpdateInnerItemColliders(bool open)
        {
            if (!disableInnerItemsWhenClosed) return;

            Transform rootContainer = itemsContainer != null ? itemsContainer : transform;

            // Tìm tất cả item pickup bên trong khay
            var itemPickups = rootContainer.GetComponentsInChildren<ItemPickupInteractable>(true);
            foreach (var item in itemPickups)
            {
                if (item.gameObject != gameObject)
                {
                    Collider[] itemCols = item.GetComponentsInChildren<Collider>(true);
                    foreach (var c in itemCols)
                    {
                        c.enabled = open;
                    }
                }
            }
        }

        /// <summary>
        /// Khi vật phẩm rơi vào khay hoặc người chơi đặt đồ vào khay, tự động nhận làm con của khay
        /// </summary>
        private void OnCollisionEnter(Collision collision)
        {
            AttachItemIfDropped(collision.collider);
        }

        private void OnTriggerEnter(Collider other)
        {
            AttachItemIfDropped(other);
        }

        private void AttachItemIfDropped(Collider other)
        {
            if (!attachDroppedItems || !IsOpen || other == null) return;

            var itemPickup = other.GetComponentInParent<ItemPickupInteractable>();
            if (itemPickup != null && itemPickup.transform.parent != transform)
            {
                itemPickup.transform.SetParent(transform, true);

                // Nếu có Rigidbody, bật isKinematic để đồ nằm yên trong khay và trượt theo khay
                var rb = itemPickup.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.isKinematic = true;
                }
                Debug.Log($"[SingleDrawer] Vật phẩm '{itemPickup.name}' đã được đặt an toàn vào {drawerName}!");
            }
        }

        public void EnsureDrawerCollider()
        {
            Collider col = GetComponent<Collider>();
            if (col == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                Renderer r = GetComponent<Renderer>() ?? GetComponentInChildren<Renderer>();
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

        /// <summary>
        /// Kéo khay ra ngoài trong Scene Editor để nhà thiết kế dễ dàng nhìn thấy lòng khay và xếp đồ vào
        /// </summary>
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

        /// <summary>
        /// Đẩy khay trở lại vị trí đóng ban đầu sau khi xếp đồ xong
        /// </summary>
        public void EditorPushIn()
        {
            if (_hasRecordedOriginalPos)
            {
                transform.localPosition = _originalLocalPos;
            }
            _isEditorPulledOut = false;
        }
    }
}
