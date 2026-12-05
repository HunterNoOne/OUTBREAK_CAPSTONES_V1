using System;
using Fusion;
using Outbreak.Interaction;
using Outbreak.Inventory;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Crafting
{
    public enum CraftingResult : byte
    {
        Started,
        Completed,
        Cancelled,
        MissingIngredients,
        InventoryFull,
        InvalidPlayer,
        StationBusy
    }

    public sealed class CraftingStationInteractable : NetworkInteractableObject, ILocalClientInteractable
    {
        [Header("Crafting Station")]
        [SerializeField] private CraftingStationType stationType = CraftingStationType.Medical;
        [SerializeField] private CraftingRecipeDatabase recipeDatabase;
        [SerializeField] private NetworkSessionMutex sessionMutex;

        private PlayerRef _activeSessionPlayer = PlayerRef.None;
        private bool _wasCraftingUIOpen;

        [Networked] public NetworkBool IsCrafting { get; private set; }
        [Networked] public NetworkId ActiveCrafterId { get; private set; }
        [Networked] public NetworkString<_32> ActiveRecipeId { get; private set; }
        [Networked] private TickTimer CraftTimer { get; set; }
        [Networked] private int CrafterHitSequenceAtStart { get; set; }

        public CraftingRecipeDatabase RecipeDatabase => recipeDatabase;
        public CraftingRecipe ActiveRecipe => recipeDatabase != null
            ? recipeDatabase.GetById(ActiveRecipeId.ToString())
            : null;
        public float RemainingTime => Runner != null && CraftTimer.IsRunning
            ? CraftTimer.RemainingTime(Runner) ?? 0f
            : 0f;
        public float Progress
        {
            get
            {
                CraftingRecipe recipe = ActiveRecipe;
                return recipe != null && recipe.craftDuration > 0f
                    ? 1f - Mathf.Clamp01(RemainingTime / recipe.craftDuration)
                    : 0f;
            }
        }

        private void Awake()
        {
            if (sessionMutex == null) sessionMutex = GetComponent<NetworkSessionMutex>();
            interactionType = InteractType.Instant;
            promptMessage = "Open Medical Station";
            maxInteractionDistance = 3f;
        }

        private void OnEnable()
        {
            if (sessionMutex != null)
                sessionMutex.OnLocalSessionLost += HandleLocalSessionLost;
        }

        private void OnDisable()
        {
            if (sessionMutex != null)
                sessionMutex.OnLocalSessionLost -= HandleLocalSessionLost;
            _wasCraftingUIOpen = false;
            ReleaseSessionMutex();
        }

        private void OnDestroy()
        {
            if (sessionMutex != null)
                sessionMutex.OnLocalSessionLost -= HandleLocalSessionLost;
            _wasCraftingUIOpen = false;
            ReleaseSessionMutex();
        }

        private void Update()
        {
            if (_wasCraftingUIOpen && !CraftingUI.IsOpen)
            {
                _wasCraftingUIOpen = false;
                ReleaseSessionMutex();
            }
        }

        public override bool CanInteract(PlayerController player)
        {
            if (!base.CanInteract(player) || !CanUseCraftingStation(player)) return false;
            if (sessionMutex != null && sessionMutex.IsOccupiedByOther(ResolvePlayerRef(player)))
                return false;
            return !IsCrafting || (player.Object != null && player.Object.Id == ActiveCrafterId);
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            PlayerState state = player != null ? player.GetComponent<PlayerState>() : null;
            if (state == null || (!state.IsSurvivor && !state.IsDCA)) return string.Empty;
            if (state.IsIncapacitated) return "Cannot craft while incapacitated";
            if (sessionMutex != null && sessionMutex.IsOccupiedByOther(ResolvePlayerRef(player)))
                return NetworkSessionMutex.BusyPromptText;
            if (IsCrafting && (player.Object == null || player.Object.Id != ActiveCrafterId))
                return "Medical station is currently in use";
            return "[E] Open Medical Crafting Station";
        }

        public void OnLocalInteract(PlayerController player)
        {
            if (player == null || !CanInteract(player)) return;

            if (sessionMutex != null)
            {
                PlayerRef localRef = ResolvePlayerRef(player);
                sessionMutex.RequestAcquire(localRef, granted =>
                {
                    if (!granted)
                    {
                        Outbreak.UI.ItemToastNotificationUI.ShowNotification(NetworkSessionMutex.BusyPromptText);
                        return;
                    }
                    if (!this || !CanInteract(player))
                    {
                        sessionMutex.Release(localRef);
                        return;
                    }
                    _activeSessionPlayer = localRef;
                    _wasCraftingUIOpen = true;
                    CraftingUI.Open(this, player);
                });
                return;
            }

            CraftingUI.Open(this, player);
        }

        public override void OnInteract(PlayerController player)
        {
            if (player == null || !CanInteract(player)) return;
            if (sessionMutex != null) return;

            if (player.HasInputAuthority)
                CraftingUI.Open(this, player);

            if (HasStateAuthority && player.Object != null)
                RPC_OpenFor(player.Object.InputAuthority);
        }

        private void HandleLocalSessionLost()
        {
            _activeSessionPlayer = PlayerRef.None;
            _wasCraftingUIOpen = false;
            if (CraftingUI.IsOpen && CraftingUI.Instance != null)
                CraftingUI.Instance.Close(true);
        }

        private void ReleaseSessionMutex()
        {
            if (sessionMutex != null && _activeSessionPlayer != PlayerRef.None)
            {
                PlayerRef holder = _activeSessionPlayer;
                _activeSessionPlayer = PlayerRef.None;
                sessionMutex.Release(holder);
            }
        }

        private static PlayerRef ResolvePlayerRef(PlayerController player)
        {
            if (player == null) return PlayerRef.None;
            if (player.Object != null && player.Object.IsValid && player.Object.InputAuthority != PlayerRef.None)
                return player.Object.InputAuthority;
            if (player.Runner != null)
                return player.Runner.LocalPlayer;
            return PlayerRef.None;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !IsCrafting) return;
            if (!TryGetCrafter(out PlayerController player) || ShouldCancel(player))
            {
                CancelCraft(CraftingResult.Cancelled);
                return;
            }
            if (CraftTimer.Expired(Runner)) CompleteCraft(player);
        }

        public void RequestCraft(PlayerController player, string recipeId)
        {
            if (player == null || player.Object == null || string.IsNullOrEmpty(recipeId)) return;
            RPC_RequestCraft(player.Object.Id, recipeId);
        }

        public void RequestCancel(PlayerController player)
        {
            if (player == null || player.Object == null) return;
            RPC_RequestCancel(player.Object.Id);
        }

        public bool IsCrafter(PlayerController player)
            => player != null && player.Object != null && IsCrafting && player.Object.Id == ActiveCrafterId;

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestCraft(NetworkId playerId, NetworkString<_32> recipeId, RpcInfo info = default)
        {
            if (!TryResolveAuthorizedPlayer(playerId, info, out PlayerController player))
            {
                SendResult(info.Source, CraftingResult.InvalidPlayer);
                return;
            }
            if (IsCrafting)
            {
                SendResult(player.Object.InputAuthority, CraftingResult.StationBusy);
                return;
            }
            CraftingRecipe recipe = recipeDatabase != null ? recipeDatabase.GetById(recipeId.ToString()) : null;
            if (recipe == null || recipe.stationType != stationType || !CanUseCraftingStation(player)
                || !IsWithinReachAndVisible(player))
            {
                SendResult(player.Object.InputAuthority, CraftingResult.InvalidPlayer);
                return;
            }
            InventoryManager inventory = player.Inventory;
            if (inventory == null || !HasAllIngredients(inventory, recipe))
            {
                SendResult(player.Object.InputAuthority, CraftingResult.MissingIngredients);
                return;
            }
            if (!inventory.CanCraft(recipe))
            {
                SendResult(player.Object.InputAuthority, CraftingResult.InventoryFull);
                return;
            }

            IsCrafting = true;
            ActiveCrafterId = player.Object.Id;
            ActiveRecipeId = recipe.recipeId;
            CrafterHitSequenceAtStart = player.GetComponent<PlayerState>().StatusHitSequence;
            CraftTimer = TickTimer.CreateFromSeconds(Runner, Mathf.Max(0.1f, recipe.craftDuration));
            SendResult(player.Object.InputAuthority, CraftingResult.Started);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestCancel(NetworkId playerId, RpcInfo info = default)
        {
            if (!IsCrafting || playerId != ActiveCrafterId) return;
            if (!TryResolveAuthorizedPlayer(playerId, info, out _)) return;
            CancelCraft(CraftingResult.Cancelled);
        }

        private void CompleteCraft(PlayerController player)
        {
            CraftingRecipe recipe = ActiveRecipe;
            InventoryManager inventory = player != null ? player.Inventory : null;
            PlayerRef playerRef = player != null && player.Object != null
                ? player.Object.InputAuthority
                : PlayerRef.None;

            if (recipe == null || inventory == null || !HasAllIngredients(inventory, recipe))
            {
                CancelCraft(CraftingResult.MissingIngredients);
                return;
            }
            if (!inventory.CanCraft(recipe))
            {
                CancelCraft(CraftingResult.InventoryFull);
                return;
            }
            if (!inventory.TryCraftTransaction(recipe))
            {
                CancelCraft(CraftingResult.InventoryFull);
                return;
            }

            ClearCraftState();
            CraftingEvents.RaiseItemCrafted(playerRef, recipe);
            SendResult(playerRef, CraftingResult.Completed);
        }

        private void CancelCraft(CraftingResult reason)
        {
            PlayerRef player = PlayerRef.None;
            if (TryGetCrafter(out PlayerController controller) && controller.Object != null)
                player = controller.Object.InputAuthority;
            ClearCraftState();
            SendResult(player, reason);
        }

        private void ClearCraftState()
        {
            IsCrafting = false;
            ActiveCrafterId = default;
            ActiveRecipeId = default;
            CraftTimer = default;
            CrafterHitSequenceAtStart = 0;
        }

        private bool ShouldCancel(PlayerController player)
        {
            PlayerState state = player.GetComponent<PlayerState>();
            return !CanUseCraftingStation(player) || player.IsStunned
                || state.StatusHitSequence != CrafterHitSequenceAtStart
                || !IsWithinReachAndVisible(player)
                || !HasAllIngredients(player.Inventory, ActiveRecipe);
        }

        private static bool CanUseCraftingStation(PlayerController player)
        {
            PlayerState state = player != null ? player.GetComponent<PlayerState>() : null;
            return state != null && (state.IsSurvivor || state.IsDCA) && !state.IsIncapacitated;
        }

        private bool IsWithinReachAndVisible(PlayerController player)
        {
            if (player == null || Vector3.Distance(transform.position, player.transform.position) > maxInteractionDistance)
                return false;
            Vector3 origin = player.transform.position + Vector3.up;
            Vector3 target = transform.position + Vector3.up;
            Vector3 delta = target - origin;
            RaycastHit[] hits = Physics.RaycastAll(origin, delta.normalized, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(player.transform) || hit.collider.transform.IsChildOf(transform))
                    continue;
                return false;
            }
            return true;
        }

        private static bool HasAllIngredients(InventoryManager inventory, CraftingRecipe recipe)
        {
            if (inventory == null || recipe == null || recipe.ingredients == null) return false;
            foreach (CraftingIngredient ingredient in recipe.ingredients)
            {
                if (inventory.CountItem(ingredient.itemId) < ingredient.amount) return false;
            }
            return true;
        }

        private PlayerController FindLocalPlayer(PlayerRef target)
        {
            NetworkObject registered = Runner.GetPlayerObject(target);
            if (registered != null)
            {
                PlayerController fromRegistry = registered.GetComponent<PlayerController>();
                if (fromRegistry != null) return fromRegistry;
            }

            foreach (PlayerController candidate in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            {
                if (candidate.Object != null && candidate.Object.IsValid
                    && candidate.Object.InputAuthority == target)
                    return candidate;
            }
            return null;
        }

        private bool TryGetCrafter(out PlayerController player)
        {
            player = null;
            if (Runner == null || !ActiveCrafterId.IsValid || !Runner.TryFindObject(ActiveCrafterId, out NetworkObject obj))
                return false;
            player = obj.GetComponent<PlayerController>();
            return player != null;
        }

        private bool TryResolveAuthorizedPlayer(
            NetworkId playerId,
            RpcInfo info,
            out PlayerController player)
        {
            player = null;
            if (Runner == null || !Runner.TryFindObject(playerId, out NetworkObject obj)) return false;
            bool authorized = obj.InputAuthority == info.Source
                || (info.Source == PlayerRef.None && Runner.IsServer && obj.InputAuthority == Runner.LocalPlayer);
            if (!authorized) return false;
            player = obj.GetComponent<PlayerController>();
            return player != null;
        }

        private void SendResult(PlayerRef target, CraftingResult result)
        {
            if (target != PlayerRef.None) RPC_CraftingResult(target, result);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_OpenFor(PlayerRef target)
        {
            if (Runner == null || Runner.LocalPlayer != target) return;
            PlayerController player = FindLocalPlayer(target);
            if (player != null) CraftingUI.Open(this, player);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_CraftingResult(PlayerRef target, CraftingResult result)
        {
            if (Runner != null && Runner.LocalPlayer == target)
                CraftingUI.DeliverResult(this, result);
        }
    }
}
