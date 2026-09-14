using Fusion;
using Outbreak.Interaction;
using Outbreak.Interaction.Implementations;
using UnityEngine;

public class PlayerInteractionDetector : NetworkBehaviour
{
    [Header("Detection Settings")]
    [SerializeField] private float detectRadius = 2.5f;
    [SerializeField] private float rayDistance = 3.0f;
    [SerializeField] private LayerMask interactableLayer = ~0; // Mặc định quét mọi layer hoặc Interactable layer

    private PlayerController playerController;
    private IInteractable currentInteractable;
    private float currentHoldTimer = 0f;
    private bool isHolding = false;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
    }

    public override void Render()
    {
        // Khi chạy trong Fusion Networked: Chỉ Client sở hữu Player (Input Authority) mới chạy
        if (Object != null && Object.IsValid)
        {
            if (!HasInputAuthority) return;

            DetectInteractable();
            HandleInteractionInput(Runner != null ? Runner.DeltaTime : Time.deltaTime);
        }
    }

    private void Update()
    {
        // Fallback khi test local Scene không chạy qua Fusion Runner (Object == null hoặc chưa Spawn)
        if (Object == null || !Object.IsValid)
        {
            DetectInteractable();
            HandleInteractionInput(Time.deltaTime);
        }
    }

    private void DetectInteractable()
    {
        IInteractable found = null;
        Camera cam = Camera.main;

        // 1. Ưu tiên Raycast từ chính giữa tâm ngắm Camera
        // Chỉ chấp nhận kết quả raycast nếu mục tiêu THỰC SỰ tương tác được (CanInteract).
        // Nếu không kiểm tra CanInteract ở đây, raycast trúng bất kỳ vật gì có IInteractable
        // (cửa, máy phát điện, đồng đội chưa gục...) sẽ chặn luôn bước Sphere fallback ở dưới,
        // khiến đồng đội đang gục ngã ngay sát bên không được phát hiện khi crosshair lệch mục tiêu.
        if (cam != null)
        {
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, rayDistance, interactableLayer, QueryTriggerInteraction.Collide))
            {
                var hitInteractable = hit.collider.GetComponentInParent<IInteractable>();
                if (hitInteractable != null && hitInteractable.CanInteract(playerController))
                {
                    found = hitInteractable;
                }
            }
        }

        // 2. Nếu raycast không trúng, quét Sphere quanh nhân vật
        if (found == null)
        {
            Collider[] colliders = Physics.OverlapSphere(transform.position, detectRadius, interactableLayer, QueryTriggerInteraction.Collide);
            float closestDist = float.MaxValue;

            foreach (var col in colliders)
            {
                var interactable = col.GetComponentInParent<IInteractable>();
                if (interactable != null && interactable.CanInteract(playerController))
                {
                    float d = Vector3.Distance(transform.position, col.transform.position);
                    if (d < closestDist)
                    {
                        closestDist = d;
                        found = interactable;
                    }
                }
            }
        }

        // Nếu đang trong quá trình giữ phím (isHolding), giữ nguyên mục tiêu hiện tại miễn là vẫn trong tầm tương tác
        if (isHolding && currentInteractable != null)
        {
            if (!currentInteractable.CanInteract(playerController))
            {
                CancelHold();
                currentInteractable = null;
                if (InteractionUI.Instance != null) InteractionUI.Instance.Hide();
            }
            return;
        }

        // Cập nhật mục tiêu tương tác khi không đang giữ
        if (found != currentInteractable)
        {
            currentInteractable = found;

            if (currentInteractable != null && currentInteractable.CanInteract(playerController))
            {
                if (InteractionUI.Instance != null)
                {
                    InteractionUI.Instance.ShowPrompt(
                        currentInteractable.GetInteractionPrompt(playerController),
                        currentInteractable.InteractionType == InteractType.Hold,
                        0f
                    );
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
            // Kiểm tra tính hợp lệ liên tục
            if (!currentInteractable.CanInteract(playerController))
            {
                currentInteractable = null;
                if (InteractionUI.Instance != null) InteractionUI.Instance.Hide();
            }
            else
            {
                // Cập nhật prompt liên tục để hiển thị % thay đổi (nếu có)
                if (InteractionUI.Instance != null)
                {
                    float currentProgress = 0f;
                    if (currentInteractable is GeneratorInteractable gen)
                    {
                        currentProgress = Mathf.Clamp01(gen.RepairProgress / gen.HoldDuration);
                    }
                    else if (isHolding)
                    {
                        currentProgress = Mathf.Clamp01(currentHoldTimer / currentInteractable.HoldDuration);
                    }

                    InteractionUI.Instance.ShowPrompt(
                        currentInteractable.GetInteractionPrompt(playerController),
                        currentInteractable.InteractionType == InteractType.Hold,
                        currentProgress
                    );
                }
            }
        }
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
                    if (currentInteractable is GeneratorInteractable gen)
                    {
                        if (Runner != null)
                        {
                            gen.RPC_StartRepairing(Runner.LocalPlayer);
                        }
                    }
                    else if (currentInteractable is RescueInteractable rescue)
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
                    float displayProgress = 0f;
                    if (currentInteractable is GeneratorInteractable gen)
                    {
                        displayProgress = Mathf.Clamp01(gen.RepairProgress / gen.HoldDuration);
                    }
                    else
                    {
                        displayProgress = Mathf.Clamp01(currentHoldTimer / currentInteractable.HoldDuration);
                    }
                    InteractionUI.Instance.UpdateProgress(displayProgress);
                }

                if (!(currentInteractable is GeneratorInteractable))
                {
                    if (currentHoldTimer >= currentInteractable.HoldDuration)
                    {
                        TriggerInteract(currentInteractable);
                        CancelHold();
                    }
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
            if (currentInteractable is GeneratorInteractable gen && isHolding)
            {
                if (Runner != null)
                {
                    gen.RPC_StopRepairing(Runner.LocalPlayer);
                }
            }
            else if (currentInteractable is RescueInteractable rescue && isHolding)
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

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_TriggerInteractNetwork(NetworkId targetNetworkId)
    {
        if (Runner != null && Runner.TryFindObject(targetNetworkId, out NetworkObject netObj))
        {
            var interactable = netObj.GetComponent<IInteractable>();
            if (interactable != null && interactable.CanInteract(playerController))
            {
                interactable.OnInteract(playerController);
            }
        }
    }
}
