using System;
using UnityEngine;
using Fusion;
using Outbreak.Interaction;
using Outbreak.Inventory;
using Outbreak.Game;
using OUTBREAK.Game;

namespace Outbreak.CameraRepairTask
{
    public class CameraRepairInteraction : NetworkInteractableObject
    {
        [Header("Camera Info")]
        [SerializeField] private int cameraIndex = -1;
        public string cameraName;
        
        [SerializeField] private bool isBroken = false;
        [SerializeField] private bool isRepaired = false;

        [Header("Settings")]
        [Tooltip("Có tiêu thụ lớp kính sau khi sửa xong không")]
        [SerializeField] private bool consumeGlassOnRepair = true;

        [Tooltip("Có tiêu thụ hộp đồ nghề sau khi sửa xong không")]
        [SerializeField] private bool consumeToolOnRepair = false;

        public const string ITEM_TOOL_ID = "item_repair_tool";
        public const string ITEM_GLASS_ID = "item_camera_glass";
        private const float SlimeCleanHoldSeconds = 3f;
        // DCA lau bằng [Z] (không giành [E] với các tương tác khác của DCA), lâu hơn Survivor
        private const float DcaSlimeCleanHoldSeconds = 5f;
        // Camera gắn trên trần ~5.6m, tính từ chân người chơi nên cần dư ra
        public const float SlimeInteractionDistance = 10f;

        private CameraRepairTaskManager _manager;

        public bool IsBroken => isBroken;
        public bool IsRepaired => isRepaired;

        public override float HoldDuration => !IsSlimed() ? base.HoldDuration
            : IsSlimeCleanWithZFor(null) ? DcaSlimeCleanHoldSeconds : SlimeCleanHoldSeconds;

        /// <summary>Infected chọi nhờn bằng một lần bấm [Q] nên không có vòng giữ phím.</summary>
        public override InteractType InteractionType => IsSlimeThrowFor(null) ? InteractType.Instant : base.InteractionType;

        /// <summary>Người đang nhắm camera này là Infected → dùng phím [Q] chọi nhờn thay cho [E].</summary>
        public bool IsSlimeThrowFor(PlayerController player)
        {
            return PlayerInteractionDetector.TryResolveActor(player, out PlayerState actorState, out _, out _, out _)
                && actorState != null && actorState.IsInfected;
        }

        /// <summary>Survivor hoặc DCA đang nhắm camera bị che → được lau (Survivor giữ [E], DCA giữ [Z]).</summary>
        public bool IsSlimeCleanFor(PlayerController player)
        {
            return IsSlimed()
                && PlayerInteractionDetector.TryResolveActor(player, out PlayerState actorState, out _, out _, out _)
                && actorState != null && CanCleanSlime(actorState);
        }

        /// <summary>DCA lau bằng giữ [Z] (tránh tranh [E]/ tablet DCA vẫn dùng Z khi không nhắm camera nhờn).</summary>
        public bool IsSlimeCleanWithZFor(PlayerController player)
        {
            return IsSlimed()
                && PlayerInteractionDetector.TryResolveActor(player, out PlayerState actorState, out _, out _, out _)
                && actorState != null && actorState.IsDCA && !actorState.IsIncapacitated;
        }

        /// <summary>Ai được lau chất nhờn: Survivor và DCA. Dùng chung cho client và Host.</summary>
        public static bool CanCleanSlime(PlayerState state)
        {
            return state != null && (state.IsSurvivor || state.IsDCA);
        }

        public bool IsSlimedNow => IsSlimed();

        private int SlimeCameraIndex => SecurityCameraManager.CameraIndexForRepairObject(gameObject.name);

        private bool IsSlimed() => TaskManager.Instance != null
            && TaskManager.Instance.IsCameraSlimed(SlimeCameraIndex);

        public static bool IsWithinSlimeRange(Vector3 actorPosition, Transform cameraTransform)
        {
            if (cameraTransform == null) return false;
            Collider target = cameraTransform.GetComponent<Collider>();
            Vector3 targetPosition = cameraTransform.position;
            if (target != null && target.enabled)
                targetPosition = target is MeshCollider mesh && !mesh.convex
                    ? target.bounds.ClosestPoint(actorPosition)
                    : target.ClosestPoint(actorPosition);
            return Vector3.Distance(actorPosition, targetPosition) <= SlimeInteractionDistance;
        }

        private static readonly System.Collections.Generic.List<CameraRepairInteraction> _instances =
            new System.Collections.Generic.List<CameraRepairInteraction>();

        /// <summary>Mọi camera trong scene, để Infected dò ngắm mà không phụ thuộc va chạm vật lý.</summary>
        public static System.Collections.Generic.IReadOnlyList<CameraRepairInteraction> Instances => _instances;

        // Tắt Domain Reload khi vào Play thì biến static còn giữ camera của lần Play trước
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstances() => _instances.Clear();

        /// <summary>Tâm model camera (theo collider ngắm nếu có).</summary>
        public Vector3 AimPoint
        {
            get
            {
                Collider target = GetComponent<Collider>();
                return target != null && target.enabled ? target.bounds.center : transform.position;
            }
        }

        private void Awake()
        {
            interactionType = InteractType.Hold;
            maxInteractionDistance = 10.0f;
            holdDuration = 8.0f;
            _instances.Add(this);
        }

        private void OnDestroy()
        {
            _instances.Remove(this);
        }

        public void Configure(int index, string name, CameraRepairTaskManager manager)
        {
            cameraIndex = index;
            cameraName = name;
            _manager = manager;
        }

        public void SetBrokenState(bool broken)
        {
            isBroken = broken;
            isRepaired = false;
        }

