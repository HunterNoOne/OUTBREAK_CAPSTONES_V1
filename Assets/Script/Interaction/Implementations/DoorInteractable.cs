using Fusion;
using UnityEngine;

namespace Outbreak.Interaction
{
    public enum HingeSide
    {
        Left,
        Right,
        AutoDetect,
        Custom
    }

    public enum DoorOpenSide
    {
        OpenLeft,
        OpenRight,
        BiDirectional
    }

    public class DoorInteractable : NetworkInteractableObject
    {
        [Header("Door Transforms")]
        [Tooltip("Transform của trục bản lề (DoorHinge) xoay quanh trục Y")]
        [SerializeField] private Transform doorHinge;

        [Tooltip("Transform của cánh cửa (DoorPanel) gắn làm con của DoorHinge")]
        [SerializeField] private Transform doorPanel;

        [Tooltip("Transform của tay nắm cửa (DoorHandle) để tạo hiệu ứng gạt tay nắm khi bấm E")]
        [SerializeField] private Transform doorHandle;

        [Tooltip("Transform của khung cửa (DoorFrame)")]
        [SerializeField] private Transform doorFrame;

        [Header("Hinge Settings & Frame Anchoring")]
        [Tooltip("Bản lề nằm ở mép trái (Left) hay mép phải (Right) của khung cửa")]
        [SerializeField] private HingeSide hingeSide = HingeSide.Left;

        [Tooltip("Tự động tính toán vị trí trục bản lề chính xác theo mép model để cửa luôn giữ chắc trên DoorFrame không bao giờ bị tuột")]
        [SerializeField] private bool autoAnchorToFrame = true;

        [Tooltip("Vị trí tùy chỉnh của bản lề nếu chọn HingeSide.Custom")]
        [SerializeField] private Vector3 customHingeOffset = new Vector3(-0.45f, 0f, 0f);

        [Header("Door Rotation Settings")]
        [SerializeField] private float openAngle = 90f;
        [SerializeField] private DoorOpenSide openSide = DoorOpenSide.OpenLeft;
        [SerializeField] private Vector3 closedEulerAngles = Vector3.zero;
        [SerializeField] private float smoothSpeed = 8f;

        [Header("Handle Animation Settings")]
        [SerializeField] private bool animateHandle = true;
        [SerializeField] private Vector3 handleTurnEuler = new Vector3(0f, 0f, -25f);
        [SerializeField] private float handleReturnSpeed = 8f;

        [Header("Lock Settings")]
        [SerializeField] private bool startLocked = false;
        [SerializeField] private string lockedMessage = "Cửa đã bị khóa!";

        [Header("Audio (Tùy chọn)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip openAudio;
        [SerializeField] private AudioClip closeAudio;
        [SerializeField] private AudioClip lockedAudio;

        // Fusion Networked State
        [Networked] public NetworkBool NetworkedIsOpen { get; set; }
        [Networked] public NetworkBool NetworkedIsLocked { get; set; }
        [Networked] public float NetworkedOpenAngle { get; set; }

        // Offline / Local State Fallback
        private bool localIsOpen = false;
        private bool localIsLocked = false;
        private float localOpenAngle = -90f;

        private Quaternion initialHingeLocalRotation = Quaternion.identity;
        private Quaternion initialHandleLocalRotation = Quaternion.identity;
        private float currentHandleAngle = 0f;
        private bool isInitialized = false;
        private bool lastRenderIsOpen = false;
        private bool hasRenderStateInitialized = false;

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

        public float CurrentOpenAngle
        {
            get => (Object != null && Object.IsValid) ? NetworkedOpenAngle : localOpenAngle;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (Runner != null && Runner.IsServer)
                        NetworkedOpenAngle = value;
                }
                else
                {
                    localOpenAngle = value;
                }
            }
        }

        private void Awake()
        {
            interactionType = InteractType.Instant;
            promptMessage = "Mở Cửa";
            maxInteractionDistance = 4.5f;

            InitializeDoor();
        }

