using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Fusion;
using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Game
{
    public class MatchStatsTracker : MonoBehaviour
    {
        private const string WonOutcome = "Won";
        private const string LostOutcome = "Lost";
        private const string LeftEarlyOutcome = "LeftEarly";
        private const string StandardMode = "Standard";
        private const int SubmitRetryCount = 1;
        private const int SubmitRetryDelayMs = 3000;

        public static MatchStatsTracker Instance { get; private set; }

        private sealed class PlayerMatchRecord
        {
            public string Uid { get; private set; }
            public string Username { get; private set; }
            public PlayerRole StartingRole { get; }
            public PlayerRole FinalRole { get; private set; }
            public bool LeftEarly { get; private set; }
            public int TasksCompleted { get; private set; }
            public int Rescues { get; private set; }
            public int DownsInflicted { get; private set; }
            public int ConversionsInflicted { get; private set; }

            public PlayerMatchRecord(string uid, string username, PlayerRole startingRole)
            {
                Uid = uid ?? string.Empty;
                Username = username ?? string.Empty;
                StartingRole = startingRole;
                FinalRole = startingRole;
            }

            public void SetIdentity(string uid, string username)
            {
                Uid = uid ?? string.Empty;
                Username = username ?? string.Empty;
            }

            public void UpdateFinalRole(PlayerRole role) => FinalRole = role;
            public void MarkLeftEarly() => LeftEarly = true;
            public void AddTask() => TasksCompleted++;
            public void AddRescue() => Rescues++;
            public void AddDown() => DownsInflicted++;
            public void AddConversion() => ConversionsInflicted++;

            public bool StartedAsSurvivor => StartingRole == PlayerRole.Survivor;
            public bool EndedAsInfected => FinalRole == PlayerRole.Infected;
        }

        private readonly Dictionary<PlayerRef, PlayerMatchRecord> _records = new Dictionary<PlayerRef, PlayerMatchRecord>();
        private NetWorkManager _networkManager;
        private string _matchId;
        private string _mapId;
        private string _mapName;
        private DateTime _startedAtUtc;
        private bool _active;
        private bool _submitted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            _networkManager = NetWorkManager.Instance;
            if (_networkManager != null)
                _networkManager.OnPlayerLeftEvent += HandlePlayerLeft;
        }

        private void OnDestroy()
        {
            if (_networkManager != null)
                _networkManager.OnPlayerLeftEvent -= HandlePlayerLeft;
            if (Instance == this)
                Instance = null;
        }

        public static MatchStatsTracker GetOrCreate()
        {
            if (Instance != null) return Instance;
            return new GameObject(nameof(MatchStatsTracker)).AddComponent<MatchStatsTracker>();
        }

        public static void EnsureStarted(string mapId, string mapName)
        {
            MatchStatsTracker tracker = GetOrCreate();
            if (!tracker._active)
                tracker.BeginMatch(mapId, mapName);
        }

        public void SubmitMatchResultOnce(MatchResult result, MatchEndReason reason, float durationSeconds)
        {
            if (_submitted) return;
            if (!_active)
            {
                string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                BeginMatch(sceneName, sceneName);
            }

            _submitted = true;
            SubmitWithRetryAsync(BuildSubmitPayload(result, reason, durationSeconds));
        }

        private static async void SubmitWithRetryAsync(SubmitMatchRequestData payload)
        {
            ApiManager api = ApiManager.Instance;
            for (int attempt = 0; attempt <= SubmitRetryCount; attempt++)
            {
                SubmitMatchResponseData response = await api.PostMatchHistoryAsync(payload);
                if (response != null && response.success) return;
                if (attempt < SubmitRetryCount)
                    await Task.Delay(SubmitRetryDelayMs);
            }

            Debug.LogWarning($"[MatchStats] Không gửi được lịch sử trận {payload.matchId} lên server.");
        }

        public void BeginMatch(string mapId, string mapName)
        {
            _submitted = false;
            _records.Clear();
            _matchId = Guid.NewGuid().ToString("N");
            _mapId = mapId;
            _mapName = mapName;
            _startedAtUtc = DateTime.UtcNow;
            _active = true;

            foreach (PlayerState state in PlayerState.AllPlayers)
            {
                if (state == null || !state.IsNetworkReady) continue;
                _records[state.Object.InputAuthority] = new PlayerMatchRecord(
                    state.PlayerUid.ToString(), state.PlayerUsername.ToString(), state.CurrentRole);
            }
        }

        public void SyncPlayerIdentity(PlayerRef player, string uid, string username)
        {
            if (_records.TryGetValue(player, out PlayerMatchRecord record))
                record.SetIdentity(uid, username);
        }

        public void RecordTaskCompleted(PlayerRef player) => ApplyTo(player, r => r.AddTask());
        public void RecordRescue(PlayerRef player) => ApplyTo(player, r => r.AddRescue());
        public void RecordDownInflicted(PlayerRef player) => ApplyTo(player, r => r.AddDown());

        public void RecordConversion(PlayerRef victim, PlayerRef attacker)
        {
            ApplyTo(attacker, r => r.AddConversion());
            ApplyTo(victim, r => r.UpdateFinalRole(PlayerRole.Infected));
        }

        public SubmitMatchRequestData BuildSubmitPayload(MatchResult result, MatchEndReason reason, float durationSeconds)
        {
            RefreshFinalRoles();

            bool containmentWin = result == MatchResult.ContainmentWin;
            List<PlayerMatchRecord> roster = _records.Values.ToList();
            var startingSurvivors = roster.Where(r => r.StartedAsSurvivor).ToList();

            return new SubmitMatchRequestData
            {
                matchId = _matchId,
                mapId = _mapId,
                mapName = _mapName,
                mode = StandardMode,
                winningFaction = containmentWin ? "Survivor" : "Infected",
                endReason = reason.ToString(),
                durationSeconds = Mathf.Max(0, Mathf.RoundToInt(durationSeconds)),
                startingSurvivorCount = startingSurvivors.Count,
                survivorsConvertedCount = startingSurvivors.Count(r => r.EndedAsInfected),
                survivorsEscapedCount = containmentWin
                    ? startingSurvivors.Count(r => !r.EndedAsInfected && !r.LeftEarly)
                    : 0,
                startedAtUtc = _startedAtUtc.ToString("o"),
                endedAtUtc = DateTime.UtcNow.ToString("o"),
                players = roster.Select(r => ToPlayerData(r, containmentWin)).ToArray()
            };
        }

        private static SubmitMatchPlayerData ToPlayerData(PlayerMatchRecord record, bool containmentWin)
        {
            return new SubmitMatchPlayerData
            {
                uid = record.Uid,
                username = record.Username,
                startingRole = record.StartingRole.ToString(),
                finalRole = record.FinalRole.ToString(),
                outcome = ResolveOutcome(record, containmentWin),
                tasksCompleted = record.TasksCompleted,
                rescues = record.Rescues,
                downsInflicted = record.DownsInflicted,
                conversionsInflicted = record.ConversionsInflicted
            };
        }

        private static string ResolveOutcome(PlayerMatchRecord record, bool containmentWin)
        {
            if (record.LeftEarly) return LeftEarlyOutcome;
            bool won = containmentWin != record.EndedAsInfected;
            return won ? WonOutcome : LostOutcome;
        }

        private void ApplyTo(PlayerRef player, Action<PlayerMatchRecord> change)
        {
            if (_active && _records.TryGetValue(player, out PlayerMatchRecord record))
                change(record);
        }

        private void RefreshFinalRoles()
        {
            foreach (PlayerState state in PlayerState.AllPlayers)
            {
                if (state == null || !state.IsNetworkReady) continue;
                PlayerRef owner = state.Object.InputAuthority;
                if (_records.TryGetValue(owner, out PlayerMatchRecord record))
                {
                    if (string.IsNullOrEmpty(record.Uid) || string.IsNullOrEmpty(record.Username))
                        record.SetIdentity(state.PlayerUid.ToString(), state.PlayerUsername.ToString());
                    record.UpdateFinalRole(state.CurrentRole);
                }
                else
                {
                    _records[owner] = new PlayerMatchRecord(
                        state.PlayerUid.ToString(), state.PlayerUsername.ToString(), state.CurrentRole);
                }
            }
        }

        private void HandlePlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            if (!_active || _submitted || !_records.TryGetValue(player, out PlayerMatchRecord record)) return;

            MatchFlowManager flow = MatchFlowManager.Instance;
            if (flow != null && flow.State == MatchState.Ended) return;

            TaskManager tasks = TaskManager.Instance;
            if (tasks != null && (tasks.IsGameWon || tasks.IsGameLost)) return;

            RefreshFinalRoles();
            record.MarkLeftEarly();
        }
    }
}