        public void MarkRepaired()
        {
            isRepaired = true;
            isBroken = false;
        }

        public override bool CanInteract(PlayerController player)
        {
            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState actorState,
                    out _, out bool stunned, out Vector3 actorPosition) && actorState != null)
            {
                bool nearby = IsWithinSlimeRange(actorPosition, transform);
                if (actorState.IsInfected)
                    return SecurityCameraManager.CanBeSlimed(SlimeCameraIndex) && nearby && !IsSlimed() && !stunned && !actorState.IsIncapacitated
                        && TaskManager.Instance != null && TaskManager.Instance.Object != null
                        && TaskManager.Instance.Object.IsValid && TaskManager.Instance.CameraSlimeCooldownRemaining <= 0f;
                if (IsSlimed())
                    return nearby && CanCleanSlime(actorState)
                        && !stunned && !actorState.IsIncapacitated;
            }

            if (!base.CanInteract(player)) return false;
            if (!isBroken || isRepaired) return false;

            var state = player.GetComponent<PlayerState>();
            if (state != null && state.IsNetworkReady)
            {
                if (!state.IsSurvivor && !state.IsDCA) return false;
            }

            bool hasTool = HasItem(player, ITEM_TOOL_ID, "tool");
            bool hasGlass = HasItem(player, ITEM_GLASS_ID, "glass");

            return hasTool && hasGlass;
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState actorState,
                    out _, out _, out _) && actorState != null)
            {
                if (actorState.IsInfected)
                {
                    // Phím [Q] hiện trên keycap nên câu nhắc không ghi phím.
                    if (!SecurityCameraManager.CanBeSlimed(SlimeCameraIndex)) return string.Empty;
                    if (IsSlimed()) return "Ống kính đã bị che";
                    if (TaskManager.Instance == null || TaskManager.Instance.Object == null
                        || !TaskManager.Instance.Object.IsValid)
                        return "Hệ thống camera chưa sẵn sàng";
                    if (actorState.IsIncapacitated) return "Không thể chọi chất nhờn lúc này";
                    if (PlayerInteractionDetector.TryResolveActor(player, out _, out _, out bool stunned, out _)
                        && stunned) return "Đang choáng, chưa thể chọi chất nhờn";
                    float cooldown = TaskManager.Instance.CameraSlimeCooldownRemaining;
                    if (cooldown > 0f) return $"Chất nhờn đang hồi ({Mathf.CeilToInt(cooldown)}s)";
                    SecurityCameraPoint point = SecurityCameraManager.Instance.GetCameraPoint(SlimeCameraIndex);
                    return point != null ? $"Chọi chất nhờn · {point.cameraCode} ({point.roomName.Trim()})"
                        : "Chọi chất nhờn vào camera";
                }
                if (IsSlimed() && CanCleanSlime(actorState))
                {
                    SecurityCameraPoint point = SecurityCameraManager.Instance != null
                        ? SecurityCameraManager.Instance.GetCameraPoint(SlimeCameraIndex) : null;
                    string key = actorState.IsDCA ? "Z" : "E";
                    return point != null ? $"Giữ [{key}] Lau chất nhờn · {point.cameraCode}"
                        : $"Giữ [{key}] Lau chất nhờn trên camera";
                }
            }

            if (!isBroken) return string.Empty;
            if (isRepaired) return "[E] Camera đã được sửa chữa ✓";

            var state = player != null ? player.GetComponent<PlayerState>() : null;
            if (state != null && state.IsNetworkReady && !state.IsSurvivor && !state.IsDCA)
            {
                return string.Empty;
            }

            bool hasTool = HasItem(player, ITEM_TOOL_ID, "tool");
            bool hasGlass = HasItem(player, ITEM_GLASS_ID, "glass");

            if (!hasTool || !hasGlass)
            {
                return "[E] Cần phải có đồ nghề và lớp kính camera";
            }

            return $"Giữ [E] Tiến hành sửa camera";
        }

        public override void OnInteract(PlayerController player)
        {
            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState actorState,
                    out NetworkObject actor, out _, out _) && actorState != null && actor != null)
            {
                if (actorState.IsInfected)
                {
                    if (CanInteract(player)) TaskManager.Instance?.RequestCameraSlime(SlimeCameraIndex, actor);
                    return;
                }
                if (IsSlimed() && CanCleanSlime(actorState))
                {
                    if (CanInteract(player)) TaskManager.Instance?.RequestCameraClean(SlimeCameraIndex, actor);
                    return;
                }
            }

            if (!CanInteract(player)) return;

            Debug.Log($"[CameraRepairInteraction] Người chơi {player.name} đã hoàn tất sửa camera {cameraName}!");

            isRepaired = true;
            isBroken = false;

            var inv = player.GetComponent<InventoryManager>();
            if (inv != null)
            {
                if (consumeGlassOnRepair)
                {
                    inv.RequestRemoveItemById(ITEM_GLASS_ID, 1);
                }
                if (consumeToolOnRepair)
                {
                    inv.RequestRemoveItemById(ITEM_TOOL_ID, 1);
                }
            }

            if (_manager == null) _manager = CameraRepairTaskManager.Instance;
            if (_manager != null)
            {
                _manager.CompleteCameraRepair();
            }
        }

        private bool HasItem(PlayerController player, string specificId, string keyword)
        {
            if (player == null) return false;
            var inv = player.GetComponent<InventoryManager>();
            if (inv == null) return false;

            for (int i = 0; i < InventoryManager.INVENTORY_SIZE; i++)
            {
                var item = inv.Items[i];
                if (!item.IsEmpty)
                {
                    string id = item.ItemId.ToString();
                    if (string.Equals(id, specificId, StringComparison.OrdinalIgnoreCase)
                        || id.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