        private void Start()
        {
            if (!isInitialized)
            {
                InitializeDoor();
            }
        }

        public override void Spawned()
        {
            base.Spawned();
            if (!isInitialized)
            {
                InitializeDoor();
            }

            if (Runner != null && Runner.IsServer)
            {
                NetworkedIsLocked = startLocked;
                NetworkedOpenAngle = GetTargetOpenAngle(null);
            }

            lastRenderIsOpen = IsOpen;
            hasRenderStateInitialized = true;
        }

        private void Reset()
        {
            AutoFindDoorParts();
            SetupHingeHierarchy();
        }

        [ContextMenu("Rebuild Door Hinge Anchor")]
        public void RebuildHingeAnchor()
        {
            isInitialized = false;
            InitializeDoor();
        }

        private void InitializeDoor()
        {
            AutoFindDoorParts();
            SetupHingeHierarchy();

            if (doorHinge != null)
            {
                initialHingeLocalRotation = doorHinge.localRotation;
            }

            if (doorHandle != null)
            {
                initialHandleLocalRotation = doorHandle.localRotation;
            }

            localIsLocked = startLocked;
            localOpenAngle = GetTargetOpenAngle(null);
            isInitialized = true;
        }

        public void AutoFindDoorParts()
        {
            // 1. Tự động tìm DoorPanel
            if (doorPanel == null)
            {
                Transform foundPanel = transform.Find("DoorPanel")
                                    ?? transform.Find("Door_Panel")
                                    ?? transform.Find("Panel");

                if (foundPanel == null)
                {
                    foreach (Transform child in GetComponentsInChildren<Transform>(true))
                    {
                        if (child != transform && !child.name.ToLower().Contains("frame") && !child.name.ToLower().Contains("handle") && (child.name.ToLower().Contains("panel") || child.name.ToLower().Contains("door")))
                        {
                            foundPanel = child;
                            break;
                        }
                    }
                }

                doorPanel = foundPanel;
            }

            // 2. Tự động tìm DoorHinge
            if (doorHinge == null || doorHinge == doorPanel || doorHinge == transform)
            {
                Transform foundHinge = transform.Find("DoorHinge") ?? transform.Find("Hinge");
                doorHinge = foundHinge;
            }

            // 3. Tự động tìm DoorHandle
            if (doorHandle == null)
            {
                Transform foundHandle = transform.Find("DoorHandle")
                                     ?? transform.Find("Door_Handle")
                                     ?? transform.Find("Handle")
                                     ?? transform.Find("TayNam");

                if (foundHandle == null)
                {
                    foreach (Transform child in GetComponentsInChildren<Transform>(true))
                    {
                        if (child != transform && child != doorHinge && child != doorPanel && child.name.ToLower().Contains("handle"))
                        {
                            foundHandle = child;
                            break;
                        }
                    }
                }

                doorHandle = foundHandle;
            }

            // 4. Tự động tìm DoorFrame
            if (doorFrame == null)
            {
                doorFrame = transform.Find("DoorFrame") ?? transform.Find("Door_Frame") ?? transform.Find("Frame");
            }

            // 5. Đảm bảo cánh cửa có BoxCollider cứng để chặn Player không đi xuyên qua
            Transform colTarget = doorPanel != null ? doorPanel : doorHinge;
            if (colTarget != null && colTarget != transform)
            {
                var panelCol = colTarget.GetComponent<BoxCollider>();
                if (panelCol == null)
                {
                    panelCol = colTarget.gameObject.AddComponent<BoxCollider>();
                    panelCol.size = new Vector3(1.0f, 2.2f, 0.08f);
                    panelCol.center = new Vector3(0.5f, 1.1f, 0f);
                }
            }

            // Đảm bảo Root có BoxCollider Trigger để Player Interaction Detector quét trúng từ cả 2 phía
            var rootCol = GetComponent<BoxCollider>();
            if (rootCol == null)
            {
                rootCol = gameObject.AddComponent<BoxCollider>();
                rootCol.isTrigger = true;
                rootCol.size = new Vector3(1.6f, 2.4f, 1.2f);
                rootCol.center = new Vector3(0f, 1.2f, 0f);
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }
        }

