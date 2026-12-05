using Fusion;
using Outbreak.Game;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    public class GeneratorPuzzleInteractable : NetworkInteractableObject, ILocalClientInteractable, ITransformerBioLeakInteractable
    {
        [Header("UI Reference")]
        [Tooltip("Kéo thả GeneratorPuzzleUI_Canvas hoặc Panel_GeneratorPuzzle vào đây")]
        public GameObject generatorPuzzleUIPanel;

        [SerializeField] private NetworkSessionMutex sessionMutex;

        [Networked] public NetworkBool NetworkedIsRepaired { get; set; }
        [Networked] public NetworkBool NetworkedIsBioLeaking { get; set; }
        [Networked] public int NetworkedStage { get; set; }
        [Networked] public TickTimer NetworkedSabotageCooldown { get; set; }
        public const float SabotageCooldownSeconds = 60f;
        private bool _localIsRepaired = false;
        private bool _localIsBioLeaking = false;
        private int _localStage = (int)PuzzleStage.Routing;
        private float _localSabotageCooldownEndTime = 0f;
        private bool _hasLocalSession;
        private PlayerRef _sessionPlayerRef = PlayerRef.None;
        private GeneratorPuzzleManager _activePuzzleManager;

        private void Awake()
        {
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

        public float SabotageCooldownRemaining => (Object != null && Object.IsValid && Runner != null && NetworkedSabotageCooldown.IsRunning)
            ? (NetworkedSabotageCooldown.RemainingTime(Runner) ?? 0f)
            : Mathf.Max(0f, _localSabotageCooldownEndTime - Time.time);

        // Trạng thái sửa riêng của máy phát này
        public bool IsRepaired => (Object != null && Object.IsValid) ? (bool)NetworkedIsRepaired : _localIsRepaired;
        public bool IsBioLeaking => (Object != null && Object.IsValid) ? (bool)NetworkedIsBioLeaking : _localIsBioLeaking;
        public PuzzleStage SavedStage
        {
            get
            {
                int s = (Object != null && Object.IsValid) ? NetworkedStage : _localStage;
                return (s >= (int)PuzzleStage.Routing && s <= (int)PuzzleStage.Completed) ? (PuzzleStage)s : PuzzleStage.Routing;
            }
        }
        public float RepairProgress => IsRepaired ? (float)PuzzleStage.Completed : (float)SavedStage;
        public float TotalRepairTime => (float)PuzzleStage.Completed;

        public void SetStage(PuzzleStage stage)
        {
            _localStage = (int)stage;
            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority)
                    NetworkedStage = (int)stage;
                else
                    RPC_SetStage((int)stage);
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SetStage(int stage)
        {
            NetworkedStage = stage;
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
                    {
                        NetworkedStage = (int)PuzzleStage.Completed;
                        NetworkedSabotageCooldown = TickTimer.CreateFromSeconds(Runner, SabotageCooldownSeconds);
                    }
                }
                else
                {
                    RPC_SetRepaired(repaired);
                }
            }

            if (repaired)
            {
                var taskObj = GetComponent<GameTaskObject>();
                if (taskObj != null)
                {
                    taskObj.ReportComplete();
                }
            }
        }

        public override InteractType InteractionType => IsBioLeaking ? InteractType.Hold : interactionType;

        public override float HoldDuration => 8f; // Bấm và giữ [E] trong 8s để sửa (DCA/Survivor)

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SetRepaired(NetworkBool repaired)
        {
            NetworkedIsRepaired = repaired;
            if (repaired)
            {
                NetworkedStage = (int)PuzzleStage.Completed;
                NetworkedSabotageCooldown = TickTimer.CreateFromSeconds(Runner, SabotageCooldownSeconds);
            }
            else NetworkedStage = (int)PuzzleStage.Routing;

            var taskObj = GetComponent<GameTaskObject>();
            if (taskObj != null && repaired)
            {
                taskObj.ReportComplete();
            }

            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.EvaluateGrid();
            }
        }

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

            // Tuân theo TaskDatabase: nếu có GameTaskObject nhưng chưa kích hoạt và chưa từng hoàn thành thì báo trạng thái
            var taskObj = GetComponent<GameTaskObject>();
            if (taskObj != null && TaskManager.Instance != null && !taskObj.IsTaskActive && !taskObj.IsCompleted && !IsRepaired)
            {
                return $"⚠️ {gameObject.name} Locked";
            }

            if (IsRepaired)
            {
                return $"{gameObject.name} Operational (100%)";
            }
            return $"Press [E] Calibrate / Repair";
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

            // Tuân theo TaskDatabase: nếu có GameTaskObject nhưng chưa kích hoạt và chưa từng hoàn thành thì chặn tương tác
            var task = GetComponent<GameTaskObject>();
            if (task != null && TaskManager.Instance != null && !task.IsTaskActive && !task.IsCompleted)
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
            _localStage = (int)PuzzleStage.Routing;
            if (Object != null && Object.IsValid)
            {
                NetworkedIsBioLeaking = true;
                NetworkedIsRepaired = false;
                NetworkedStage = (int)PuzzleStage.Routing;
            }

            if (state != null) state.AddEvolutionPoints(15f);
            NoiseManager.Instance?.MakeNoise(transform.position, 40f, NoiseType.GeneratorFail);
            Debug.Log($"<color=#FF5555>[GeneratorPuzzle] {gameObject.name} đã bị Infected làm QUÁ ÁP SINH HỌC & RÒ RỈ!</color>");

            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.SetTransformerRepaired(false);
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

            _localIsBioLeaking = false;
            _localIsRepaired = false;
            _localStage = (int)PuzzleStage.Routing;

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

            // Mở minigame reset về vòng 1 cho người chơi vừa sửa xong rò rỉ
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
            _localStage = (int)PuzzleStage.Routing; // Reset chuỗi minigame 3 vòng
            if (Object != null && Object.IsValid)
            {
                NetworkedIsBioLeaking = false;
                NetworkedIsRepaired = false;
                NetworkedStage = (int)PuzzleStage.Routing;
            }

            RPC_NotifyBioLeakChanged(false);
            Debug.Log($"<color=#00FFA3>[GeneratorPuzzle] {gameObject.name} đã được sửa rò rỉ sinh học & reset chuỗi minigame 3 vòng (TaskManager giữ nguyên).</color>");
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
                Outbreak.UI.ItemToastNotificationUI.ShowNotification($"⚡ BIO-LEAK FIXED: {gameObject.name} RESTORED! RECALIBRATE 3-STAGE GENERATOR!", Color.yellow);
            }
        }

        private bool IsWithinDistance(Vector3 actorPos)
        {
            Collider col = GetComponent<Collider>();
            float maxDist = Mathf.Max(maxInteractionDistance, 4.0f);
            if (col != null)
            {
                Vector3 closestPoint = col.ClosestPoint(actorPos);
                return Vector3.Distance(closestPoint, actorPos) <= maxDist;
            }
            return Vector3.Distance(transform.position, actorPos) <= maxDist;
        }

        public override void OnInteract(PlayerController player)
        {
            if (player == null || !CanInteract(player)) return;

            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out _))
            {
                if (state != null && state.IsInfected)
                {
                    return; // Infected dùng phím [Q]
                }

                // DCA / Survivor hoàn thành 10 giây giữ [E]
                if (IsBioLeaking)
                {
                    CompleteRepairBioLeak(state);
                    return;
                }
            }

            // Mở puzzle cục bộ trên người chơi bấm E
            OpenPuzzleLocal(player);
        }

        public void OnLocalInteract(PlayerController player)
        {
            OnInteract(player);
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
            if (_hasLocalSession && _activePuzzleManager != null && _activePuzzleManager.IsActive && _activePuzzleManager.CurrentTargetGenerator == this)
            {
                return;
            }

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
            InteractionUI.Instance?.Hide();
            OutlineHighlighter.Instance?.ClearOutline();

            if (generatorPuzzleUIPanel != null)
            {
                generatorPuzzleUIPanel.SetActive(true);
            }

            var puzzleUI = GeneratorPuzzleUI.Instance;
            if (puzzleUI == null && generatorPuzzleUIPanel != null)
            {
                puzzleUI = generatorPuzzleUIPanel.GetComponentInChildren<GeneratorPuzzleUI>(true);
            }
            if (puzzleUI == null)
            {
#if UNITY_2023_1_OR_NEWER
                puzzleUI = UnityEngine.Object.FindFirstObjectByType<GeneratorPuzzleUI>(FindObjectsInactive.Include);
#else
                puzzleUI = UnityEngine.Object.FindObjectOfType<GeneratorPuzzleUI>(true);
#endif
            }

            var manager = GeneratorPuzzleManager.Instance;
            if (manager == null && generatorPuzzleUIPanel != null)
            {
                manager = generatorPuzzleUIPanel.GetComponentInChildren<GeneratorPuzzleManager>(true);
            }
            if (manager == null)
            {
#if UNITY_2023_1_OR_NEWER
                manager = UnityEngine.Object.FindFirstObjectByType<GeneratorPuzzleManager>(FindObjectsInactive.Include);
#else
                manager = UnityEngine.Object.FindObjectOfType<GeneratorPuzzleManager>(true);
#endif
            }
            if (manager == null && generatorPuzzleUIPanel != null)
            {
                manager = generatorPuzzleUIPanel.AddComponent<GeneratorPuzzleManager>();
            }

            if (manager != null && manager.IsActive && manager.CurrentTargetGenerator == this)
            {
                return true;
            }

            if (puzzleUI != null && !puzzleUI.gameObject.activeSelf)
            {
                puzzleUI.gameObject.SetActive(true);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (manager != null)
            {
                if (_activePuzzleManager != null)
                    _activePuzzleManager.OnPuzzleClosed.RemoveListener(HandlePuzzleClosed);
                _activePuzzleManager = manager;
                _activePuzzleManager.OnPuzzleClosed.AddListener(HandlePuzzleClosed);
                manager.StartPuzzle(player, this);
                return true;
            }

            if (puzzleUI != null)
            {
                puzzleUI.OpenUI(PuzzleStage.Routing);
                return true;
            }

            Debug.LogError("[GeneratorPuzzle] Không tìm thấy GeneratorPuzzleManager hoặc GeneratorPuzzleUI trong scene!");
            return false;
        }

        private PlayerRef ResolvePlayerRef(PlayerController player)
        {
            if (player != null && player.Object != null && player.Object.IsValid)
                return player.Object.InputAuthority;

            if (sessionMutex != null && sessionMutex.IsNetworkReady && sessionMutex.Runner != null)
                return sessionMutex.Runner.LocalPlayer;

            return PlayerRef.None;
        }

        private void HandlePuzzleClosed()
        {
            ReleaseLocalSession();
        }

        private void HandleLocalSessionLost()
        {
            if (_activePuzzleManager != null)
            {
                _activePuzzleManager.OnPuzzleClosed.RemoveListener(HandlePuzzleClosed);
                _activePuzzleManager = null;
            }

            _hasLocalSession = false;
            _sessionPlayerRef = PlayerRef.None;

            if (GeneratorPuzzleManager.Instance != null && GeneratorPuzzleManager.Instance.IsActive && GeneratorPuzzleManager.Instance.CurrentTargetGenerator == this)
            {
                GeneratorPuzzleManager.Instance.ClosePuzzle(false, "Session lost");
            }
        }

        private void ReleaseLocalSession()
        {
            if (_activePuzzleManager != null)
            {
                _activePuzzleManager.OnPuzzleClosed.RemoveListener(HandlePuzzleClosed);
                _activePuzzleManager = null;
            }

            if (!_hasLocalSession) return;
            _hasLocalSession = false;

            PlayerRef playerRef = _sessionPlayerRef;
            _sessionPlayerRef = PlayerRef.None;
            sessionMutex?.Release(playerRef);
        }

        public override void OnHoldProgress(PlayerController player, float progress) { }

        public override void OnCancelInteract(PlayerController player)
        {
            if (GeneratorPuzzleManager.Instance != null && GeneratorPuzzleManager.Instance.IsActive)
            {
                GeneratorPuzzleManager.Instance.ClosePuzzle(false, "Player cancelled interaction");
            }
            ReleaseLocalSession();
        }

        public override void Render() { }
    }
}
