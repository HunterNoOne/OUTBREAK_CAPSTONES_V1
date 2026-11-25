using System;
using System.Collections.Generic;
using Fusion;
using Outbreak.Interaction;
using Outbreak.Interaction.Implementations;
using OUTBREAK.Game;
using UnityEngine;

public class PlayerInteractionDetector : NetworkBehaviour
{
    [Header("Detection Settings")]
    [SerializeField] private float detectRadius = 2.5f;
#pragma warning disable CS0414
    [SerializeField] private float rayDistance = 3.0f;
#pragma warning restore CS0414
    [SerializeField] private LayerMask interactableLayer = ~0; // Mặc định quét mọi layer hoặc Interactable layer

    private PlayerController playerController;
    private Outbreak.Infected.InfectedController infectedController;
    private IInteractable currentInteractable;

    /// <summary>Người đang bấm E. Infected không có PlayerController nên tương tác đọc object này.</summary>
    public static NetworkObject CurrentActor { get; private set; }
    /// <summary>Frame gần nhất thực hiện tương tác thế giới bằng phím E (ngăn mở nhầm Tablet cùng frame).</summary>
    public static int LastWorldInteractFrame { get; private set; } = -1;
    /// <summary>True khi người chơi đang ngắm vào 1 vật thể tương tác hợp lệ ngoài thế giới.</summary>
    public bool HasActiveTarget => currentInteractable != null && currentInteractable.CanInteract(playerController);
    private float currentHoldTimer = 0f;
    private bool isHolding = false;
    private bool _wasHoldingUseItem = false;
    private float _sabotageRequestedAt;
    private float _slimeThrowRequestedAt = -100f;
    private float _transformerLeakRequestedAt = -100f;

    /// <summary>Máy local đang dùng [Z] để lau camera → máy tính bảng DCA không xử lý [Z] lúc này.</summary>
    public static bool SlimeCleanKeyActive { get; private set; }
    private const float SlimeThrowRequestInterval = 0.5f;
    private const float TransformerLeakRequestInterval = 0.5f;

    private static readonly RaycastHit[] _raycastHitBuffer = new RaycastHit[32];
    private static readonly Collider[] _overlapColliderBuffer = new Collider[32];