        private void SetupHingeHierarchy()
        {
            if (doorPanel == null) return;

            Vector3 anchorLocalPos;

            if (autoAnchorToFrame)
            {
                // Tính toán chính xác mép tiếp giáp của cánh cửa trên khung cửa
                Bounds localBounds = CalculateLocalBounds(doorPanel, transform);

                if (hingeSide == HingeSide.Left)
                {
                    // Mép trái của cánh cửa
                    anchorLocalPos = new Vector3(localBounds.min.x, localBounds.min.y, localBounds.center.z);
                }
                else if (hingeSide == HingeSide.Right)
                {
                    // Mép phải của cánh cửa
                    anchorLocalPos = new Vector3(localBounds.max.x, localBounds.min.y, localBounds.center.z);
                }
                else if (hingeSide == HingeSide.AutoDetect)
                {
                    anchorLocalPos = new Vector3(localBounds.min.x, localBounds.min.y, localBounds.center.z);
                }
                else
                {
                    anchorLocalPos = customHingeOffset;
                }
            }
            else
            {
                anchorLocalPos = customHingeOffset;
            }

            // Tạo hoặc cập nhật vị trí DoorHinge ở mép bản lề chính xác
            Transform existingHinge = transform.Find("DoorHinge") ?? transform.Find("Hinge");
            if (existingHinge == null)
            {
                GameObject hingeGO = new GameObject("DoorHinge");
                hingeGO.transform.SetParent(transform, false);
                hingeGO.transform.localPosition = anchorLocalPos;
                hingeGO.transform.localRotation = Quaternion.identity;
                hingeGO.transform.localScale = Vector3.one;
                existingHinge = hingeGO.transform;
            }
            else
            {
                existingHinge.localPosition = anchorLocalPos;
            }

            doorHinge = existingHinge;

            // Đưa DoorPanel làm con của DoorHinge và giữ nguyên vị trí trong không gian cửa
            if (doorPanel != null && doorPanel != doorHinge && doorPanel.parent != doorHinge)
            {
                doorPanel.SetParent(doorHinge, true);
            }

            // Đưa DoorHandle làm con của DoorPanel (hoặc DoorHinge) để xoay đồng bộ cùng cánh cửa
            if (doorHandle != null && doorHandle != doorHinge && !doorHandle.IsChildOf(doorHinge))
            {
                doorHandle.SetParent(doorPanel != null ? doorPanel : doorHinge, true);
            }
        }

        private Bounds CalculateLocalBounds(Transform target, Transform relativeTo)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Collider col = target.GetComponentInChildren<Collider>();
                if (col != null)
                {
                    Vector3 minL = relativeTo.InverseTransformPoint(col.bounds.min);
                    Vector3 maxL = relativeTo.InverseTransformPoint(col.bounds.max);
                    Vector3 c = (minL + maxL) * 0.5f;
                    Vector3 s = new Vector3(Mathf.Abs(maxL.x - minL.x), Mathf.Abs(maxL.y - minL.y), Mathf.Abs(maxL.z - minL.z));
                    return new Bounds(c, s);
                }
                return new Bounds(relativeTo.InverseTransformPoint(target.position), new Vector3(1f, 2.2f, 0.1f));
            }

            Vector3 minLocal = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 maxLocal = new Vector3(float.MinValue, float.MinValue, float.MinValue);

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

