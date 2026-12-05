using System;
using Fusion;
using Outbreak.Character;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Interaction
{
    [DisallowMultipleComponent]
    public class NetworkSessionMutex : NetworkBehaviour
    {
        public const string BusyPromptText = "Currently in use";

        [SerializeField, Min(0.5f)] private float maxHoldDistance = 5f;
        [SerializeField, Min(0.25f)] private float acquireTimeoutSeconds = 2f;

        [Networked] public PlayerRef CurrentOccupant { get; private set; }
        [Networked] public NetworkBool IsLocked { get; private set; }

        public bool IsNetworkReady => _isSpawned && Runner != null && Object != null && Object.IsValid;
        public bool IsPendingAcquire => _isPendingAcquire;
        public float MaxHoldDistance => maxHoldDistance;

        public event Action<PlayerRef> OnOccupantChanged;
        public event Action OnLocalSessionLost;

        private bool _isSpawned;
        private Collider _cachedCollider;
        private PlayerRef _lastObservedOccupant = PlayerRef.None;
        private PlayerRef _offlineOccupant = PlayerRef.None;
        private bool _offlineLocked;
        private bool _isPendingAcquire;
        private int _pendingRequestId;
        private float _pendingAcquireDeadline;
        private Action<bool> _pendingAcquireCallback;

        private void Awake()
        {
            _cachedCollider = GetComponent<Collider>();
        }

        public override void Spawned()
        {
            _isSpawned = true;
            _lastObservedOccupant = CurrentOccupant;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _isSpawned = false;
            CancelPendingAcquire(invokeFailure: true);
        }

        private void OnDisable()
        {
            CancelPendingAcquire(invokeFailure: true);
        }

        private void Update()
        {
            if (_isPendingAcquire && Time.unscaledTime >= _pendingAcquireDeadline)
                CancelPendingAcquire(invokeFailure: true);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;
            ValidateOccupantOnHost();
        }

        public override void Render()
        {
            if (!IsNetworkReady) return;

            PlayerRef current = CurrentOccupant;
            if (current == _lastObservedOccupant) return;

            PlayerRef previous = _lastObservedOccupant;
            _lastObservedOccupant = current;

            OnOccupantChanged?.Invoke(current);

            if (previous != PlayerRef.None && previous == Runner.LocalPlayer && current != previous)
                OnLocalSessionLost?.Invoke();
        }

        public bool CanAcquire(PlayerRef player)
        {
            if (!IsNetworkReady)
                return !_offlineLocked || _offlineOccupant == PlayerRef.None || _offlineOccupant == player;

            if (!IsLocked || CurrentOccupant == PlayerRef.None)
                return true;

            return CurrentOccupant == player;
        }

        public bool IsOccupiedByOther(PlayerRef player)
        {
            if (!IsNetworkReady)
                return _offlineLocked && _offlineOccupant != PlayerRef.None && _offlineOccupant != player;

            return IsLocked && CurrentOccupant != PlayerRef.None && CurrentOccupant != player;
        }

        public bool IsOccupiedBy(PlayerRef player)
        {
            if (!IsNetworkReady)
                return _offlineLocked && _offlineOccupant != PlayerRef.None && _offlineOccupant == player;

            return IsLocked && CurrentOccupant != PlayerRef.None && CurrentOccupant == player;
        }

        public void RequestAcquire(PlayerRef requester, Action<bool> onResult = null)
        {
            if (!IsNetworkReady)
            {
                bool granted = !_offlineLocked || _offlineOccupant == PlayerRef.None || _offlineOccupant == requester;
                if (granted)
                {
                    _offlineOccupant = requester;
                    _offlineLocked = true;
                }
                onResult?.Invoke(granted);
                return;
            }

            if (requester == PlayerRef.None)
                requester = Runner.LocalPlayer;

            if (requester == PlayerRef.None)
            {
                onResult?.Invoke(false);
                return;
            }

            if (HasStateAuthority)
            {
                ValidateOccupantOnHost();
                bool granted = InternalTryAcquire(requester);
                onResult?.Invoke(granted);
                return;
            }

            if (_isPendingAcquire)
            {
                onResult?.Invoke(false);
                return;
            }

            _isPendingAcquire = true;
            _pendingRequestId++;
            _pendingAcquireDeadline = Time.unscaledTime + acquireTimeoutSeconds;
            _pendingAcquireCallback = onResult;
            RPC_RequestAcquire(requester, _pendingRequestId);
        }

        public void Release(PlayerRef requester)
        {
            if (!IsNetworkReady)
            {
                if (_offlineOccupant == requester || requester == PlayerRef.None)
                {
                    _offlineOccupant = PlayerRef.None;
                    _offlineLocked = false;
                }
                return;
            }

            if (requester == PlayerRef.None)
                requester = Runner.LocalPlayer;

            if (HasStateAuthority)
            {
                InternalRelease(requester);
            }
            else
            {
                CancelPendingAcquire(invokeFailure: false);
                RPC_RequestRelease(requester);
            }
        }

        public void ForceRelease()
        {
            if (!IsNetworkReady)
            {
                _offlineOccupant = PlayerRef.None;
                _offlineLocked = false;
                return;
            }

            if (!HasStateAuthority) return;
            InternalForceRelease();
        }

        public void HandlePlayerLeft(PlayerRef leftPlayer)
        {
            if (!IsNetworkReady || !HasStateAuthority) return;
            if (CurrentOccupant == leftPlayer)
                InternalForceRelease();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestAcquire(PlayerRef requester, int requestId, RpcInfo info = default)
        {
            PlayerRef effectiveRequester = info.Source != PlayerRef.None ? info.Source : requester;
            ValidateOccupantOnHost();
            bool granted = effectiveRequester != PlayerRef.None && InternalTryAcquire(effectiveRequester);
            RPC_RespondAcquire(effectiveRequester, requestId, granted);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_RespondAcquire([RpcTarget] PlayerRef target, int requestId, NetworkBool granted)
        {
            if (!_isPendingAcquire || requestId != _pendingRequestId)
                return;

            Action<bool> callback = _pendingAcquireCallback;
            _isPendingAcquire = false;
            _pendingAcquireCallback = null;
            callback?.Invoke(granted);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestRelease(PlayerRef requester, RpcInfo info = default)
        {
            PlayerRef effectiveRequester = info.Source != PlayerRef.None ? info.Source : requester;
            InternalRelease(effectiveRequester);
        }

        private bool InternalTryAcquire(PlayerRef requester)
        {
            if (!IsLocked || CurrentOccupant == PlayerRef.None || CurrentOccupant == requester)
            {
                CurrentOccupant = requester;
                IsLocked = true;
                return true;
            }
            return false;
        }

        private void InternalRelease(PlayerRef requester)
        {
            if (CurrentOccupant == requester || requester == PlayerRef.None)
                InternalForceRelease();
        }

        private void InternalForceRelease()
        {
            CurrentOccupant = PlayerRef.None;
            IsLocked = false;
        }

        private void CancelPendingAcquire(bool invokeFailure)
        {
            if (!_isPendingAcquire) return;

            Action<bool> callback = _pendingAcquireCallback;
            _isPendingAcquire = false;
            _pendingAcquireCallback = null;

            if (invokeFailure)
                callback?.Invoke(false);
        }

        private void ValidateOccupantOnHost()
        {
            if (!IsLocked || CurrentOccupant == PlayerRef.None)
                return;

            if (!IsPlayerActive(CurrentOccupant))
            {
                InternalForceRelease();
                return;
            }

            NetworkObject playerObj = ResolvePlayerObject(CurrentOccupant);
            if (playerObj == null || !playerObj.IsValid || !playerObj.gameObject.activeInHierarchy)
            {
                InternalForceRelease();
                return;
            }

            if (IsOccupantIncapacitatedOrStunned(playerObj))
            {
                InternalForceRelease();
                return;
            }

            Vector3 referencePos = _cachedCollider != null
                ? _cachedCollider.ClosestPoint(playerObj.transform.position)
                : transform.position;

            float sqrDistance = (playerObj.transform.position - referencePos).sqrMagnitude;
            if (sqrDistance > maxHoldDistance * maxHoldDistance)
                InternalForceRelease();
        }

        private bool IsPlayerActive(PlayerRef player)
        {
            foreach (PlayerRef activePlayer in Runner.ActivePlayers)
            {
                if (activePlayer == player)
                    return true;
            }
            return false;
        }

        private NetworkObject ResolvePlayerObject(PlayerRef player)
        {
            if (Runner.TryGetPlayerObject(player, out NetworkObject directObj) && directObj != null && directObj.IsValid)
                return directObj;

            for (int i = 0; i < PlayerController.AllPlayers.Count; i++)
            {
                PlayerController controller = PlayerController.AllPlayers[i];
                if (controller != null && controller.Object != null && controller.Object.IsValid
                    && controller.Runner == Runner && controller.Object.InputAuthority == player)
                    return controller.Object;
            }

            for (int i = 0; i < PlayerState.AllPlayers.Count; i++)
            {
                PlayerState state = PlayerState.AllPlayers[i];
                if (state != null && state.Object != null && state.Object.IsValid
                    && state.Runner == Runner && state.Object.InputAuthority == player)
                    return state.Object;
            }

            return null;
        }

        private static bool IsOccupantIncapacitatedOrStunned(NetworkObject playerObj)
        {
            CharacterControllerBase character = playerObj.GetComponent<CharacterControllerBase>();
            if (character != null && (character.IsStunned || character.NPCDetentionPanelTimeRemaining > 0f))
                return true;

            PlayerState state = playerObj.GetComponent<PlayerState>();
            if (state != null && state.IsNetworkReady)
            {
                if (state.IsIncapacitated)
                    return true;
                if (state.IsInfected && state.InfectedHealth <= 0f)
                    return true;
            }

            return false;
        }
    }
}