    private sealed class RaycastHitDistanceComparer : IComparer<RaycastHit>
    {
        public static readonly RaycastHitDistanceComparer Instance = new RaycastHitDistanceComparer();
        public int Compare(RaycastHit x, RaycastHit y) => x.distance.CompareTo(y.distance);
    }

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        infectedController = GetComponent<Outbreak.Infected.InfectedController>();
    }

    public static bool TryResolveActor(
        PlayerController player,
        out OUTBREAK.Game.PlayerState state,
        out NetworkObject actor,
        out bool stunned,
        out Vector3 position)
    {
        if (player != null)
        {
            state = player.GetComponent<OUTBREAK.Game.PlayerState>();
            actor = player.Object;
            stunned = player.IsStunned;
            position = player.transform.position;
            return true;
        }

        actor = CurrentActor;
        if (actor == null || !actor.IsValid)
        {
            OUTBREAK.Game.PlayerState local = OUTBREAK.Game.PlayerState.FindLocalPlayer();
            actor = local != null ? local.Object : null;
        }

        if (actor == null || !actor.IsValid)
        {
            state = null;
            stunned = false;
            position = default;
            return false;
        }

        state = actor.GetComponent<OUTBREAK.Game.PlayerState>();
        PlayerController controller = actor.GetComponent<PlayerController>();
        Outbreak.Infected.InfectedController infected = actor.GetComponent<Outbreak.Infected.InfectedController>();
        stunned = controller != null ? controller.IsStunned : infected != null && infected.IsStunned;
        position = actor.transform.position;
        return state != null;
    }

    public override void Render()
    {
        // Khi chạy trong Fusion Networked: Chỉ Client sở hữu Player (Input Authority) mới chạy
        if (Object != null && Object.IsValid)
        {
            if (!HasInputAuthority) return;

            ProcessInteraction(Runner != null ? Runner.DeltaTime : Time.deltaTime);
        }
    }

    private void Update()
    {
        // Fallback khi test local Scene không chạy qua Fusion Runner (Object == null hoặc chưa Spawn)
        if (Object == null || !Object.IsValid)
        {
            ProcessInteraction(Time.deltaTime);
        }
    }

    private void ProcessInteraction(float dt)
    {
        NetworkObject previous = CurrentActor;
        if (Object != null && Object.IsValid)
            CurrentActor = Object;
        try
        {
            if (IsHoldingTabletItem())
            {
                SuppressWorldInteractionWhileHoldingTablet();
                return;
            }

            DetectInteractable();
            HandleInteractionInput(dt);
            OverrideUIForUseItem();
        }
        finally
        {
            CurrentActor = previous;
        }
    }

    private bool IsHoldingTabletItem()
    {
        if (playerController == null) return false;
        var inv = playerController.Inventory;
        if (inv == null) return false;

        int slot = inv.SelectedSlotIndex;
        if (slot < 0 || slot >= Outbreak.Inventory.InventoryManager.INVENTORY_SIZE) return false;

        var held = inv.Items[slot];
        if (held.IsEmpty) return false;

        string itemId = held.ItemId.ToString();
        return string.Equals(itemId, "item_dca_tablet", StringComparison.OrdinalIgnoreCase)
            || string.Equals(itemId, Outbreak.Inventory.ItemBehaviors.EvacQuizTabletBehavior.DefaultItemId, StringComparison.OrdinalIgnoreCase);
    }

    private void SuppressWorldInteractionWhileHoldingTablet()
    {
        if (isHolding) CancelHold();
        SlimeCleanKeyActive = false;
        if (currentInteractable != null)
        {
            currentInteractable = null;
            OutlineHighlighter.Instance?.ClearOutline();
        }
        InteractionUI.Instance?.Hide();
    }

    public void UsingActor(Action body)
    {
        NetworkObject previous = CurrentActor;
        if (Object != null && Object.IsValid)
            CurrentActor = Object;
        try
        {
            body?.Invoke();
        }
        finally
        {
            CurrentActor = previous;
        }
    }

    private void OverrideUIForUseItem()
    {
        if (playerController != null && playerController.IsHoldingUseItem)
        {
            if (InteractionUI.Instance != null)
            {
                InteractionUI.Instance.ShowPrompt("Đang dùng...", true, playerController.UseItemHoldProgress);
            }
            _wasHoldingUseItem = true;
        }
        else if (_wasHoldingUseItem)
        {
            if (InteractionUI.Instance != null)
            {
                InteractionUI.Instance.Hide();

                // Khôi phục lại UI của tương tác (nếu đang nhìn vào vật thể nào đó)
                if (currentInteractable != null)
                {
                    string prompt = currentInteractable.GetInteractionPrompt(playerController);
                    if (!string.IsNullOrEmpty(prompt))
                    {
                        bool canAct = currentInteractable.CanInteract(playerController);
                        InteractionUI.Instance.ShowPrompt(
                            prompt,
                            canAct && currentInteractable.InteractionType == InteractType.Hold,
                            0f,
                            canAct,
                            PromptKey(currentInteractable)
                        );
                    }
                }
            }
            _wasHoldingUseItem = false;
        }
    }

    private Camera _cachedCam;

    private void DetectInteractable()
    {
        IInteractable found = null;
        bool isAimingAtInteractable = false;
        Camera cam = _cachedCam != null && _cachedCam.isActiveAndEnabled ? _cachedCam : (_cachedCam = Camera.main);

      
        if (cam != null)
        {
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            // Chọi nhờn (Infected) / lau nhờn (Survivor, DCA): dò camera theo hướng tâm ngắm bằng hình học
            // thay vì va chạm vật lý, vì trigger/collider khác trong phòng có thể chắn tia trước khi tới camera trên trần.
            Outbreak.CameraRepairTask.CameraRepairInteraction aimedCamera = FindAimedSlimeCamera(ray);
            if (aimedCamera != null)
            {
                found = aimedCamera;
                isAimingAtInteractable = true;
            }

            // Quét tia từ Camera xuyên qua tâm ngắm (độ dài 40m để xuyên tới sàn/vật phẩm phía trước nhân vật)
            int hitCount = found != null ? 0
                : Physics.RaycastNonAlloc(ray, _raycastHitBuffer, 40f, interactableLayer, QueryTriggerInteraction.Collide);
            if (hitCount > 1)
            {
                System.Array.Sort(_raycastHitBuffer, 0, hitCount, RaycastHitDistanceComparer.Instance);
            }

            for (int i = 0; i < hitCount; i++)
            {
                var hit = _raycastHitBuffer[i];
                // Bỏ qua collider của chính bản thân người chơi
                if (hit.collider.transform.IsChildOf(transform) || hit.collider.gameObject == gameObject)
                    continue;

                var candidate = hit.collider.GetComponentInParent<IInteractable>();
                if (candidate != null)
                {
                    if (ShouldIgnoreInteractable(candidate))
                        continue;

                    // Khoảng cách từ người chơi đến vật thể được nhắm tới
                    float distToPlayer = Vector3.Distance(transform.position, hit.collider.transform.position);
                    if (distToPlayer <= 8f)
                    {
                        isAimingAtInteractable = true;
                    }

                    if (IsInteractableInRange(candidate))
                    {
                        found = candidate;
                    }
                    break;
                }
                else
                {
                    // Nếu gặp vật cản kiên cố che khuất (tường, chướng ngại vật) thì dừng tia ngắm
                    if (!hit.collider.isTrigger)
                    {
                        break;
                    }
                }
            }
            if (hitCount > 0)
            {
                System.Array.Clear(_raycastHitBuffer, 0, hitCount);
            }
        }

        // 2. Nếu raycast không trúng, quét Sphere quanh nhân vật (hỗ trợ nhặt đồ dưới chân/sau lưng)
        if (found == null)
        {
            // Infected có sải tay dài hơn khi model được scale; quét đủ rộng để tìm thấy E-Box và Biến áp.
            float searchRadius = infectedController != null ? Mathf.Max(detectRadius, 4.0f) : detectRadius;
            int colCount = Physics.OverlapSphereNonAlloc(transform.position, searchRadius, _overlapColliderBuffer, interactableLayer, QueryTriggerInteraction.Collide);
            float closestDist = float.MaxValue;

            for (int i = 0; i < colCount; i++)
            {
                var col = _overlapColliderBuffer[i];
                if (col.transform.IsChildOf(transform) || col.gameObject == gameObject)
                    continue;

                var interactable = col.GetComponentInParent<IInteractable>();
                // Infected chọi nhờn chỉ khi tâm ngắm đang chĩa thẳng vào camera (raycast ở trên)
                if (interactable is Outbreak.CameraRepairTask.CameraRepairInteraction slimeCamera
                    && slimeCamera.IsSlimeThrowFor(playerController))
                    continue;

                if (interactable != null
                    && !ShouldIgnoreInteractable(interactable)
                    && IsInteractableInRange(interactable))
                {
                    // Only accept if facing object (<= 65 deg) or item near feet (<= 1.2m)
                    Vector3 toCol = col.transform.position - transform.position;
                    toCol.y = 0f;
                    float angle = Vector3.Angle(transform.forward, toCol.normalized);
                    bool isItemNearFeet = interactable is ItemPickupInteractable && toCol.magnitude <= 1.2f;

                    float maxAngle = (interactable is Outbreak.WireTask.EBoxInteraction || interactable is Outbreak.Interaction.FuelGeneratorInteractable || interactable is ITransformerBioLeakInteractable) && infectedController != null
                        ? 100f : 65f;
                    if (angle > maxAngle && !isItemNearFeet)
                        continue;

                    float d = Vector3.Distance(transform.position, col.transform.position);
                    if (d < closestDist)
                    {
                        closestDist = d;
                        found = interactable;
                    }
                }
            }
            if (colCount > 0)
            {
                System.Array.Clear(_overlapColliderBuffer, 0, colCount);
            }
        }

        // Cập nhật màu tâm ngắm: đỏ tươi khi gặp đồ vật hoặc thứ tương tác được, trắng khi bình thường
        bool highlightCrosshair = isAimingAtInteractable || (found != null && IsInteractableInRange(found));
        if (InteractionUI.Instance != null)
        {
            InteractionUI.Instance.SetCrosshairState(highlightCrosshair);
        }

        // Nếu đang trong quá trình giữ phím (isHolding), giữ nguyên mục tiêu hiện tại miễn là vẫn trong tầm tương tác
        if (isHolding && currentInteractable != null)
        {
            if (!IsInteractableInRange(currentInteractable) || !currentInteractable.CanInteract(playerController))
            {
                CancelHold();
                currentInteractable = null;
                OutlineHighlighter.Instance?.ClearOutline();
                if (InteractionUI.Instance != null) InteractionUI.Instance.Hide();
            }
            else
            {
                if (InteractionUI.Instance != null) InteractionUI.Instance.SetCrosshairState(true);
            }
            return;
        }

        // Cập nhật mục tiêu tương tác khi không đang giữ
        if (found != currentInteractable)
        {
            // ── Outline: tắt object cũ, bật object mới ──────────────────
            if (currentInteractable != null)
                OutlineHighlighter.Instance?.ClearOutline();

            currentInteractable = found;

            if (currentInteractable != null)
            {
                OutlineHighlighter.Instance?.SetOutline(currentInteractable as Component);
                string prompt = currentInteractable.GetInteractionPrompt(playerController);
                if (!string.IsNullOrEmpty(prompt) && InteractionUI.Instance != null)
                {
                    bool canAct = currentInteractable.CanInteract(playerController);
                    InteractionUI.Instance.ShowPrompt(
                        prompt,
                        canAct && currentInteractable.InteractionType == InteractType.Hold,
                        0f,
                        canAct,
                        PromptKey(currentInteractable)
                    );
                }
                else if (InteractionUI.Instance != null)
                {
                    InteractionUI.Instance.Hide();
                }
            }
            else
            {
                if (InteractionUI.Instance != null)
                {
                    InteractionUI.Instance.Hide();
                }
            }
        }
        else if (currentInteractable != null)
        {
            // Kiểm tra khoảng cách liên tục
            if (!IsInteractableInRange(currentInteractable))
            {
                if (isHolding) CancelHold();
                currentInteractable = null;
                OutlineHighlighter.Instance?.ClearOutline();
                if (InteractionUI.Instance != null) InteractionUI.Instance.Hide();
            }
            else
            {
                // Cập nhật prompt liên tục để hiển thị % thay đổi (nếu có)
                if (InteractionUI.Instance != null)
                {
                    string prompt = currentInteractable.GetInteractionPrompt(playerController);
                    if (!string.IsNullOrEmpty(prompt))
                    {
                        bool canAct = currentInteractable.CanInteract(playerController);
                        float currentProgress = 0f;
                        if (isHolding)
                        {
                            currentProgress = Mathf.Clamp01(currentHoldTimer / currentInteractable.HoldDuration);
                        }

                        InteractionUI.Instance.ShowPrompt(
                            prompt,
                            canAct && currentInteractable.InteractionType == InteractType.Hold,
                            currentProgress,
                            canAct,
                            PromptKey(currentInteractable)
                        );
                    }
                    else
                    {
                        InteractionUI.Instance.Hide();
                    }
                }
            }
        }
    }

    /// <summary>
    /// Camera đang được chĩa tâm ngắm vào (Infected để chọi, Survivor/DCA để lau):
    /// nằm gần tia ngắm (sai lệch ~4°) và trong tầm.
    /// Không xét vật chắn: camera treo sát dầm/trần và camera render DCA nằm ngay cạnh luôn chặn tia.
    /// </summary>
    private Outbreak.CameraRepairTask.CameraRepairInteraction FindAimedSlimeCamera(Ray ray)
    {
        var cameras = Outbreak.CameraRepairTask.CameraRepairInteraction.Instances;
        if (cameras.Count == 0) return null;

        Outbreak.CameraRepairTask.CameraRepairInteraction best = null;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < cameras.Count; i++)
        {
            var camera = cameras[i];
            if (camera == null || !camera.isActiveAndEnabled) continue;
            // Infected nhắm mọi camera; người lau chỉ nhắm camera đang bị che
            if (!camera.IsSlimeThrowFor(playerController) && !camera.IsSlimeCleanFor(playerController)) continue;
            if (!IsInteractableInRange(camera)) continue;

            Vector3 toTarget = camera.AimPoint - ray.origin;
            float along = Vector3.Dot(toTarget, ray.direction);
            if (along <= 0f) continue;
            float miss = Vector3.Cross(ray.direction, toTarget).magnitude;
            if (miss > Mathf.Max(0.6f, along * 0.07f)) continue;
            if (along >= bestDistance) continue;

            best = camera;
            bestDistance = along;
        }
        return best;
    }

    private bool IsInteractableInRange(IInteractable interactable)
    {
        if (interactable == null) return false;
        Component comp = interactable as Component;
        if (comp == null) return false;

        Vector3 playerPos = playerController != null ? playerController.transform.position : transform.position;

        if (interactable is Outbreak.CameraRepairTask.CameraRepairInteraction)
            return Outbreak.CameraRepairTask.CameraRepairInteraction.IsWithinSlimeRange(playerPos, comp.transform);

        if (interactable is Outbreak.PasswordDoor.DoorPasswordBoard dpb)
        {
            Vector3 diff = comp.transform.position - playerPos;
            diff.y = Mathf.Max(0f, Mathf.Abs(diff.y) - 1.5f);
            return diff.magnitude <= dpb.MaxInteractDistance;
        }

        float maxDist = (interactable is NetworkInteractableObject nio) ? Mathf.Max(nio.MaxInteractionDistance, 3.5f) : 3.5f;
        if (interactable is Outbreak.Interaction.FuelGeneratorInteractable && infectedController != null)
        {
            maxDist = Mathf.Max(maxDist, 4.5f);
        }

        Collider[] colliders = comp.GetComponentsInChildren<Collider>();
        if (colliders != null && colliders.Length > 0)
        {
            float minDist = float.MaxValue;
            foreach (var c in colliders)
            {
                if (c != null && c.enabled)
                {
                    Vector3 closest;
                    if (c is MeshCollider mc && !mc.convex)
                        closest = c.bounds.ClosestPoint(playerPos);
                    else
                        closest = c.ClosestPoint(playerPos);
                    minDist = Mathf.Min(minDist, Vector3.Distance(closest, playerPos));
                }
            }
            if (minDist <= maxDist) return true;
        }

        return Vector3.Distance(comp.transform.position, playerPos) <= maxDist;
    }

    private bool ShouldIgnoreInteractable(IInteractable interactable)
    {
        PlayerState playerState = GetComponent<PlayerState>();
        if (playerState == null) playerState = PlayerState.FindLocalPlayer();

        if (playerState != null && playerState.IsInfected)
        {
            // Infected chỉ tương tác với các mục tiêu phá hoại: biến áp, E-Box, máy phát, camera
            if (interactable is ITransformerBioLeakInteractable
                or Outbreak.WireTask.EBoxInteraction
                or Outbreak.Interaction.FuelGeneratorInteractable
                or Outbreak.CameraRepairTask.CameraRepairInteraction
                or Outbreak.Interaction.GeneratorPuzzle.GeneratorPuzzleInteractable
                or Outbreak.CircuitMinigame.SecondaryRegulatorCircuitInteractable)
            {
                return false;
            }
            return true;
        }

        if (interactable is ItemPickupInteractable
            or Outbreak.Crafting.CraftingStationInteractable
            or Outbreak.Crafting.PlantPotInteractable
            or Outbreak.PasswordDoor.DoorPasswordBoard)
        {
            // Chỉ chặn khi đã vào mạng (NetworkReady) mà không phải Survivor/DCA
            if (playerState != null && playerState.IsNetworkReady)
            {
                return !playerState.IsSurvivor && !playerState.IsDCA;
            }
        }

        return false;
    }

    private void HandleInteractionInput(float dt)
    {
        // Chặn tương tác thế giới trong lúc Tablet DCA / Quiz đang mở hoặc vừa đóng ở frame hiện tại/liền kề
        // để tránh 1 lần bấm [E] vừa đóng Tablet vừa kích hoạt vật thể ngoài thế giới.
        if (OUTBREAK.DCA.DCATabletScreenController.BlocksWorldInteraction || QuizUIController.BlocksWorldInteraction)
        {
            if (isHolding) CancelHold();
            return;
        }

        // DCA đang nhắm camera bị che: [Z] dùng để lau, máy tính bảng tạm bỏ qua [Z]
        bool cleanWithZ = currentInteractable is Outbreak.CameraRepairTask.CameraRepairInteraction slimeCamera
            && slimeCamera.IsSlimeCleanWithZFor(playerController);
        SlimeCleanKeyActive = cleanWithZ;

        // Survivor/DCA sửa máy cấp điện đang hỏng: giữ [P] trong 10s
        bool repairWithP = currentInteractable is Outbreak.Interaction.FuelGeneratorInteractable fuelGenRepair && fuelGenRepair.IsBroken;

        if (currentInteractable == null || !currentInteractable.CanInteract(playerController))
        {
            if (isHolding) CancelHold();
            return;
        }

        // Đang bị choáng (knockback) → huỷ mọi tiến trình giữ E, ví dụ đang cứu người dở dang
        if (IsActorStunned())
        {
            if (isHolding) CancelHold();
            return;
        }

        // Kiểm tra phím tương tác linh hoạt (hỗ trợ cả New Input System và Legacy Input song song).
        // Mặc định [E]; DCA lau chất nhờn dùng [Z]; Sửa máy cấp điện dùng [P].
        bool isKeyDown = false;
        bool wasPressedThisFrame = false;

        try
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null)
            {
                var key = repairWithP ? keyboard.pKey : (cleanWithZ ? keyboard.zKey : keyboard.eKey);
                if (key.isPressed) isKeyDown = true;
                if (key.wasPressedThisFrame) wasPressedThisFrame = true;
            }
        }
        catch { }

        try
        {
            KeyCode legacyKey = repairWithP ? KeyCode.P : (cleanWithZ ? KeyCode.Z : KeyCode.E);
            if (Input.GetKey(legacyKey)) isKeyDown = true;
            if (Input.GetKeyDown(legacyKey)) wasPressedThisFrame = true;
        }
        catch { }

        // Infected chọi nhờn vào camera: bấm [Q] một lần, không cần giữ; [E] không làm gì
        if (currentInteractable is Outbreak.CameraRepairTask.CameraRepairInteraction slimeTarget
            && slimeTarget.IsSlimeThrowFor(playerController))
        {
            if (WasSlimeThrowKeyPressed() && Time.time - _slimeThrowRequestedAt > SlimeThrowRequestInterval)
            {
                // Chờ Host xác nhận (cooldown đồng bộ về) thì bấm thêm cũng không gửi RPC trùng
                _slimeThrowRequestedAt = Time.time;
                TriggerInteract(slimeTarget);
            }
            return;
        }

        // Infected phá hoại máy biến áp (Quá áp sinh học & Rò rỉ): bấm [Q] một lần, không cần giữ
        if (currentInteractable is ITransformerBioLeakInteractable bioLeakTarget
            && bioLeakTarget.CanInfectedBioLeak(playerController))
        {
            if (WasSlimeThrowKeyPressed() && Time.time - _transformerLeakRequestedAt > TransformerLeakRequestInterval)
            {
                _transformerLeakRequestedAt = Time.time;
                if (TryResolveActor(playerController, out PlayerState actorState, out _, out _, out _))
                {
                    bioLeakTarget.SabotageBioLeak(actorState);
                }
            }
            return;
        }

        // Infected đập E-Box: Host đếm nhát (InfectedSabotage), ở đây chỉ báo bắt đầu / huỷ
        if (currentInteractable is Outbreak.WireTask.EBoxInteraction eBox
            && eBox.GetNetworkSabotage(playerController) is Outbreak.Infected.InfectedSabotage sabotage)
        {
            HandleSabotageHold(eBox, sabotage, isKeyDown);
            return;
        }

        if (currentInteractable.InteractionType == InteractType.Instant)
        {
            if (wasPressedThisFrame)
            {
                TriggerInteract(currentInteractable);
            }
        }
        else if (currentInteractable.InteractionType == InteractType.Hold)
        {
            if (isKeyDown)
            {
                if (!isHolding)
                {
                    isHolding = true;
                    if (currentInteractable is RescueInteractable rescue)
                    {
                        if (Runner != null)
                        {
                            rescue.RPC_StartRescuing(Runner.LocalPlayer);
                        }
                    }

                    // Infected cắt điện máy phát: vung đập trong lúc giữ E
                    if (currentInteractable is FuelGeneratorInteractable generator
                        && generator.Object != null && generator.Object.IsValid)
                        GetInfectedSwinger()?.RequestHoldSwing(generator.Object);

                    if (currentInteractable is Outbreak.CameraRepairTask.CameraRepairInteraction
                        || currentInteractable is ITransformerBioLeakInteractable)
                        GetComponent<OUTBREAK.Game.PlayerState>()?.SetRepairingMachine(true);
                }

                currentHoldTimer += dt;

                if (InteractionUI.Instance != null)
                {
                    float displayProgress = Mathf.Clamp01(currentHoldTimer / currentInteractable.HoldDuration);
                    InteractionUI.Instance.UpdateProgress(displayProgress);
                }

                if (currentHoldTimer >= currentInteractable.HoldDuration)
                {
                    IInteractable target = currentInteractable;
                    CancelHold(true);
                    TriggerInteract(target);
                }
            }
            else if (isHolding)
            {
                CancelHold(false);
            }
        }
    }

    private static bool WasSlimeThrowKeyPressed()
    {
        bool pressed = false;
        try
        {
            if (UnityEngine.InputSystem.Keyboard.current != null
                && UnityEngine.InputSystem.Keyboard.current.qKey.wasPressedThisFrame) pressed = true;
        }
        catch { }

        try
        {
            if (Input.GetKeyDown(KeyCode.Q)) pressed = true;
        }
        catch { }
        return pressed;
    }

    /// <summary>Phím hiện trên keycap: Infected chọi nhờn / làm rò rỉ biến áp dùng [Q], Survivor sửa máy dùng [P], còn lại [E].</summary>
    private string PromptKey(IInteractable interactable)
    {
        if (interactable is ITransformerBioLeakInteractable transformer && transformer.CanInfectedBioLeak(playerController))
            return "Q";

        if (interactable is Outbreak.CameraRepairTask.CameraRepairInteraction camera)
        {
            if (camera.IsSlimeThrowFor(playerController)) return "Q";
            if (camera.IsSlimeCleanWithZFor(playerController)) return "Z";
        }

        if (interactable is Outbreak.Interaction.FuelGeneratorInteractable generator)
        {
            OUTBREAK.Game.PlayerState state = GetComponent<OUTBREAK.Game.PlayerState>();
            if (state == null) state = OUTBREAK.Game.PlayerState.FindLocalPlayer();
            bool isInfected = infectedController != null || (state != null && state.IsInfected);
            if (!isInfected && generator.IsBroken)
            {
                return "P";
            }
            return "E";
        }

        return "E";
    }

    private void HandleSabotageHold(Outbreak.WireTask.EBoxInteraction eBox, Outbreak.Infected.InfectedSabotage sabotage, bool isKeyDown)
    {
        if (!isKeyDown)
        {
            if (isHolding) CancelHold(); // OnCancelInteract → huỷ trên Host
            return;
        }

        bool started = sabotage.IsSabotaging;
        if (!isHolding || (!started && Time.time - _sabotageRequestedAt > 0.5f))
        {
            // Host có thể từ chối do lệch vị trí / trễ mạng → giữ E thì gửi lại
            isHolding = true;
            _sabotageRequestedAt = Time.time;
            eBox.BeginSabotage(sabotage);
        }

        // Tiến độ lấy từ Host để thanh bar khớp với số nhát thật
        float progress = eBox.SabotageProgress(sabotage);
        currentHoldTimer = progress * eBox.HoldDuration;
        if (InteractionUI.Instance != null)
            InteractionUI.Instance.UpdateProgress(progress);
    }

    private void CancelHold(bool isCompleted = false)
    {
        if (currentInteractable != null)
        {
            if (currentInteractable is RescueInteractable rescue && isHolding)
            {
                if (Runner != null)
                {
                    rescue.RPC_StopRescuing(Runner.LocalPlayer);
                }
            }
            if (currentInteractable is Outbreak.CameraRepairTask.CameraRepairInteraction
                || currentInteractable is ITransformerBioLeakInteractable)
            {
                GetComponent<OUTBREAK.Game.PlayerState>()?.SetRepairingMachine(false);
            }
            if (!isCompleted)
            {
                currentInteractable.OnCancelInteract(playerController);
            }
        }
        GetInfectedSwinger()?.RequestStopHoldSwing();
        isHolding = false;
        currentHoldTimer = 0f;
        if (InteractionUI.Instance != null)
        {
            InteractionUI.Instance.UpdateProgress(0f);
        }
    }

    private Outbreak.Infected.InfectedSabotage GetInfectedSwinger()
    {
        if (Object == null || !Object.IsValid) return null;
        OUTBREAK.Game.PlayerState state = GetComponent<OUTBREAK.Game.PlayerState>();
        if (state == null || !state.IsInfected) return null;
        Outbreak.Infected.InfectedSabotage sabotage = GetComponent<Outbreak.Infected.InfectedSabotage>();
        return sabotage != null && sabotage.Object != null && sabotage.Object.IsValid ? sabotage : null;
    }

    private bool IsActorStunned()
    {
        if (playerController != null && playerController.IsStunned)
            return true;
        if (infectedController == null)
            infectedController = GetComponent<Outbreak.Infected.InfectedController>();
        return infectedController != null && infectedController.IsStunned;
    }

    private void TriggerInteract(IInteractable interactable)
    {
        if (interactable == null) return;

        // Camera vật lý là scene object; lệnh chọi/lau được TaskManager gửi RPC và xác thực.
        if (interactable is Outbreak.CameraRepairTask.CameraRepairInteraction cameraInteraction)
        {
            if (cameraInteraction.CanInteract(playerController))
                cameraInteraction.OnInteract(playerController);
            return;
        }

        // Tương tác yêu cầu mở UI / xử lý cục bộ trên chính máy người chơi đang bấm
        if (interactable is ILocalClientInteractable localInteractable
            && interactable.CanInteract(playerController))
        {
            localInteractable.OnLocalInteract(playerController);
            return;
        }

        // RPC bên dưới chạy trên StateAuthority (Host). UI phải mở ngay trên máy đang bấm E.
        if (interactable is Outbreak.Crafting.CraftingStationInteractable station
            && interactable.CanInteract(playerController))
        {
            Outbreak.Crafting.CraftingUI.Open(station, playerController);
        }

        if (interactable is Outbreak.Game.ChemicalMixingStation chemicalStation
            && interactable.CanInteract(playerController))
        {
            chemicalStation.OpenLocal(playerController);
            return;
        }

        // Nếu đối tượng là NetworkBehaviour và có NetworkObject đã spawn -> gửi RPC qua NetworkId
        if (interactable is NetworkBehaviour netBehaviour && netBehaviour.Object != null && netBehaviour.Object.IsValid)
        {
            LastWorldInteractFrame = Time.frameCount;
            RPC_TriggerInteractNetwork(netBehaviour.Object.Id);
        }
        else
        {
            // Offline / local GameObject fallback
            if (interactable.CanInteract(playerController))
            {
                LastWorldInteractFrame = Time.frameCount;
                interactable.OnInteract(playerController);
            }
        }
    }

    private void OnDisable()
    {
        OutlineHighlighter.Instance?.ClearOutline();
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_TriggerInteractNetwork(NetworkId targetNetworkId)
    {
        if (Runner != null && Runner.TryFindObject(targetNetworkId, out NetworkObject netObj))
        {
            var interactable = netObj.GetComponent<IInteractable>();
            if (interactable == null) return;
            UsingActor(() =>
            {
                if (interactable.CanInteract(playerController))
                    interactable.OnInteract(playerController);
            });
        }
    }
}
