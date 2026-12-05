using UnityEngine;
using Fusion;
using Outbreak.Interaction;
using Outbreak.Game;
using OUTBREAK.Game;

namespace Outbreak.CircuitMinigame
{
    public enum LevelPlayMode
    {
        RandomStages = 0,
        SequentialStages = 1,
        SingleLevel = 2,
        RandomSingle = SingleLevel
    }

    [RequireComponent(typeof(GameTaskObject))]
    public class SecondaryRegulatorCircuitInteractable : NetworkInteractableObject, ILocalClientInteractable, ITransformerBioLeakInteractable
    {
        [Header("Minigame References")]
        [Tooltip("Kéo CircuitMinigameCanvas (hoặc component CircuitMinigameManager) vào đây (nếu để trống script tự tìm)")]
        public CircuitMinigameManager minigameManager;

        [SerializeField] private NetworkSessionMutex sessionMutex;

        [Header("Level Configuration")]
        [Tooltip("Chế độ chơi: Bốc ngẫu nhiên 3 vòng (RandomStages), tuần tự 3 vòng (SequentialStages), hoặc 1 vòng (SingleLevel)")]
        public LevelPlayMode playMode = LevelPlayMode.RandomStages;

        [Range(1, 10)]
        [Tooltip("Số vòng cần vượt qua trong một trận để sửa xong máy (mặc định = 3 vòng)")]
        public int roundsPerMatch = 3;

        [Tooltip("Danh sách các màn chơi để bốc ngẫu nhiên hoặc chơi chuỗi Stage")]
        public System.Collections.Generic.List<CircuitLevelData> levelPool = new System.Collections.Generic.List<CircuitLevelData>();

        [Tooltip("Cấu hình câu đố ScriptableObject đơn lẻ (dùng khi levelPool để trống)")]
        public CircuitLevelData levelData;

        [Header("Power Grid Requirements")]
        [Tooltip("Nếu tích chọn: Bắt buộc phải khôi phục nguồn điện chính (Máy cấp điện + Biến áp 1) trước mới cho sửa. Để FALSE (mặc định) nếu gắn cho Hồi 1 (Máy biến áp 2) hoặc để test ngay lập tức.")]
        [SerializeField] private bool requireMainPowerOnline = false;
        public bool RequireMainPowerOnline { get => requireMainPowerOnline; set => requireMainPowerOnline = value; }

        [Header("State")]
        [Networked] public NetworkBool NetworkedIsRepaired { get; set; }
        [Networked] public NetworkBool NetworkedIsBioLeaking { get; set; }
        [Networked] public TickTimer NetworkedSabotageCooldown { get; set; }
        public const float SabotageCooldownSeconds = 60f;
        private bool _localIsRepaired = false;
        private bool _localIsBioLeaking = false;
        private float _localSabotageCooldownEndTime = 0f;

        public float SabotageCooldownRemaining => (Object != null && Object.IsValid && Runner != null && NetworkedSabotageCooldown.IsRunning)
            ? (NetworkedSabotageCooldown.RemainingTime(Runner) ?? 0f)
            : Mathf.Max(0f, _localSabotageCooldownEndTime - Time.time);

        public bool IsRepaired => (Object != null && Object.IsValid) ? (bool)NetworkedIsRepaired : _localIsRepaired;
        public bool IsBioLeaking => (Object != null && Object.IsValid) ? (bool)NetworkedIsBioLeaking : _localIsBioLeaking;

        private GameTaskObject _taskObj;
        private bool _hasLocalSession;
        private PlayerRef _sessionPlayerRef = PlayerRef.None;
        private CircuitMinigameManager _activeManager;

        private void Awake()
        {
            _taskObj = GetComponent<GameTaskObject>();
            if (sessionMutex == null)
                sessionMutex = GetComponent<NetworkSessionMutex>();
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
            ReleaseLocalSession();
        }

        private void OnDestroy()
        {
            if (sessionMutex != null)
                sessionMutex.OnLocalSessionLost -= HandleLocalSessionLost;
            ReleaseLocalSession();
        }

        private void Update()
        {
            if (_hasLocalSession && (_activeManager == null || !_activeManager.IsOpen))
            {
                ReleaseLocalSession();
            }
        }

        public override InteractType InteractionType => IsBioLeaking ? InteractType.Hold : InteractType.Instant;

        public override float HoldDuration => 8f;

        public override string GetInteractionPrompt(PlayerController player)
        {
            PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out _);

