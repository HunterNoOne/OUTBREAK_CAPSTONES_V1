using System.Collections;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace Outbreak.Interaction
{
    public enum AnimationControlMode
    {
        BoolParameter,    // Dùng bool IsOpen (True = Mở, False = Đóng) - Giống cửa DoorInteractable
        TriggerParameter, // Dùng Trigger Open / Close
        PlayStateName     // Phát trực tiếp tên State trong Animator (Open / Close)
    }

    /// <summary>
    /// Cơ chế tương tác Đóng / Mở dành cho Tủ đồ, Ngăn kéo, Bàn làm việc (Cabinet / Drawer / Tool Cart).
    /// Điều khiển qua ANIMATION / ANIMATOR (hoặc Legacy Animation) mượt mà chuẩn Unity.
    /// Hỗ trợ cả chơi Đơn (Offline / Local) và Mạng Nhiều Người (Fusion Networked).
    /// </summary>
    [SelectionBase]
    public class CabinetDrawerInteractable : NetworkInteractableObject
    {
        [Header("Animation Component")]
        [Tooltip("Animator điều khiển hoạt ảnh mở/đóng tủ")]
        [SerializeField] private Animator animator;

        [Tooltip("Nếu dùng Animation cũ (Legacy Animation component) thay vì Animator")]
        [SerializeField] private Animation legacyAnimation;

        [Header("Animator Parameters")]
        [Tooltip("Cách thức gửi lệnh cho Animator")]
        [SerializeField] private AnimationControlMode controlMode = AnimationControlMode.BoolParameter;

        [Tooltip("Tên tham số Bool trong Animator (Mặc định: IsOpen)")]
        [SerializeField] private string boolParamName = "IsOpen";

        [Tooltip("Tên Trigger hoặc Tên State khi Mở (Mặc định: Open)")]
        [SerializeField] private string openActionName = "Open";

        [Tooltip("Tên Trigger hoặc Tên State khi Đóng (Mặc định: Close)")]
        [SerializeField] private string closeActionName = "Close";

        [Header("Audio & Game Effects")]
        [Tooltip("Âm thanh khi mở ngăn kéo")]
        [SerializeField] private AudioClip openSound;
        [Tooltip("Âm thanh khi đóng ngăn kéo")]
        [SerializeField] private AudioClip closeSound;
        [Range(0f, 1f)]
        [SerializeField] private float soundVolume = 0.8f;

        [Tooltip("Bán kính phát ra tiếng động thu hút quái vật / Infected khi mở tủ")]
        [SerializeField] private float noiseRadius = 15f;

        [Header("Item Protection")]
        [Tooltip("Tự động tắt Collider của vật phẩm bên trong khi tủ đóng để tránh người chơi nhặt xuyên tủ")]
        [SerializeField] private bool disableInnerCollidersWhenClosed = true;
        [Tooltip("Danh sách các vật phẩm hoặc collider bên trong ngăn kéo")]
        [SerializeField] private List<Collider> innerItemColliders = new();

        [Networked] public NetworkBool NetworkedIsOpen { get; set; }

        private bool _localIsOpen = false;
        private AudioSource _audioSource;
        private bool _lastAppliedState = false;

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

            // Tự động tìm Animator nếu chưa gán
            if (animator == null)
            {
                animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
            }
            if (legacyAnimation == null)
            {
                legacyAnimation = GetComponent<Animation>() ?? GetComponentInChildren<Animation>();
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
                    _audioSource.minDistance = 1.5f;
                    _audioSource.maxDistance = 20f;
                }
            }

            // Đảm bảo có Collider tương tác
            EnsureInteractionCollider();

            // Cập nhật trạng thái mở ban đầu
            ApplyAnimationState(IsOpen, force: true);
            UpdateInnerItemColliders(IsOpen);
        }

        public override void Spawned()
        {
            base.Spawned();
            if (animator == null)
            {
                animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
            }
            ApplyAnimationState(IsOpen, force: true);
        }

        private void Update()
        {
            // Trong chế độ Offline / Local (hoặc chưa Spawn qua Fusion Network)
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
            // Khi chạy mạng trong Fusion, đồng bộ animation trên tất cả máy người chơi
            if (Object != null && Object.IsValid)
            {
                if (_lastAppliedState != IsOpen)
                {
                    ApplyAnimationState(IsOpen, force: false);
                }
            }
        }

        /// <summary>
        /// Gửi lệnh phát hoạt ảnh tương ứng tới Animator hoặc Legacy Animation
        /// </summary>
        public void ApplyAnimationState(bool open, bool force = false)
        {
            _lastAppliedState = open;

            // 1. Áp dụng lên Animator
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                switch (controlMode)
                {
                    case AnimationControlMode.BoolParameter:
                        bool hasTop = HasAnimatorParameter(animator, "TopOpen");
                        bool hasBottom = HasAnimatorParameter(animator, "BottomOpen");
                        if (hasTop && hasBottom)
                        {
                            animator.SetBool("TopOpen", open);
                            animator.SetBool("BottomOpen", open);
                        }

                        if (!string.IsNullOrEmpty(boolParamName) && HasAnimatorParameter(animator, boolParamName))
                        {
                            animator.SetBool(boolParamName, open);
                        }
                        break;

                    case AnimationControlMode.TriggerParameter:
                        string trigger = open ? openActionName : closeActionName;
                        if (!string.IsNullOrEmpty(trigger))
                        {
                            animator.SetTrigger(trigger);
                        }
                        break;

                    case AnimationControlMode.PlayStateName:
                        string state = open ? openActionName : closeActionName;
                        if (!string.IsNullOrEmpty(state))
                        {
                            animator.Play(state, 0, 0f);
                        }
                        break;
                }
            }

            // 2. Áp dụng lên Legacy Animation nếu có
            if (legacyAnimation != null)
            {
                string clipName = open ? openActionName : closeActionName;
                if (!string.IsNullOrEmpty(clipName) && legacyAnimation[clipName] != null)
                {
                    legacyAnimation.Play(clipName);
                }
            }

            UpdateInnerItemColliders(open);
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            // Nếu Animator có 2 khay riêng biệt (TopOpen & BottomOpen)
            if (animator != null && HasAnimatorParameter(animator, "TopOpen") && HasAnimatorParameter(animator, "BottomOpen"))
            {
                if (IsAimingAtTopHalf(player))
                {
                    bool isTop = animator.GetBool("TopOpen");
                    return isTop ? "[E] Đóng Ngăn Kéo Trên" : "[E] Mở Ngăn Kéo Trên";
                }
                else
                {
                    bool isBtm = animator.GetBool("BottomOpen");
                    return isBtm ? "[E] Đóng Ngăn Kéo Dưới" : "[E] Mở Ngăn Kéo Dưới";
                }
            }

            return IsOpen ? "[E] Đóng Ngăn Kéo" : "[E] Mở Ngăn Kéo";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (player == null) return false;

            Vector3 playerPos = player.transform.position;
            float minDist = Vector3.Distance(transform.position, playerPos);

            // Kiểm tra khoảng cách tới tất cả Collider của tủ và các bộ phận con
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

        public override void OnInteract(PlayerController player)
        {
            if (Object != null && Object.IsValid)
            {
                if (Runner != null && !Runner.IsServer)
                {
                    RPC_ToggleOpen();
                    return;
                }
            }

            ToggleOpenInternal(player);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ToggleOpen(RpcInfo info = default)
        {
            ToggleOpenInternal(null);
        }

        private void ToggleOpenInternal(PlayerController player)
        {
            // Nếu có 2 khay độc lập (TopOpen & BottomOpen), toggle riêng khay đang nhìn vào
            if (animator != null && HasAnimatorParameter(animator, "TopOpen") && HasAnimatorParameter(animator, "BottomOpen"))
            {
                bool aimTop = IsAimingAtTopHalf(player);
                string param = aimTop ? "TopOpen" : "BottomOpen";
                bool currentState = animator.GetBool(param);
                bool newState = !currentState;
                animator.SetBool(param, newState);

                IsOpen = animator.GetBool("TopOpen") || animator.GetBool("BottomOpen");

                AudioClip clipToPlay = newState ? openSound : closeSound;
                PlaySound(clipToPlay, soundVolume);

                if (Runner != null && Runner.IsServer)
                {
                    PlayerRef sourcePlayer = player != null && player.Object != null ? player.Object.InputAuthority : default;
                    Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, noiseRadius, Outbreak.Game.NoiseType.DoorInteract, sourcePlayer);
                }

                Debug.Log($"[CabinetDrawer] {gameObject.name}: {(aimTop ? "Ngăn Kéo Trên" : "Ngăn Kéo Dưới")} {(newState ? "MỞ RA" : "ĐÓNG LẠI")}");
                UpdateInnerItemColliders(IsOpen);
                return;
            }

            IsOpen = !IsOpen;
            ApplyAnimationState(IsOpen, force: false);

            // Phát âm thanh tương ứng
            AudioClip normalClip = IsOpen ? openSound : closeSound;
            PlaySound(normalClip, soundVolume);

            // Phát ra tiếng động thu hút Infected
            if (Runner != null && Runner.IsServer)
            {
                PlayerRef sourcePlayer = player != null && player.Object != null ? player.Object.InputAuthority : default;
                Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, noiseRadius, Outbreak.Game.NoiseType.DoorInteract, sourcePlayer);
            }

            Debug.Log($"[CabinetDrawer] {gameObject.name} {(IsOpen ? "MỞ RA" : "ĐÓNG LẠI")}");
        }

        private bool IsAimingAtTopHalf(PlayerController player)
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                Collider col = GetComponent<Collider>();
                if (col != null && col.Raycast(ray, out RaycastHit hit, 6f))
                {
                    return hit.point.y >= col.bounds.center.y;
                }

                RaycastHit[] hits = Physics.RaycastAll(ray, 6f);
                foreach (var h in hits)
                {
                    if (h.transform.IsChildOf(transform) || h.transform == transform)
                    {
                        Renderer r = GetComponentInChildren<Renderer>();
                        float centerY = r != null ? r.bounds.center.y : transform.position.y;
                        return h.point.y >= centerY;
                    }
                }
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

            if (_audioSource != null)
            {
                _audioSource.PlayOneShot(clip, vol);
            }
            else
            {
                AudioSource.PlayClipAtPoint(clip, transform.position, vol);
            }
        }

        private void UpdateInnerItemColliders(bool open)
        {
            if (!disableInnerCollidersWhenClosed) return;

            // 1. Nếu dùng 2 khay độc lập (TopOpen & BottomOpen)
            if (animator != null && HasAnimatorParameter(animator, "TopOpen") && HasAnimatorParameter(animator, "BottomOpen"))
            {
                bool topOpen = animator.GetBool("TopOpen");
                bool btmOpen = animator.GetBool("BottomOpen");

                Transform topTr = transform.Find("Top-Drawer_3");
                Transform btmTr = transform.Find("Bottom-Drawer_0");

                if (topTr != null) SetItemCollidersInBranch(topTr, topOpen);
                if (btmTr != null) SetItemCollidersInBranch(btmTr, btmOpen);
            }
            else
            {
                // Cả tủ mở hoặc đóng cùng lúc
                SetItemCollidersInBranch(transform, open);
            }

            // 2. Cập nhật danh sách thủ công nếu có
            for (int i = 0; i < innerItemColliders.Count; i++)
            {
                var col = innerItemColliders[i];
                if (col != null)
                {
                    col.enabled = open;
                }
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
                    {
                        c.enabled = enabled;
                    }
                }
            }
        }

        /// <summary>
        /// Đảm bảo trên tủ có ít nhất 1 Collider để người chơi nhắm tia [E] vào
        /// </summary>
        public void EnsureInteractionCollider()
        {
            Collider col = GetComponent<Collider>() ?? GetComponentInChildren<Collider>();
            if (col == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                Renderer[] renderers = GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    Bounds b = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                    {
                        b.Encapsulate(renderers[i].bounds);
                    }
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

        /// <summary>
        /// Nút thử mở/đóng trong Unity Inspector
        /// </summary>
        [ContextMenu("Thử Mở / Đóng (Test Animation)")]
        public void ToggleTestInEditor()
        {
            IsOpen = !IsOpen;
            ApplyAnimationState(IsOpen, force: true);
            Debug.Log($"[CabinetDrawer] Test Animator: Trạng thái hiện tại: {(IsOpen ? "MỞ (Open)" : "ĐÓNG (Close)")}");
        }

        /// <summary>
        /// Tự động tìm Animator hoặc Animation component trên đối tượng này hoặc đối tượng con
        /// </summary>
        [ContextMenu("Tự Động Tìm Animator")]
        public void AutoFindAnimator()
        {
            animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>() ?? GetComponentInParent<Animator>();
            legacyAnimation = GetComponent<Animation>() ?? GetComponentInChildren<Animation>() ?? GetComponentInParent<Animation>();

            if (animator != null)
            {
                Debug.Log($"[CabinetDrawer] Đã tìm thấy Animator trên: {animator.gameObject.name}");
            }
            else if (legacyAnimation != null)
            {
                Debug.Log($"[CabinetDrawer] Đã tìm thấy Animation component trên: {legacyAnimation.gameObject.name}");
            }
            else
            {
                Debug.LogWarning($"[CabinetDrawer] Chưa tìm thấy Animator trên {gameObject.name}. Bạn có thể thêm component Animator vào object này.");
            }
        }
    }
}
