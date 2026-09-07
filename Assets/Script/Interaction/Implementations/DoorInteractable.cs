using Fusion;
using UnityEngine;

namespace Outbreak.Interaction
{
    public class DoorInteractable : NetworkInteractableObject
    {
        [Header("Animation Settings")]
        [SerializeField] private Animator animator;
        [SerializeField] private string openParamName = "IsOpen";
        [SerializeField] private string openSignParamName = "OpenSign";

        [Header("Interaction References (Auto-assigned if empty)")]
        [SerializeField] private Transform doorHinge;
        [SerializeField] private Transform doorPanel;
        [SerializeField] private Transform doorHandle;

        [Networked] public NetworkBool NetworkedIsOpen { get; set; }
        [Networked] public NetworkBool NetworkedIsLocked { get; set; }
        [Networked] public float NetworkedOpenSign { get; set; }

        private bool localIsOpen = false;
        private bool localIsLocked = false;
        private float localOpenSign = 1f;
        private bool isHingeSetup = false;

        public bool IsOpen
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsOpen : localIsOpen;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (Runner != null && Runner.IsServer)
                        NetworkedIsOpen = value;
                }
                else
                {
                    localIsOpen = value;
                }
            }
        }

        public float OpenSign
        {
            get => (Object != null && Object.IsValid) ? NetworkedOpenSign : localOpenSign;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (Runner != null && Runner.IsServer)
                        NetworkedOpenSign = value;
                }
                else
                {
                    localOpenSign = value;
                }
            }
        }

        public bool IsLocked
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsLocked : localIsLocked;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (Runner != null && Runner.IsServer)
                        NetworkedIsLocked = value;
                }
                else
                {
                    localIsLocked = value;
                }
            }
        }

        private void Awake()
        {
            interactionType = InteractType.Instant;
            if (maxInteractionDistance < 3.5f)
            {
                maxInteractionDistance = 3.5f;
            }
            
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        public override void Spawned()
        {
            base.Spawned();
            
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            
            if (Runner != null && Runner.IsServer)
            {
                NetworkedOpenSign = 1f;
            }
        }

        private Bounds CalculateLocalBounds(Transform target, Transform relativeTo)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Vector3 targetLocal = relativeTo.InverseTransformPoint(target.position);
                return new Bounds(targetLocal, new Vector3(1f, 2f, 0.1f));
            }

            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

            foreach (Renderer r in renderers)
            {
                Bounds b = r.bounds;
                Vector3[] corners = new Vector3[8]
                {
                    new Vector3(b.min.x, b.min.y, b.min.z),
                    new Vector3(b.min.x, b.min.y, b.max.z),
                    new Vector3(b.min.x, b.max.y, b.min.z),
                    new Vector3(b.min.x, b.max.y, b.max.z),
                    new Vector3(b.max.x, b.min.y, b.min.z),
                    new Vector3(b.max.x, b.min.y, b.max.z),
                    new Vector3(b.max.x, b.max.y, b.min.z),
                    new Vector3(b.max.x, b.max.y, b.max.z),
                };

                foreach (Vector3 corner in corners)
                {
                    Vector3 localPt = relativeTo.InverseTransformPoint(corner);
                    min = Vector3.Min(min, localPt);
                    max = Vector3.Max(max, localPt);
                }
            }

            Bounds localBounds = new Bounds();
            localBounds.SetMinMax(min, max);
            return localBounds;
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (IsLocked)
                return "Cửa đã bị khóa!";

            return IsOpen ? "[E] Đóng Cửa" : "[E] Mở Cửa";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (IsLocked) return false;
            if (player == null) return false;

            Vector3 playerPos = player.transform.position;
            float minDist = Vector3.Distance(transform.position, playerPos);

            if (doorPanel != null)
            {
                minDist = Mathf.Min(minDist, Vector3.Distance(doorPanel.position, playerPos));
            }
            if (doorHandle != null)
            {
                minDist = Mathf.Min(minDist, Vector3.Distance(doorHandle.position, playerPos));
            }

            Collider[] colliders = GetComponentsInChildren<Collider>();
            foreach (var c in colliders)
            {
                if (c != null && c.enabled)
                {
                    Vector3 closest = c.ClosestPoint(playerPos);
                    minDist = Mathf.Min(minDist, Vector3.Distance(closest, playerPos));
                }
            }

            return minDist <= Mathf.Max(maxInteractionDistance, 3.5f);
        }

        public override void OnInteract(PlayerController player)
        {
            if (!IsOpen && player != null)
            {
                Vector3 doorForward = transform.forward;
                Vector3 playerToDoor = (transform.position - player.transform.position).normalized;
                float dot = Vector3.Dot(doorForward, playerToDoor);
                
                OpenSign = dot > 0 ? 1f : -1f;
            }

            IsOpen = !IsOpen;
            Debug.Log($"[Door] Trạng thái cửa thay đổi: {(IsOpen ? "Mở" : "Đóng")}");

            if (Runner != null && Runner.IsServer)
            {
                PlayerRef sourcePlayer = player != null && player.Object != null ? player.Object.InputAuthority : default;
                Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, 100f, Outbreak.Game.NoiseType.DoorInteract, sourcePlayer);
            }

            // Cập nhật UI prompt tức thì khi tương tác
            if (InteractionUI.Instance != null && player != null)
            {
                InteractionUI.Instance.ShowPrompt(GetInteractionPrompt(player), false, 0f);
            }
        }

        public override void Render()
        {
            if (animator != null)
            {
                animator.SetBool(openParamName, IsOpen);
                animator.SetFloat(openSignParamName, OpenSign);
            }
        }
    }
}
