using Fusion;
using Outbreak.Interaction;
using UnityEngine;

public class PlayerInteractionDetector : NetworkBehaviour
{
    [Header("Detection Settings")]
    [SerializeField] private float detectRadius = 2.5f;
    [SerializeField] private float rayDistance = 3.5f;
    [SerializeField] private LayerMask interactableLayer = ~0; // Mặc định quét mọi layer hoặc Interactable layer

    private PlayerController playerController;
    private IInteractable currentInteractable;
    private float currentHoldTimer = 0f;
    private bool isHolding = false;

    public bool IsLocalPlayer => (Object == null || !Object.IsValid) || HasInputAuthority;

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
        if (Object == null || !Object.IsValid || Runner == null || !Runner.IsRunning)
        {
            DetectInteractable();
            HandleInteractionInput(Time.deltaTime);
        }
    }

    private void DetectInteractable()
    {
        IInteractable found = null;
        Camera cam = Camera.main;

        // 1. Raycast từ vị trí tầm mắt / ngực nhân vật theo hướng nhìn của Camera (tránh bị lệch khoảng cách 3rd person)
        Vector3 rayOrigin = transform.position + Vector3.up * 1.2f;
        Vector3 rayDirection = cam != null ? cam.transform.forward : transform.forward;
        Ray ray = new Ray(rayOrigin, rayDirection);

        if (Physics.Raycast(ray, out RaycastHit hit, rayDistance, interactableLayer, QueryTriggerInteraction.Collide))
        {
            // Bỏ qua chính collider của người chơi
            if (!hit.transform.IsChildOf(transform))
            {
                found = hit.collider.GetComponentInParent<IInteractable>()
                     ?? hit.collider.GetComponent<IInteractable>()
                     ?? hit.collider.GetComponentInChildren<IInteractable>();
            }
        }

        // 2. Nếu raycast không trúng, quét Sphere quanh nhân vật
        if (found == null)
        {
            Collider[] colliders = Physics.OverlapSphere(transform.position + Vector3.up * 0.8f, detectRadius, interactableLayer, QueryTriggerInteraction.Collide);
            float closestDist = float.MaxValue;

            foreach (var col in colliders)
            {
                if (col.transform.IsChildOf(transform)) continue;

                var interactable = col.GetComponentInParent<IInteractable>()
                                ?? col.GetComponent<IInteractable>()
                                ?? col.GetComponentInChildren<IInteractable>();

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
            // Kiểm tra tính hợp lệ liên tục và cập nhật prompt động (ví dụ đổi giữa Mở và Đóng)
            if (!currentInteractable.CanInteract(playerController))
            {
                currentInteractable = null;
                if (InteractionUI.Instance != null) InteractionUI.Instance.Hide();
            }
            else if (!isHolding && InteractionUI.Instance != null)
            {
                InteractionUI.Instance.ShowPrompt(
                    currentInteractable.GetInteractionPrompt(playerController),
                    currentInteractable.InteractionType == InteractType.Hold,
                    0f
                );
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

        if (!isKeyDown && !wasPressedThisFrame)
        {
            try
            {
                if (Input.GetKey(KeyCode.E)) isKeyDown = true;
                if (Input.GetKeyDown(KeyCode.E)) wasPressedThisFrame = true;
            }
            catch { }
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
                isHolding = true;
                currentHoldTimer += dt;
                float progress = Mathf.Clamp01(currentHoldTimer / currentInteractable.HoldDuration);

                currentInteractable.OnHoldProgress(playerController, progress);
                if (InteractionUI.Instance != null)
                {
                    // Nếu là Generator, hiển thị đúng % theo tổng thời gian sửa
                    float displayProgress = progress;
                    if (currentInteractable is GeneratorInteractable gen)
                    {
                        displayProgress = Mathf.Clamp01(gen.RepairProgress / gen.HoldDuration);
                    }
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
            var interactable = netObj.GetComponent<IInteractable>()
                            ?? netObj.GetComponentInChildren<IInteractable>()
                            ?? netObj.GetComponentInParent<IInteractable>();

            if (interactable != null && interactable.CanInteract(playerController))
            {
                interactable.OnInteract(playerController);
            }
        }
    }
}
