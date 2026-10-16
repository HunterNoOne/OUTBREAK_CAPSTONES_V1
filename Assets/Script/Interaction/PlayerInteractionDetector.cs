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
    private IInteractable currentInteractable;
    private float currentHoldTimer = 0f;
    private bool isHolding = false;
    private bool _wasHoldingUseItem = false;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
    }

    public override void Render()
    {
        if (!enabled || Outbreak.Interaction.GeneratorPuzzle.GeneratorPuzzleManager.IsPuzzleActive)
        {
            if (currentInteractable != null)
            {
                currentInteractable = null;
                OutlineHighlighter.Instance?.ClearOutline();
                InteractionUI.Instance?.Hide();
            }
            return;
        }

        // Khi chạy trong Fusion Networked: Chỉ Client sở hữu Player (Input Authority) mới chạy
        if (Object != null && Object.IsValid)
        {
            if (!HasInputAuthority) return;

            DetectInteractable();
            HandleInteractionInput(Runner != null ? Runner.DeltaTime : Time.deltaTime);
            OverrideUIForUseItem();
        }
    }

    private void Update()
    {
        if (!enabled || Outbreak.Interaction.GeneratorPuzzle.GeneratorPuzzleManager.IsPuzzleActive)
        {
            if (currentInteractable != null)
            {
                currentInteractable = null;
                OutlineHighlighter.Instance?.ClearOutline();
                InteractionUI.Instance?.Hide();
            }
            return;
        }

        // Fallback khi test local Scene không chạy qua Fusion Runner (Object == null hoặc chưa Spawn)
        if (Object == null || !Object.IsValid)
        {
            DetectInteractable();
            HandleInteractionInput(Time.deltaTime);
            OverrideUIForUseItem();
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
                            canAct
                        );
                    }
                }
            }
            _wasHoldingUseItem = false;
        }
    }

    private void DetectInteractable()
    {
        IInteractable found = null;
        bool isAimingAtInteractable = false;
        Camera cam = Camera.main;

      
        if (cam != null)
        {
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            // Quét tia từ Camera xuyên qua tâm ngắm (độ dài 40m để xuyên tới sàn/vật phẩm phía trước nhân vật)
            RaycastHit[] hits = Physics.RaycastAll(ray, 40f, interactableLayer, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            // ƯU TIÊN 1: Kiểm tra xem tâm ngắm có đang nhắm thẳng vào một Vật Phẩm (ItemPickupInteractable) hay không.
            // Điều này cực kỳ quan trọng khi đồ nằm trong ngăn kéo hoặc tủ: Collider của ngăn kéo/tủ có thể bao bọc
            // hoặc nằm trước vật phẩm. Nếu người chơi chĩa tâm ngắm vào vật phẩm, ta PHẢI ưu tiên nhặt đồ thay vì đóng khay.
            ItemPickupInteractable aimedItem = null;
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform) || hit.collider.gameObject == gameObject)
                    continue;

                // Nếu gặp vật cản kiên cố (tường, sàn, chướng ngại vật môi trường) không thuộc vật tương tác -> dừng tia
                if (!hit.collider.isTrigger && hit.collider.GetComponentInParent<IInteractable>() == null)
                {
                    break;
                }

                var itemCandidate = hit.collider.GetComponentInParent<ItemPickupInteractable>();
                if (itemCandidate != null)
                {
                    if (ShouldIgnoreInteractable(itemCandidate))
                        continue;

                    float distToPlayer = Vector3.Distance(transform.position, hit.collider.transform.position);
                    if (distToPlayer <= 8f)
                    {
                        isAimingAtInteractable = true;
                    }

                    if (IsInteractableInRange(itemCandidate) && itemCandidate.CanInteract(playerController))
                    {
                        aimedItem = itemCandidate;
                        break;
                    }
                }
            }

            if (aimedItem != null)
            {
                found = aimedItem;
            }
            else
            {
                // ƯU TIÊN 2: Quét thông thường theo khoảng cách cho các đối tượng khác (ngăn kéo, tủ, cửa, máy móc...)
                foreach (var hit in hits)
                {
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
            }
        }

        // 2. Nếu raycast không trúng, quét Sphere quanh nhân vật (hỗ trợ nhặt đồ dưới chân/sau lưng)
        if (found == null)
        {
            Collider[] colliders = Physics.OverlapSphere(transform.position, detectRadius, interactableLayer, QueryTriggerInteraction.Collide);
            float closestDist = float.MaxValue;
            IInteractable closestItem = null;
            float closestItemDist = float.MaxValue;

            foreach (var col in colliders)
            {
                if (col.transform.IsChildOf(transform) || col.gameObject == gameObject)
                    continue;

                var interactable = col.GetComponentInParent<IInteractable>();
                if (interactable != null
                    && !ShouldIgnoreInteractable(interactable)
                    && IsInteractableInRange(interactable))
                {
                    // Only accept if facing object (<= 65 deg) or item near feet (<= 1.2m)
                    Vector3 toCol = col.transform.position - transform.position;
                    toCol.y = 0f;
                    float angle = Vector3.Angle(transform.forward, toCol.normalized);
                    bool isItemNearFeet = interactable is ItemPickupInteractable && toCol.magnitude <= 1.2f;

                    if (angle > 65f && !isItemNearFeet)
                        continue;

                    float d = Vector3.Distance(transform.position, col.transform.position);
                    if (interactable is ItemPickupInteractable && d < closestItemDist)
                    {
                        closestItemDist = d;
                        closestItem = interactable;
                    }

                    if (d < closestDist)
                    {
                        closestDist = d;
                        found = interactable;
                    }
                }
            }

            // Ưu tiên nhặt đồ vật ở trước mặt nếu có
            if (closestItem != null)
            {
                found = closestItem;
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
                        canAct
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
                            canAct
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

    private bool IsInteractableInRange(IInteractable interactable)
    {
        if (interactable == null || playerController == null) return false;
        Component comp = interactable as Component;
        if (comp == null) return false;

        float maxDist = (interactable is NetworkInteractableObject nio) ? Mathf.Max(nio.MaxInteractionDistance, 3.5f) : 3.5f;
        Vector3 playerPos = playerController.transform.position;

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
        if (interactable is ItemPickupInteractable
            or Outbreak.Crafting.CraftingStationInteractable
            or Outbreak.Crafting.PlantPotInteractable)
            return playerState == null || (!playerState.IsSurvivor && !playerState.IsDCA);

        return false;
    }

    private void HandleInteractionInput(float dt)
    {
        if (currentInteractable == null || !currentInteractable.CanInteract(playerController))
        {
            if (isHolding) CancelHold();
            return;
        }

        // Đang bị choáng (knockback) → huỷ mọi tiến trình giữ E, ví dụ đang cứu người dở dang
        if (playerController != null && playerController.IsStunned)
        {
            if (isHolding) CancelHold();
            return;
        }

        // Kiểm tra phím E linh hoạt (hỗ trợ cả New Input System và Legacy Input song song)
        bool isKeyDown = false;
        bool wasPressedThisFrame = false;

        try
        {
            if (UnityEngine.InputSystem.Keyboard.current != null)
            {
                if (UnityEngine.InputSystem.Keyboard.current.eKey.isPressed) isKeyDown = true;
                if (UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame) wasPressedThisFrame = true;
            }
        }
        catch { }

        try
        {
            if (Input.GetKey(KeyCode.E)) isKeyDown = true;
            if (Input.GetKeyDown(KeyCode.E)) wasPressedThisFrame = true;
        }
        catch { }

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
                }

                currentHoldTimer += dt;

                if (InteractionUI.Instance != null)
                {
                    float displayProgress = Mathf.Clamp01(currentHoldTimer / currentInteractable.HoldDuration);
                    InteractionUI.Instance.UpdateProgress(displayProgress);
                }

                if (currentHoldTimer >= currentInteractable.HoldDuration)
                {
                    TriggerInteract(currentInteractable);
                    CancelHold();
                }
            }
            else if (isHolding)
            {
                CancelHold();
            }
        }
    }

    private void CancelHold()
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
            currentInteractable.OnCancelInteract(playerController);
        }
        isHolding = false;
        currentHoldTimer = 0f;
        if (InteractionUI.Instance != null)
        {
            InteractionUI.Instance.UpdateProgress(0f);
        }
    }

    private void TriggerInteract(IInteractable interactable)
    {
        if (interactable == null) return;

        // RPC bên dưới chạy trên StateAuthority (Host). UI phải mở ngay trên máy đang bấm E.
        if (interactable is Outbreak.Crafting.CraftingStationInteractable station
            && interactable.CanInteract(playerController))
        {
            Outbreak.Crafting.CraftingUI.Open(station, playerController);
        }

        if (interactable is Outbreak.Interaction.GeneratorPuzzle.GeneratorPuzzleInteractable genPuzzle
            && interactable.CanInteract(playerController))
        {
            genPuzzle.OpenPuzzleLocal(playerController);
            return;
        }

        // Nếu đối tượng là NetworkBehaviour và có NetworkObject đã spawn -> gửi RPC qua NetworkId
        if (interactable is NetworkBehaviour netBehaviour && netBehaviour.Object != null && netBehaviour.Object.IsValid)
        {
            RPC_TriggerInteractNetwork(netBehaviour.Object.Id);
        }
        else
        {
            // Offline / local GameObject fallback
            if (interactable.CanInteract(playerController))
            {
                interactable.OnInteract(playerController);
            }
        }
    }

    private void OnDisable()
    {
        OutlineHighlighter.Instance?.ClearOutline();
        InteractionUI.Instance?.Hide();
        currentInteractable = null;
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_TriggerInteractNetwork(NetworkId targetNetworkId)
    {
        if (Runner != null && Runner.TryFindObject(targetNetworkId, out NetworkObject netObj))
        {
            var interactable = netObj.GetComponent<IInteractable>();
            // Minigame UI mở cục bộ trên máy người chơi đang tương tác, không mở trên Host
            if (interactable is Outbreak.Interaction.GeneratorPuzzle.GeneratorPuzzleInteractable)
            {
                return;
            }

            if (interactable != null && interactable.CanInteract(playerController))
            {
                interactable.OnInteract(playerController);
            }
        }
    }
}
