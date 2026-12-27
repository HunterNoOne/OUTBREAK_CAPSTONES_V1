using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace OUTBREAK.Lobby.QuizBattle
{
    /// <summary>
    /// Photon Fusion 1v1 matchmaking, per-laptop station occupancy & sync bridge for Quiz Battle.
    /// Uses Fusion Static RPCs so it works in Trieu_Lobby_V3 without requiring a spawned scene NetworkObject.
    /// </summary>
    public class QuizBattleNetworkBridge : SimulationBehaviour
    {
        public static QuizBattleNetworkBridge Instance { get; private set; }

        [SerializeField] private QuizBattleController controller;

        private readonly HashSet<PlayerRef> _waitingPlayers = new HashSet<PlayerRef>();
        private readonly HashSet<PlayerRef> _activeMatchPlayers = new HashSet<PlayerRef>();
        private readonly Dictionary<int, PlayerRef> _stationOwners = new Dictionary<int, PlayerRef>();
        private readonly Dictionary<int, QuizStationState> _stationStates = new Dictionary<int, QuizStationState>();

        public int WaitingPvpCount => _waitingPlayers.Count;
        public bool HasActivePvpMatch => _activeMatchPlayers.Count >= 2;

        private void Awake()
        {
            Instance = this;
        }

        private void OnEnable()
        {
            if (controller == null || !controller.gameObject.scene.IsValid())
                controller = FindFirstObjectByType<QuizBattleController>(FindObjectsInactive.Include);

            if (controller == null) return;
            controller.OnLocalUnitSpawned += HandleLocalUnit;
            controller.OnLocalTurretUpgraded += HandleLocalTurret;
            controller.OnLocalAgeEvolved += HandleLocalEvolve;
            controller.OnLocalSpecialTriggered += HandleLocalSpecial;
            controller.OnLocalPvpReadyChanged += HandleLocalPvpReady;
            controller.OnLocalPvpForfeited += HandleLocalPvpForfeit;
            controller.OnLocalStationStateChanged += HandleLocalStationState;
        }

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
            _waitingPlayers.Clear();
            _activeMatchPlayers.Clear();
            _stationOwners.Clear();
            _stationStates.Clear();

            if (controller == null) return;
            controller.OnLocalUnitSpawned -= HandleLocalUnit;
            controller.OnLocalTurretUpgraded -= HandleLocalTurret;
            controller.OnLocalAgeEvolved -= HandleLocalEvolve;
            controller.OnLocalSpecialTriggered -= HandleLocalSpecial;
            controller.OnLocalPvpReadyChanged -= HandleLocalPvpReady;
            controller.OnLocalPvpForfeited -= HandleLocalPvpForfeit;
            controller.OnLocalStationStateChanged -= HandleLocalStationState;
        }

        public bool IsStationOccupied(int stationIndex)
        {
            if (!_stationOwners.TryGetValue(stationIndex, out var owner)) return false;
            var runner = GetActiveRunner();
            return runner == null || owner != runner.LocalPlayer;
        }

        public QuizStationState GetStationState(int stationIndex) =>
            _stationStates.TryGetValue(stationIndex, out var state) ? state : QuizStationState.Idle;

        private static NetworkRunner GetActiveRunner()
        {
            var runners = NetworkRunner.Instances;
            for (int i = 0; i < runners.Count; i++)
            {
                if (runners[i] != null && runners[i].IsRunning)
                    return runners[i];
            }
            return null;
        }

        private bool TryGetRunner(out NetworkRunner runner)
        {
            runner = GetActiveRunner();
            return runner != null && controller != null;
        }

        private bool CanSendMatchAction(out NetworkRunner runner)
        {
            return TryGetRunner(out runner) && controller.IsPvpMode && _activeMatchPlayers.Contains(runner.LocalPlayer);
        }

        private bool ShouldReceiveFrom(NetworkRunner runner, PlayerRef sender) =>
            controller != null && runner != null && sender != runner.LocalPlayer
            && _activeMatchPlayers.Contains(runner.LocalPlayer) && _activeMatchPlayers.Contains(sender);

        private void HandleLocalStationState(int stationIndex, QuizStationState state)
        {
            if (TryGetRunner(out var runner)) RPC_UpdateStation(runner, stationIndex, (int)state, runner.LocalPlayer);
        }

        private void HandleLocalPvpReady(bool ready)
        {
            if (TryGetRunner(out var runner)) RPC_SetPvpReady(runner, runner.LocalPlayer, ready);
        }

        private void HandleLocalPvpForfeit()
        {
            if (CanSendMatchAction(out var runner)) RPC_Forfeit(runner, runner.LocalPlayer);
        }

        private void HandleLocalUnit(QuizUnitType type)
        {
            if (CanSendMatchAction(out var runner)) RPC_SpawnUnit(runner, (int)type, runner.LocalPlayer);
        }

        private void HandleLocalTurret()
        {
            if (CanSendMatchAction(out var runner)) RPC_UpgradeTurret(runner, runner.LocalPlayer);
        }

        private void HandleLocalEvolve()
        {
            if (CanSendMatchAction(out var runner)) RPC_EvolveAge(runner, runner.LocalPlayer);
        }

        private void HandleLocalSpecial()
        {
            if (CanSendMatchAction(out var runner)) RPC_TriggerSpecial(runner, runner.LocalPlayer);
        }

        [Rpc]
        public static void RPC_UpdateStation(NetworkRunner runner, int stationIndex, int stateInt, PlayerRef player)
        {
            var inst = Instance;
            if (inst == null) return;
            var state = (QuizStationState)stateInt;
            if (state == QuizStationState.Idle)
            {
                if (inst._stationOwners.TryGetValue(stationIndex, out var owner) && owner == player)
                    inst._stationOwners.Remove(stationIndex);
                inst._stationStates[stationIndex] = QuizStationState.Idle;
            }
            else
            {
                inst._stationOwners[stationIndex] = player;
                inst._stationStates[stationIndex] = state;
            }
        }

        [Rpc]
        public static void RPC_SetPvpReady(NetworkRunner runner, PlayerRef player, bool ready)
        {
            var inst = Instance;
            if (inst == null) return;

            if (ready) inst._waitingPlayers.Add(player);
            else inst._waitingPlayers.Remove(player);

            if (inst._waitingPlayers.Count < 2) return;

            inst._activeMatchPlayers.Clear();
            foreach (var p in inst._waitingPlayers) inst._activeMatchPlayers.Add(p);
            inst._waitingPlayers.Clear();

            if (inst.controller != null && inst._activeMatchPlayers.Contains(runner.LocalPlayer))
                inst.controller.StartMatchedPvpFromNetwork();
        }

        [Rpc]
        public static void RPC_Forfeit(NetworkRunner runner, PlayerRef sender)
        {
            var inst = Instance;
            if (inst == null) return;
            if (inst.ShouldReceiveFrom(runner, sender))
                inst.controller.ReceiveRemoteForfeit();
            inst._activeMatchPlayers.Clear();
        }

        [Rpc]
        public static void RPC_SpawnUnit(NetworkRunner runner, int unitType, PlayerRef sender)
        {
            var inst = Instance;
            if (inst != null && inst.ShouldReceiveFrom(runner, sender))
                inst.controller.ReceiveRemoteUnit((QuizUnitType)unitType);
        }

        [Rpc]
        public static void RPC_UpgradeTurret(NetworkRunner runner, PlayerRef sender)
        {
            var inst = Instance;
            if (inst != null && inst.ShouldReceiveFrom(runner, sender))
                inst.controller.ReceiveRemoteTurret();
        }

        [Rpc]
        public static void RPC_EvolveAge(NetworkRunner runner, PlayerRef sender)
        {
            var inst = Instance;
            if (inst != null && inst.ShouldReceiveFrom(runner, sender))
                inst.controller.ReceiveRemoteEvolve();
        }

        [Rpc]
        public static void RPC_TriggerSpecial(NetworkRunner runner, PlayerRef sender)
        {
            var inst = Instance;
            if (inst != null && inst.ShouldReceiveFrom(runner, sender))
                inst.controller.ReceiveRemoteSpecial();
        }
    }
}