            if (state != null && state.IsInfected)
            {
                if (stunned) return string.Empty;
                if (IsBioLeaking) return $"{gameObject.name} Bio-Leak Active";
                if (!IsRepaired) return $"{gameObject.name} Inactive";
                if (SabotageCooldownRemaining > 0f) return $"⏳ {gameObject.name} Protected ({Mathf.CeilToInt(SabotageCooldownRemaining)}s)";
                return $"Press [Q] Bio-Sabotage {gameObject.name} (+15 EXP)";
            }

            if (!IsRepaired && sessionMutex != null && sessionMutex.IsOccupiedByOther(ResolvePlayerRef(player)))
            {
                return NetworkSessionMutex.BusyPromptText;
            }

            if (IsBioLeaking)
            {
                return $"Hold [E] Fix Bio-Leak & Overpressure (8s)";
            }

            if (IsRepaired)
            {
                return $"{gameObject.name} Balanced (100%)";
            }

            if (_taskObj == null) _taskObj = GetComponent<GameTaskObject>();
            if (_taskObj != null && TaskManager.Instance != null && !_taskObj.IsTaskActive && !_taskObj.IsCompleted && !IsRepaired)
            {
                return $"⚠️ {gameObject.name} Locked";
            }

            return $"Press [E] Repair Circuit {gameObject.name}";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (!PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out Vector3 actorPos))
                return false;

            if (state != null && state.IsInfected)
            {
                return CanInfectedBioLeak(player);
            }

            if (!IsRepaired && sessionMutex != null && sessionMutex.IsOccupiedByOther(ResolvePlayerRef(player)))
            {
                return false;
            }

            if (IsBioLeaking)
            {
                return CanSurvivorRepairLeak(player);
            }

            if (IsRepaired) return false;

            if (_taskObj == null) _taskObj = GetComponent<GameTaskObject>();
            if (_taskObj != null && TaskManager.Instance != null && !_taskObj.IsTaskActive && !_taskObj.IsCompleted)
            {
                return false;
            }

