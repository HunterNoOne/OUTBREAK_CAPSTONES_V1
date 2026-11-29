using UnityEngine;
using Fusion;
using Outbreak.Interaction;
using Outbreak.Game;
using OUTBREAK.Game;
using Outbreak.Infected;

namespace Outbreak.CircuitMinigame
{
    public enum LevelPlayMode
    {
        RandomStages = 0,     // Bốc ngẫu nhiên N vòng (mặc định 3 vòng) khác nhau từ levelPool
        SequentialStages = 1, // Chơi tuần tự N vòng (mặc định 3 vòng: 1 -> 2 -> 3)
        SingleLevel = 2,      // Chỉ chơi 1 vòng duy nhất
        RandomSingle = SingleLevel // Tương thích ngược
    }

    /// <summary>
    /// Gắn lên GameObject Máy Điều Áp Phụ (Secondary Regulator) hoặc Cánh Tay Robot trong Scene (cùng với GameTaskObject và Collider).
    /// - Survivor / DCA: Bấm phím [E] để mở Minigame Sửa Mạch Điện (Circuit Minigame).
    /// - Khi hoàn thành câu đố điện thế: Tự động kích hoạt PowerGridManager.Instance.SetSecondaryRegulatorRepaired(true)
    ///   và cấp nguồn điện thứ cấp cho Phòng Kỹ Thuật (TechRoom).
    /// - Infected: Giữ phím [E] để phá hoại, ngắt điện phụ và mở lại nhiệm vụ cho Survivor.
    /// </summary>
    [RequireComponent(typeof(GameTaskObject))]
    public class SecondaryRegulatorCircuitInteractable : NetworkInteractableObject, ILocalClientInteractable, ITransformerBioLeakInteractable
    {
        [Header("Minigame References")]
        [Tooltip("Kéo CircuitMinigameCanvas (hoặc component CircuitMinigameManager) vào đây (nếu để trống script tự tìm)")]
        public CircuitMinigameManager minigameManager;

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

        private void Awake()
        {
            _taskObj = GetComponent<GameTaskObject>();
        }

        public override InteractType InteractionType => IsBioLeaking ? InteractType.Hold : InteractType.Instant;

        public override float HoldDuration => 8f; // Bấm và giữ [E] trong 8s để sửa (DCA/Survivor)

        public override string GetInteractionPrompt(PlayerController player)
        {
            PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out _);

            if (_taskObj == null) _taskObj = GetComponent<GameTaskObject>();
            string dName = (_taskObj != null && !string.IsNullOrEmpty(_taskObj.displayName)) ? _taskObj.displayName : gameObject.name;

            // Xử lý quái vật Infected
            if (state != null && state.IsInfected)
            {
                if (stunned) return string.Empty;
                if (IsBioLeaking) return $"{dName} Bio-Leak Active";
                if (!IsRepaired) return $"{dName} Inactive";
                if (SabotageCooldownRemaining > 0f) return $"⏳ {dName} Protected ({Mathf.CeilToInt(SabotageCooldownRemaining)}s)";
                return $"Press [Q] Bio-Sabotage {dName} (+15 EXP)";
            }

            // Xử lý DCA / Survivor
            if (IsBioLeaking)
            {
                return $"Hold [E] Fix Bio-Leak & Overpressure (8s)";
            }

            if (IsRepaired)
            {
                return $"{dName} Balanced (100%)";
            }

            // Tuân theo TaskDatabase: nếu có GameTaskObject nhưng chưa kích hoạt và chưa từng hoàn thành thì báo trạng thái
            if (TaskManager.Instance != null && !_taskObj.IsTaskActive && !_taskObj.IsCompleted && !IsRepaired)
            {
                return $"⚠️ {dName} Locked";
            }

            return $"Press [E] Repair Circuit {dName}";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (!PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out Vector3 actorPos))
                return false;

            if (state != null && state.IsInfected)
            {
                return CanInfectedBioLeak(player);
            }

            if (IsBioLeaking)
            {
                return CanSurvivorRepairLeak(player);
            }

            if (IsRepaired) return false;

            // Tuân theo TaskDatabase: nếu có GameTaskObject nhưng chưa kích hoạt và chưa từng hoàn thành thì chặn tương tác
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

            // Reset chuỗi minigame 3 vòng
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

            // Mở minigame 3 vòng ngay lập tức cho người chơi vừa sửa xong rò rỉ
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

            // Reset chuỗi minigame 3 vòng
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
                    return; // Infected dùng phím [Q]
                }

                // DCA / Survivor hoàn thành 10 giây giữ [E]
                if (IsBioLeaking)
                {
                    CompleteRepairBioLeak(state);
                    return;
                }
            }

            // Mở minigame bảng mạch
            OpenPuzzleLocal(player);
        }

        public void OpenPuzzleLocal(PlayerController player)
        {
            var manager = minigameManager ?? CircuitMinigameManager.Instance;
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
                return;
            }

            // Hỗ trợ Level Pool (3 Vòng ngẫu nhiên / 3 Vòng tuần tự)
            if (levelPool != null && levelPool.Count > 0)
            {
                int roundsCount = Mathf.Clamp(roundsPerMatch, 1, levelPool.Count);

                if (playMode == LevelPlayMode.SingleLevel)
                {
                    int randomIndex = UnityEngine.Random.Range(0, levelPool.Count);
                    var picked = levelPool[randomIndex];
                    manager.StartPuzzle(player, picked, OnPuzzleCompleted);
                    return;
                }
                else if (playMode == LevelPlayMode.SequentialStages)
                {
                    var selected = new System.Collections.Generic.List<CircuitLevelData>();
                    for (int i = 0; i < roundsCount && i < levelPool.Count; i++)
                    {
                        if (levelPool[i] != null) selected.Add(levelPool[i]);
                    }
                    manager.StartPuzzleStages(player, selected, OnPuzzleCompleted);
                    return;
                }
                else // RandomStages: Mặc định bốc ngẫu nhiên 3 vòng khác nhau từ pool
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
                    return;
                }
            }

            // Mở minigame với levelData đơn lẻ mặc định
            manager.StartPuzzle(player, levelData, OnPuzzleCompleted);
        }

        private void OnPuzzleCompleted()
        {
            SetRepaired(true);

            // Bật điện nguồn phụ trong PowerGridManager
            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.SetSecondaryRegulatorRepaired(true);
                PowerGridManager.Instance.EvaluateGrid();
            }

            // Báo cáo hoàn thành lên TaskManager
            if (_taskObj != null)
            {
                _taskObj.ReportComplete();
            }

            // Phát tiếng động thu hút Infected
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

            // Báo cáo hoàn thành lên TaskManager lần đầu (không bao giờ gọi Reopen)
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
                CircuitMinigameManager.Instance.ClosePuzzle(false, "Người chơi hủy tương tác");
            }
        }

        public override void Render() { }
    }
}