                for (int i = 0; i < 8; i++)
                {
                    Vector3 localCorner = relativeTo.InverseTransformPoint(corners[i]);
                    minLocal = Vector3.Min(minLocal, localCorner);
                    maxLocal = Vector3.Max(maxLocal, localCorner);
                }
            }

            Vector3 center = (minLocal + maxLocal) * 0.5f;
            Vector3 size = maxLocal - minLocal;
            return new Bounds(center, size);
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (IsLocked)
                return lockedMessage;

            return IsOpen ? "[E] Đóng Cửa" : "[E] Mở Cửa";
        }

        public override bool CanInteract(PlayerController player)
        {
            return base.CanInteract(player);
        }

        private float GetTargetOpenAngle(PlayerController player)
        {
            switch (openSide)
            {
                case DoorOpenSide.OpenLeft:
                    return -Mathf.Abs(openAngle); // Kéo mở qua bên trái 90 độ
                case DoorOpenSide.OpenRight:
                    return Mathf.Abs(openAngle);  // Kéo mở qua bên phải 90 độ
                case DoorOpenSide.BiDirectional:
                    if (player != null)
                    {
                        Vector3 toPlayer = (player.transform.position - transform.position).normalized;
                        float dot = Vector3.Dot(transform.forward, toPlayer);
                        return (dot >= 0f) ? -Mathf.Abs(openAngle) : Mathf.Abs(openAngle);
                    }
                    return -Mathf.Abs(openAngle);
                default:
                    return -Mathf.Abs(openAngle);
            }
        }

        public override void OnInteract(PlayerController player)
        {
            if (IsLocked)
            {
                PlayAudio(lockedAudio);
                Debug.Log($"[DoorInteractable] {name} đang bị khóa!");
                return;
            }

            if (!IsOpen)
            {
                CurrentOpenAngle = GetTargetOpenAngle(player);
                IsOpen = true;
                Debug.Log($"[DoorInteractable] Mở cửa {name} thành công (Góc xoay mục tiêu: {CurrentOpenAngle}° - Bản lề giữ chắc trên DoorFrame)");
            }
            else
            {
                IsOpen = false;
                Debug.Log($"[DoorInteractable] Đóng cửa {name} thành công");
            }
        }

        public override void Render()
        {
            AnimateDoor(Runner != null ? Runner.DeltaTime : Time.deltaTime);
        }

        private void Update()
        {
            if (Object == null || !Object.IsValid || Runner == null || !Runner.IsRunning)
            {
                AnimateDoor(Time.deltaTime);
            }
        }

        private void AnimateDoor(float dt)
        {
            bool currentOpen = IsOpen;

            // Đồng bộ hiệu ứng gạt tay nắm và âm thanh đóng/mở khi trạng thái IsOpen thay đổi trên tất cả máy (Host + Client)
            if (!hasRenderStateInitialized)
            {
                lastRenderIsOpen = currentOpen;
                hasRenderStateInitialized = true;
            }
            else if (currentOpen != lastRenderIsOpen)
            {
                lastRenderIsOpen = currentOpen;
                currentHandleAngle = 25f;
                PlayAudio(currentOpen ? openAudio : closeAudio);
            }

            // 1. Xoay cánh cửa quanh trục bản lề (DoorHinge) được gắn chắc trên DoorFrame
            if (doorHinge != null)
            {
                Vector3 targetEuler = currentOpen
                    ? new Vector3(closedEulerAngles.x, closedEulerAngles.y + CurrentOpenAngle, closedEulerAngles.z)
                    : closedEulerAngles;

                Quaternion targetRot = initialHingeLocalRotation * Quaternion.Euler(targetEuler);
                doorHinge.localRotation = Quaternion.Slerp(doorHinge.localRotation, targetRot, dt * smoothSpeed);
            }

            // 2. Hiệu ứng gạt tay nắm cửa (DoorHandle)
            if (doorHandle != null && animateHandle)
            {
                currentHandleAngle = Mathf.MoveTowards(currentHandleAngle, 0f, dt * handleReturnSpeed * 50f);
                Quaternion handleRot = initialHandleLocalRotation * Quaternion.Euler(handleTurnEuler * (currentHandleAngle / 25f));
                doorHandle.localRotation = handleRot;
            }
        }

        private void PlayAudio(AudioClip clip)
        {
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