            return IsWithinDistance(actorPos);
        }

        public bool CanInfectedBioLeak(PlayerController player)
        {
            if (!PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out Vector3 actorPos))
                return false;

            if (state == null || !state.IsInfected || state.IsIncapacitated || stunned) return false;
            if (!IsRepaired || IsBioLeaking || SabotageCooldownRemaining > 0f) return false;
            return IsWithinDistance(actorPos);
        }

        public void SabotageBioLeak(PlayerState state)
        {
            if (state == null || state.IsIncapacitated) return;
            if (!IsRepaired || IsBioLeaking || SabotageCooldownRemaining > 0f) return;

            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority)
                    ExecuteSabotageBioLeak(state);
                else
                    RPC_SabotageBioLeak();
            }
            else
            {
                ExecuteSabotageBioLeak(state);
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SabotageBioLeak()
        {
            ExecuteSabotageBioLeak(null);
        }

        private void ExecuteSabotageBioLeak(PlayerState state)
        {
            sessionMutex?.ForceRelease();
            _localIsBioLeaking = true;
            _localIsRepaired = false;
            if (Object != null && Object.IsValid)
            {
                NetworkedIsBioLeaking = true;
                NetworkedIsRepaired = false;
            }

            if (state != null) state.AddEvolutionPoints(15f);
            NoiseManager.Instance?.MakeNoise(transform.position, 40f, NoiseType.GeneratorFail);
            Debug.Log($"<color=#FF5555>[SecondaryRegulator] {gameObject.name} đã bị Infected làm QUÁ ÁP SINH HỌC & RÒ RỈ!</color>");

            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.SetSecondaryRegulatorRepaired(false);
                PowerGridManager.Instance.EvaluateGrid();
            }

            RPC_NotifyBioLeakChanged(true);
        }

        public bool CanSurvivorRepairLeak(PlayerController player)
        {
            if (!IsBioLeaking) return false;
            if (!PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out Vector3 actorPos))
                return false;

            if (state == null || state.IsInfected || state.IsIncapacitated || stunned) return false;
            return IsWithinDistance(actorPos);
        }

        public void CompleteRepairBioLeak(PlayerState state)
        {
            if (!IsBioLeaking) return;

            ResetPuzzleChain();

            _localIsBioLeaking = false;
            _localIsRepaired = false;

            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority)
                    ExecuteRepairBioLeak(state);
                else
                    RPC_RepairBioLeak();
            }
            else
            {
                ExecuteRepairBioLeak(state);
            }

            PlayerController pc = state != null ? state.GetComponent<PlayerController>() : null;
            if (pc != null)
            {
                OpenPuzzleLocal(pc);
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RepairBioLeak()
        {
            ExecuteRepairBioLeak(null);
        }

        private void ExecuteRepairBioLeak(PlayerState state)
        {
            _localIsBioLeaking = false;
            _localIsRepaired = false;
            if (Object != null && Object.IsValid)
            {
                NetworkedIsBioLeaking = false;
                NetworkedIsRepaired = false;
            }

            ResetPuzzleChain();

            RPC_NotifyBioLeakChanged(false);
            Debug.Log($"<color=#00FFA3>[SecondaryRegulator] {gameObject.name} đã được sửa rò rỉ sinh học & reset chuỗi minigame 3 vòng (TaskManager giữ nguyên).</color>");
        }

        public void ResetPuzzleChain()
        {
            roundsPerMatch = 3;
            if (levelPool != null && levelPool.Count > 1)
            {
                for (int i = levelPool.Count - 1; i > 0; i--)
                {
                    int rnd = UnityEngine.Random.Range(0, i + 1);
                    var temp = levelPool[i];
                    levelPool[i] = levelPool[rnd];
                    levelPool[rnd] = temp;
                }
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyBioLeakChanged(NetworkBool isLeaking)
        {
            if (isLeaking)
            {
                Outbreak.UI.ItemToastNotificationUI.ShowNotification($"⚠️ WARNING: {gameObject.name} BIO-LEAK & OVERPRESSURE! POWER GRID CUT!", Color.red);
            }
            else
            {
                Outbreak.UI.ItemToastNotificationUI.ShowNotification($"⚡ BIO-LEAK FIXED: {gameObject.name} RESTORED! REBALANCE 3-STAGE CIRCUITS!", Color.yellow);
            }
        }

        private bool IsWithinDistance(Vector3 actorPos)
        {
            Collider col = GetComponent<Collider>();
            float maxDist = Mathf.Max(maxInteractionDistance, 4.0f);
            if (col != null)
            {
                Vector3 closest = col.ClosestPoint(actorPos);
                return Vector3.Distance(closest, actorPos) <= maxDist;
            }
            return Vector3.Distance(transform.position, actorPos) <= maxDist;
        }

        public void OnLocalInteract(PlayerController player)
        {
            OnInteract(player);
        }

        public override void OnInteract(PlayerController player)
        {
            if (player == null || !CanInteract(player)) return;

            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out _))
            {
                if (state != null && state.IsInfected)
                {
                    return;
                }

                if (IsBioLeaking)
                {
                    CompleteRepairBioLeak(state);
                    return;
                }
            }

            OpenPuzzleLocal(player);
        }

        public void OpenPuzzleLocal(PlayerController player)
        {
            if (sessionMutex == null)
            {
                OpenPuzzleDirect(player);
                return;
            }

            if (sessionMutex.IsPendingAcquire) return;

            PlayerRef localPlayer = ResolvePlayerRef(player);
            sessionMutex.RequestAcquire(localPlayer, granted =>
            {
                if (!granted)
                {
                    Outbreak.UI.ItemToastNotificationUI.ShowNotification(NetworkSessionMutex.BusyPromptText, Color.yellow);
                    return;
                }

                if (this == null || !isActiveAndEnabled)
                {
                    sessionMutex.Release(localPlayer);
                    return;
                }

                _hasLocalSession = true;
                _sessionPlayerRef = localPlayer;

                if (!OpenPuzzleDirect(player))
                {
                    ReleaseLocalSession();
                }
            });
        }

        private bool OpenPuzzleDirect(PlayerController player)
        {
            var manager = minigameManager != null ? minigameManager : CircuitMinigameManager.Instance;
            if (manager == null)
            {
#if UNITY_2023_1_OR_NEWER
                manager = UnityEngine.Object.FindFirstObjectByType<CircuitMinigameManager>(FindObjectsInactive.Include);
#else
                manager = UnityEngine.Object.FindObjectOfType<CircuitMinigameManager>(true);
#endif
            }

            if (manager == null)
            {
                Debug.LogError("[CircuitMinigame] Không tìm thấy CircuitMinigameManager hoặc CircuitMinigameCanvas trong scene! Hãy dùng menu 'GameObject/UI/Outbreak - Tạo Bảng Mạch Điều Áp' để tạo.");
                return false;
            }

            _activeManager = manager;

            if (levelPool != null && levelPool.Count > 0)
            {
                int roundsCount = Mathf.Clamp(roundsPerMatch, 1, levelPool.Count);

                if (playMode == LevelPlayMode.SingleLevel)
                {
                    int randomIndex = UnityEngine.Random.Range(0, levelPool.Count);
                    var picked = levelPool[randomIndex];
                    manager.StartPuzzle(player, picked, OnPuzzleCompleted);
                    return true;
                }
                else if (playMode == LevelPlayMode.SequentialStages)
                {
                    var selected = new System.Collections.Generic.List<CircuitLevelData>();
                    for (int i = 0; i < roundsCount && i < levelPool.Count; i++)
                    {
                        if (levelPool[i] != null) selected.Add(levelPool[i]);
                    }
                    manager.StartPuzzleStages(player, selected, OnPuzzleCompleted);
                    return true;
                }
                else
                {
                    var poolCopy = new System.Collections.Generic.List<CircuitLevelData>(levelPool);
                    for (int i = poolCopy.Count - 1; i > 0; i--)
                    {
                        int rnd = UnityEngine.Random.Range(0, i + 1);
                        var temp = poolCopy[i];
                        poolCopy[i] = poolCopy[rnd];
                        poolCopy[rnd] = temp;
                    }

                    var selected = new System.Collections.Generic.List<CircuitLevelData>();
                    for (int i = 0; i < roundsCount && i < poolCopy.Count; i++)
                    {
                        if (poolCopy[i] != null) selected.Add(poolCopy[i]);
                    }

                    manager.StartPuzzleStages(player, selected, OnPuzzleCompleted);
                    return true;
                }
            }

            manager.StartPuzzle(player, levelData, OnPuzzleCompleted);
            return true;
        }

        private void OnPuzzleCompleted()
        {
            ReleaseLocalSession();
            SetRepaired(true);

            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.SetSecondaryRegulatorRepaired(true);
                PowerGridManager.Instance.EvaluateGrid();
            }

            if (_taskObj != null)
            {
                _taskObj.ReportComplete();
            }

            NoiseManager.Instance?.MakeNoise(transform.position, 35f, NoiseType.GeneratorComplete);
            Debug.Log($"<color=#00FFA3><b>[SecondaryRegulator]</b> Đã sửa xong mạch điện {gameObject.name}! Cấp điện Phòng Kỹ Thuật thành công.</color>");
        }

        public void SetRepaired(bool repaired)
        {
            _localIsRepaired = repaired;
            if (repaired)
            {
                _localSabotageCooldownEndTime = Time.time + SabotageCooldownSeconds;
            }
            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority)
                {
                    NetworkedIsRepaired = repaired;
                    if (repaired)
                        NetworkedSabotageCooldown = TickTimer.CreateFromSeconds(Runner, SabotageCooldownSeconds);
                }
                else
                    RPC_SetRepaired(repaired);
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SetRepaired(NetworkBool repaired)
        {
            NetworkedIsRepaired = repaired;
            if (repaired)
            {
                NetworkedSabotageCooldown = TickTimer.CreateFromSeconds(Runner, SabotageCooldownSeconds);
            }
            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.SetSecondaryRegulatorRepaired(repaired);
                PowerGridManager.Instance.EvaluateGrid();
            }

            if (_taskObj != null && repaired)
            {
                _taskObj.ReportComplete();
            }
        }

        public override void OnHoldProgress(PlayerController player, float progress) { }

        public override void OnCancelInteract(PlayerController player)
        {
            if (CircuitMinigameManager.Instance != null && CircuitMinigameManager.Instance.IsOpen)
            {
                CircuitMinigameManager.Instance.ClosePuzzle(false, "Player cancelled interaction");
            }
            ReleaseLocalSession();
        }

        private PlayerRef ResolvePlayerRef(PlayerController player)
        {
            if (player != null && player.Object != null && player.Object.IsValid)
                return player.Object.InputAuthority;

            if (sessionMutex != null && sessionMutex.IsNetworkReady && sessionMutex.Runner != null)
                return sessionMutex.Runner.LocalPlayer;

            return PlayerRef.None;
        }

        private void HandleLocalSessionLost()
        {
            _hasLocalSession = false;
            _sessionPlayerRef = PlayerRef.None;

            CircuitMinigameManager manager = _activeManager != null ? _activeManager : CircuitMinigameManager.Instance;
            _activeManager = null;

            if (manager != null && manager.IsOpen)
            {
                manager.ClosePuzzle(false, "Session lost");
            }
        }

        private void ReleaseLocalSession()
        {
            _activeManager = null;
            if (!_hasLocalSession) return;
            _hasLocalSession = false;

            PlayerRef playerRef = _sessionPlayerRef;
            _sessionPlayerRef = PlayerRef.None;
            sessionMutex?.Release(playerRef);
        }

        public override void Render() { }
    }
}
