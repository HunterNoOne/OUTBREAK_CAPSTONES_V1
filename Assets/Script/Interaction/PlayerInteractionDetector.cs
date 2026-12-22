using System;
using System.Collections.Generic;
using Fusion;
using Outbreak.CameraRepairTask;
using Outbreak.CircuitMinigame;
using Outbreak.Crafting;
using Outbreak.Game;
using Outbreak.Infected;
using Outbreak.Interaction;
using Outbreak.Interaction.GeneratorPuzzle;
using Outbreak.Interaction.Implementations;
using Outbreak.Inventory;
using Outbreak.Inventory.ItemBehaviors;
using Outbreak.PasswordDoor;
using Outbreak.WireTask;
using OUTBREAK.DCA;
using OUTBREAK.Game;
using UnityEngine;

public class PlayerInteractionDetector : NetworkBehaviour
{
    private const float SlimeThrowRequestInterval = 0.5f;
    private const float TransformerLeakRequestInterval = 0.5f;

    [Header("Detection Settings")]
    [SerializeField] private float detectRadius = 2.5f;
#pragma warning disable CS0414
    [SerializeField] private float rayDistance = 3.0f;
#pragma warning restore CS0414
    [SerializeField] private LayerMask interactableLayer = ~0;

    public static NetworkObject CurrentActor { get; private set; }
    public static int LastWorldInteractFrame { get; private set; } = -1;
    public static bool SlimeCleanKeyActive { get; private set; }

    public bool HasActiveTarget => currentInteractable != null && currentInteractable.CanInteract(playerController);

    private static readonly RaycastHit[] _raycastHitBuffer = new RaycastHit[32];
    private static readonly Collider[] _overlapColliderBuffer = new Collider[32];
    private static readonly List<Collider> _colliderScratch = new List<Collider>(8);

    private PlayerController playerController;
    private InfectedController infectedController;
    private PlayerState _cachedPlayerState;
    private InfectedSabotage _cachedInfectedSabotage;
    private IInteractable currentInteractable;
    private Camera _cachedCam;
    private NetworkString<_32> _lastCheckedHeldItemId;
    private bool _hasCheckedHeldItemId;
    private bool _lastHeldItemIsTablet;

    private float currentHoldTimer = 0f;
    private bool isHolding = false;
    private bool _wasHoldingUseItem = false;
    private float _sabotageRequestedAt;
    private float _slimeThrowRequestedAt = -100f;
    private float _transformerLeakRequestedAt = -100f;

    private sealed class RaycastHitDistanceComparer : IComparer<RaycastHit>
    {
        public static readonly RaycastHitDistanceComparer Instance = new RaycastHitDistanceComparer();
        public int Compare(RaycastHit x, RaycastHit y) => x.distance.CompareTo(y.distance);
    }

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        infectedController = GetComponent<InfectedController>();
        _cachedPlayerState = GetComponent<PlayerState>();
        _cachedInfectedSabotage = GetComponent<InfectedSabotage>();
    }

    private void OnDisable()
    {
        OutlineHighlighter.Instance?.ClearOutline();
    }

    public override void Render()
    {
        if (Object != null && Object.IsValid)
        {
            if (!HasInputAuthority) return;
            ProcessInteraction(Time.deltaTime);
        }
    }

    private void Update()
    {
        // Local scene fallback when not running under Fusion Runner.
        if (Object == null || !Object.IsValid)
            ProcessInteraction(Time.deltaTime);
    }

    public static bool TryResolveActor(
        PlayerController player,
        out PlayerState state,
        out NetworkObject actor,
        out bool stunned,
        out Vector3 position)
    {
        if (player != null)
        {
            state = player.GetComponent<PlayerState>();
            actor = player.Object;
            stunned = player.IsStunned;
            position = player.transform.position;
            return true;
        }

        actor = CurrentActor;
        if (actor == null || !actor.IsValid)
        {
            PlayerState local = PlayerState.FindLocalPlayer();
            actor = local != null ? local.Object : null;
        }

        if (actor == null || !actor.IsValid)
        {
            state = null;
            stunned = false;
            position = default;
            return false;
        }

        state = actor.GetComponent<PlayerState>();
        PlayerController controller = actor.GetComponent<PlayerController>();
        InfectedController infected = actor.GetComponent<InfectedController>();
        stunned = controller != null ? controller.IsStunned : infected != null && infected.IsStunned;
        position = actor.transform.position;
        return state != null;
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
        if (slot < 0 || slot >= InventoryManager.INVENTORY_SIZE) return false;

        var held = inv.Items[slot];
        if (held.IsEmpty)
        {
            _hasCheckedHeldItemId = false;
            return false;
        }

        if (_hasCheckedHeldItemId && held.ItemId == _lastCheckedHeldItemId)
            return _lastHeldItemIsTablet;

        _lastCheckedHeldItemId = held.ItemId;
        _hasCheckedHeldItemId = true;
        string itemId = held.ItemId.ToString();
        _lastHeldItemIsTablet = string.Equals(itemId, "item_dca_tablet", StringComparison.OrdinalIgnoreCase)
            || string.Equals(itemId, EvacQuizTabletBehavior.DefaultItemId, StringComparison.OrdinalIgnoreCase);
        return _lastHeldItemIsTablet;
    }

    private void SuppressWorldInteractionWhileHoldingTablet()
    {
        if (isHolding) CancelHold();
        SlimeCleanKeyActive = false;
        ClearCurrentInteractable();
    }

    private void ClearCurrentInteractable()
    {
        if (currentInteractable != null)
        {
            currentInteractable = null;
            OutlineHighlighter.Instance?.ClearOutline();
        }
        InteractionUI.Instance?.Hide();
    }

    private void ShowPromptFor(IInteractable interactable, float progress = 0f)
    {
        if (InteractionUI.Instance == null) return;

        string prompt = interactable.GetInteractionPrompt(playerController);
        if (!string.IsNullOrEmpty(prompt))
        {
            bool canAct = interactable.CanInteract(playerController);
            InteractionUI.Instance.ShowPrompt(
                prompt,
                canAct && interactable.InteractionType == InteractType.Hold,
                progress,
                canAct,
                PromptKey(interactable));
        }
        else
        {
            InteractionUI.Instance.Hide();
        }
    }

    private void OverrideUIForUseItem()
    {
        if (playerController != null && playerController.IsHoldingUseItem)
        {
            InteractionUI.Instance?.ShowPrompt("Using...", true, playerController.UseItemHoldProgress);
            _wasHoldingUseItem = true;
        }
        else if (_wasHoldingUseItem)
        {
            InteractionUI.Instance?.Hide();
            if (currentInteractable != null) ShowPromptFor(currentInteractable);
            _wasHoldingUseItem = false;
        }
    }

    private void DetectInteractable()
    {
        Camera cam = _cachedCam != null && _cachedCam.isActiveAndEnabled ? _cachedCam : (_cachedCam = Camera.main);
        bool isAimingAtInteractable = false;
        IInteractable found = cam != null ? FindTargetByRaycast(cam, out isAimingAtInteractable) : null;

        if (found == null)
            found = FindTargetByOverlap();

        bool highlightCrosshair = isAimingAtInteractable || (found != null && IsInteractableInRange(found));
        InteractionUI.Instance?.SetCrosshairState(highlightCrosshair);

        if (isHolding && currentInteractable != null)
        {
            if (!IsInteractableInRange(currentInteractable) || !currentInteractable.CanInteract(playerController))
            {
                CancelHold();
                ClearCurrentInteractable();
            }
            else
            {
                InteractionUI.Instance?.SetCrosshairState(true);
            }
            return;
        }

        if (found != currentInteractable)
        {
            if (currentInteractable != null)
                OutlineHighlighter.Instance?.ClearOutline();

            currentInteractable = found;

            if (currentInteractable != null)
            {
                OutlineHighlighter.Instance?.SetOutline(currentInteractable as Component);
                ShowPromptFor(currentInteractable);
            }
            else
            {
                InteractionUI.Instance?.Hide();
            }
        }
        else if (currentInteractable != null)
        {
            if (!IsInteractableInRange(currentInteractable))
            {
                if (isHolding) CancelHold();
                ClearCurrentInteractable();
            }
            else
            {
                float progress = isHolding ? Mathf.Clamp01(currentHoldTimer / currentInteractable.HoldDuration) : 0f;
                ShowPromptFor(currentInteractable, progress);
            }
        }
    }

    private IInteractable FindTargetByRaycast(Camera cam, out bool isAimingAtInteractable)
    {
        isAimingAtInteractable = false;
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        // Geometric camera aim bypasses room triggers/ceiling geometry that block physics raycasts.
        CameraRepairInteraction aimedCamera = FindAimedSlimeCamera(ray);
        if (aimedCamera != null)
        {
            isAimingAtInteractable = true;
            return aimedCamera;
        }

        IInteractable found = null;
        int hitCount = Physics.RaycastNonAlloc(ray, _raycastHitBuffer, 40f, interactableLayer, QueryTriggerInteraction.Collide);
        if (hitCount > 1)
            Array.Sort(_raycastHitBuffer, 0, hitCount, RaycastHitDistanceComparer.Instance);

        for (int i = 0; i < hitCount; i++)
        {
            var hit = _raycastHitBuffer[i];
            if (hit.collider.transform.IsChildOf(transform) || hit.collider.gameObject == gameObject)
                continue;

            var candidate = hit.collider.GetComponentInParent<IInteractable>();
            if (candidate != null)
            {
                if (ShouldIgnoreInteractable(candidate)) continue;
                if (candidate is RescueInteractable && !candidate.CanInteract(playerController)) continue;

                if (Vector3.Distance(transform.position, hit.collider.transform.position) <= 8f)
                    isAimingAtInteractable = true;

                if (IsInteractableInRange(candidate))
                    found = candidate;
                break;
            }

            if (!hit.collider.isTrigger) break;
        }

        if (hitCount > 0)
            Array.Clear(_raycastHitBuffer, 0, hitCount);

        return found;
    }

    private IInteractable FindTargetByOverlap()
    {
        float searchRadius = infectedController != null ? Mathf.Max(detectRadius, 4.0f) : detectRadius;
        int colCount = Physics.OverlapSphereNonAlloc(transform.position, searchRadius, _overlapColliderBuffer, interactableLayer, QueryTriggerInteraction.Collide);
        IInteractable found = null;
        float closestDist = float.MaxValue;

        for (int i = 0; i < colCount; i++)
        {
            var col = _overlapColliderBuffer[i];
            if (col.transform.IsChildOf(transform) || col.gameObject == gameObject)
                continue;

            var interactable = col.GetComponentInParent<IInteractable>();
            if (interactable == null) continue;

            if (interactable is CameraRepairInteraction slimeCamera && slimeCamera.IsSlimeThrowFor(playerController))
                continue;

            if (ShouldIgnoreInteractable(interactable) || !IsInteractableInRange(interactable))
                continue;
            if (interactable is RescueInteractable && !interactable.CanInteract(playerController))
                continue;

            Vector3 toCol = col.transform.position - transform.position;
            toCol.y = 0f;
            float angle = Vector3.Angle(transform.forward, toCol.normalized);
            bool isNearFeet = (interactable is ItemPickupInteractable && toCol.magnitude <= 1.2f)
                || (interactable is RescueInteractable && toCol.magnitude <= 1.8f);

            float maxAngle = (interactable is EBoxInteraction || interactable is FuelGeneratorInteractable || interactable is ITransformerBioLeakInteractable)
                             && infectedController != null
                ? 100f : 65f;
            if (angle > maxAngle && !isNearFeet)
                continue;

            float d = Vector3.Distance(transform.position, col.transform.position);
            if (d < closestDist)
            {
                closestDist = d;
                found = interactable;
            }
        }

        if (colCount > 0)
            Array.Clear(_overlapColliderBuffer, 0, colCount);

        return found;
    }

    private CameraRepairInteraction FindAimedSlimeCamera(Ray ray)
    {
        var cameras = CameraRepairInteraction.Instances;
        if (cameras.Count == 0) return null;

        CameraRepairInteraction best = null;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < cameras.Count; i++)
        {
            var camera = cameras[i];
            if (camera == null || !camera.isActiveAndEnabled) continue;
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

        if (interactable is CameraRepairInteraction)
            return CameraRepairInteraction.IsWithinSlimeRange(playerPos, comp.transform);

        if (interactable is DoorPasswordBoard dpb)
        {
            Vector3 diff = comp.transform.position - playerPos;
            diff.y = Mathf.Max(0f, Mathf.Abs(diff.y) - 1.5f);
            return diff.magnitude <= dpb.MaxInteractDistance;
        }

        float maxDist = (interactable is NetworkInteractableObject nio) ? Mathf.Max(nio.MaxInteractionDistance, 3.5f) : 3.5f;
        if (interactable is FuelGeneratorInteractable && infectedController != null)
            maxDist = Mathf.Max(maxDist, 4.5f);

        _colliderScratch.Clear();
        comp.GetComponentsInChildren(_colliderScratch);
        if (_colliderScratch.Count > 0)
        {
            float minDist = float.MaxValue;
            for (int i = 0; i < _colliderScratch.Count; i++)
            {
                var c = _colliderScratch[i];
                if (c == null || !c.enabled) continue;
                Vector3 closest = (c is MeshCollider mc && !mc.convex)
                    ? c.bounds.ClosestPoint(playerPos)
                    : c.ClosestPoint(playerPos);
                minDist = Mathf.Min(minDist, Vector3.Distance(closest, playerPos));
            }
            _colliderScratch.Clear();
            if (minDist <= maxDist) return true;
        }

        return Vector3.Distance(comp.transform.position, playerPos) <= maxDist;
    }

    private PlayerState GetCachedPlayerState()
    {
        if (_cachedPlayerState == null)
            _cachedPlayerState = GetComponent<PlayerState>();
        return _cachedPlayerState ?? PlayerState.FindLocalPlayer();
    }

    private bool ShouldIgnoreInteractable(IInteractable interactable)
    {
        PlayerState playerState = GetCachedPlayerState();

        if (playerState != null && playerState.IsInfected)
        {
            return interactable is not (ITransformerBioLeakInteractable
                or EBoxInteraction
                or FuelGeneratorInteractable
                or CameraRepairInteraction
                or GeneratorPuzzleInteractable
                or SecondaryRegulatorCircuitInteractable);
        }

        if (interactable is ItemPickupInteractable
            or CraftingStationInteractable
            or PlantPotInteractable
            or DoorPasswordBoard)
        {
            if (playerState != null && playerState.IsNetworkReady)
                return !playerState.IsSurvivor && !playerState.IsDCA;
        }

        return false;
    }

    private void HandleInteractionInput(float dt)
    {
        if (DCATabletScreenController.BlocksWorldInteraction || QuizUIController.BlocksWorldInteraction)
        {
            if (isHolding) CancelHold();
            return;
        }

        bool cleanWithZ = currentInteractable is CameraRepairInteraction slimeCamera
            && slimeCamera.IsSlimeCleanWithZFor(playerController);
        SlimeCleanKeyActive = cleanWithZ;

        bool repairWithP = currentInteractable is FuelGeneratorInteractable fuelGenRepair && fuelGenRepair.IsBroken;

        if (currentInteractable == null || !currentInteractable.CanInteract(playerController) || IsActorStunned())
        {
            if (isHolding) CancelHold();
            return;
        }

        ReadInteractKey(repairWithP, cleanWithZ, out bool isKeyDown, out bool wasPressedThisFrame);

        if (currentInteractable is CameraRepairInteraction slimeTarget && slimeTarget.IsSlimeThrowFor(playerController))
        {
            if (WasSlimeThrowKeyPressed() && Time.time - _slimeThrowRequestedAt > SlimeThrowRequestInterval)
            {
                _slimeThrowRequestedAt = Time.time;
                TriggerInteract(slimeTarget);
            }
            return;
        }

        if (currentInteractable is ITransformerBioLeakInteractable bioLeakTarget && bioLeakTarget.CanInfectedBioLeak(playerController))
        {
            if (WasSlimeThrowKeyPressed() && Time.time - _transformerLeakRequestedAt > TransformerLeakRequestInterval)
            {
                _transformerLeakRequestedAt = Time.time;
                if (TryResolveActor(playerController, out PlayerState actorState, out _, out _, out _))
                    bioLeakTarget.SabotageBioLeak(actorState);
            }
            return;
        }

        if (currentInteractable is EBoxInteraction eBox
            && eBox.GetNetworkSabotage(playerController) is InfectedSabotage sabotage)
        {
            HandleSabotageHold(eBox, sabotage, isKeyDown);
            return;
        }

        if (currentInteractable.InteractionType == InteractType.Instant)
        {
            if (wasPressedThisFrame) TriggerInteract(currentInteractable);
        }
        else if (currentInteractable.InteractionType == InteractType.Hold)
        {
            if (isKeyDown)
            {
                if (!isHolding)
                {
                    isHolding = true;
                    if (currentInteractable is RescueInteractable rescue && Runner != null)
                        rescue.RPC_StartRescuing(Runner.LocalPlayer);

                    if (currentInteractable is FuelGeneratorInteractable generator && generator.Object != null && generator.Object.IsValid)
                        GetInfectedSwinger()?.RequestHoldSwing(generator.Object);

                    if (currentInteractable is CameraRepairInteraction or ITransformerBioLeakInteractable)
                        GetCachedPlayerState()?.SetRepairingMachine(true);
                }

                currentHoldTimer += dt;
                InteractionUI.Instance?.UpdateProgress(Mathf.Clamp01(currentHoldTimer / currentInteractable.HoldDuration));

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

    private static void ReadInteractKey(bool repairWithP, bool cleanWithZ, out bool isKeyDown, out bool wasPressedThisFrame)
    {
        isKeyDown = false;
        wasPressedThisFrame = false;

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
    }

    private static bool WasSlimeThrowKeyPressed()
    {
        bool pressed = false;
        try
        {
            if (UnityEngine.InputSystem.Keyboard.current != null
                && UnityEngine.InputSystem.Keyboard.current.qKey.wasPressedThisFrame)
                pressed = true;
        }
        catch { }

        try
        {
            if (Input.GetKeyDown(KeyCode.Q)) pressed = true;
        }
        catch { }

        return pressed;
    }

    private string PromptKey(IInteractable interactable)
    {
        if (interactable is ITransformerBioLeakInteractable transformer && transformer.CanInfectedBioLeak(playerController))
            return "Q";

        if (interactable is CameraRepairInteraction camera)
        {
            if (camera.IsSlimeThrowFor(playerController)) return "Q";
            if (camera.IsSlimeCleanWithZFor(playerController)) return "Z";
        }

        if (interactable is FuelGeneratorInteractable generator)
        {
            PlayerState state = GetCachedPlayerState();
            bool isInfected = infectedController != null || (state != null && state.IsInfected);
            return (!isInfected && generator.IsBroken) ? "P" : "E";
        }

        return "E";
    }

    private void HandleSabotageHold(EBoxInteraction eBox, InfectedSabotage sabotage, bool isKeyDown)
    {
        if (!isKeyDown)
        {
            if (isHolding) CancelHold();
            return;
        }

        bool started = sabotage.IsSabotaging;
        if (!isHolding || (!started && Time.time - _sabotageRequestedAt > 0.5f))
        {
            isHolding = true;
            _sabotageRequestedAt = Time.time;
            eBox.BeginSabotage(sabotage);
        }

        float progress = eBox.SabotageProgress(sabotage);
        currentHoldTimer = progress * eBox.HoldDuration;
        InteractionUI.Instance?.UpdateProgress(progress);
    }

    private void CancelHold(bool isCompleted = false)
    {
        if (currentInteractable != null)
        {
            if (currentInteractable is RescueInteractable rescue && isHolding && Runner != null)
                rescue.RPC_StopRescuing(Runner.LocalPlayer);

            if (currentInteractable is CameraRepairInteraction or ITransformerBioLeakInteractable)
                GetCachedPlayerState()?.SetRepairingMachine(false);

            if (!isCompleted)
                currentInteractable.OnCancelInteract(playerController);
        }

        GetInfectedSwinger()?.RequestStopHoldSwing();
        isHolding = false;
        currentHoldTimer = 0f;
        InteractionUI.Instance?.UpdateProgress(0f);
    }

    private InfectedSabotage GetInfectedSwinger()
    {
        if (Object == null || !Object.IsValid) return null;
        PlayerState state = _cachedPlayerState != null ? _cachedPlayerState : (_cachedPlayerState = GetComponent<PlayerState>());
        if (state == null || !state.IsInfected) return null;
        InfectedSabotage sabotage = _cachedInfectedSabotage != null ? _cachedInfectedSabotage : (_cachedInfectedSabotage = GetComponent<InfectedSabotage>());
        return sabotage != null && sabotage.Object != null && sabotage.Object.IsValid ? sabotage : null;
    }

    private bool IsActorStunned()
    {
        if (playerController != null && playerController.IsStunned) return true;
        if (infectedController == null) infectedController = GetComponent<InfectedController>();
        return infectedController != null && infectedController.IsStunned;
    }

    private void TriggerInteract(IInteractable interactable)
    {
        if (interactable == null) return;

        if (interactable is CameraRepairInteraction cameraInteraction)
        {
            if (cameraInteraction.CanInteract(playerController))
                cameraInteraction.OnInteract(playerController);
            return;
        }

        if (interactable is ILocalClientInteractable localInteractable && interactable.CanInteract(playerController))
        {
            localInteractable.OnLocalInteract(playerController);
            return;
        }

        if (interactable is CraftingStationInteractable station && interactable.CanInteract(playerController))
            CraftingUI.Open(station, playerController);

        if (interactable is ChemicalMixingStation chemicalStation && interactable.CanInteract(playerController))
        {
            chemicalStation.OpenLocal(playerController);
            return;
        }

        if (interactable is NetworkBehaviour netBehaviour && netBehaviour.Object != null && netBehaviour.Object.IsValid)
        {
            LastWorldInteractFrame = Time.frameCount;
            RPC_TriggerInteractNetwork(netBehaviour.Object.Id);
        }
        else if (interactable.CanInteract(playerController))
        {
            LastWorldInteractFrame = Time.frameCount;
            interactable.OnInteract(playerController);
        }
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
