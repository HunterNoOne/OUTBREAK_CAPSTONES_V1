using Fusion;
using Outbreak.Interaction;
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

        [Networked] public NetworkBool NetworkedIsRepaired { get; set; }
        [Networked] public NetworkBool NetworkedIsBioLeaking { get; set; }
        [Networked] public int NetworkedStage { get; set; }
        [Networked] public TickTimer NetworkedSabotageCooldown { get; set; }
        public const float SabotageCooldownSeconds = 60f;
        private bool _localIsRepaired = false;
        private bool _localIsBioLeaking = false;
        private int _localStage = (int)PuzzleStage.Routing;
        private float _localSabotageCooldownEndTime = 0f;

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

            // Xử lý Survivor / DCA
            if (IsBioLeaking)
            {
                return $"Hold [E] Fix Bio-Leak & Overpressure (8s)";
            }

            // Tuân theo TaskDatabase: nếu có GameTaskObject nhưng chưa kích hoạt và chưa từng hoàn thành thì báo trạng thái
            var taskObj = GetComponent<GameTaskObject>();
            string dName = (taskObj != null && !string.IsNullOrEmpty(taskObj.displayName)) ? taskObj.displayName : gameObject.name;
            if (taskObj != null && TaskManager.Instance != null && !taskObj.IsTaskActive && !taskObj.IsCompleted && !IsRepaired)
            {
                return $"⚠️ {dName} Locked";
            }

            if (IsRepaired)
            {
                return $"{dName} Operational (100%)";
            }
            return $"Press [E] Calibrate / Repair {dName}";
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

        private bool HasFuelSupply()
        {
            if (PowerGridManager.Instance != null && PowerGridManager.Instance.MainGenerator != null)
            {
                return PowerGridManager.Instance.IsMainGeneratorOnline;
            }
            return true;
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
            // Ẩn ngay lập tức HUD nhắc tương tác [E] và viền outline
            InteractionUI.Instance?.Hide();
            OutlineHighlighter.Instance?.ClearOutline();

            // 1. Bật UI Panel / Canvas được gán trong Inspector (nếu có)
            if (generatorPuzzleUIPanel != null)
            {
                generatorPuzzleUIPanel.SetActive(true);
            }

            // 2. Tìm GeneratorPuzzleUI trong Scene (kể cả inactive)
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

            // 3. Tìm GeneratorPuzzleManager (tìm Instance, tìm trong Panel, hoặc tìm toàn Scene)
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

            // Nếu đang giải đúng máy này rồi thì không reset lại từ đầu
            if (manager != null && manager.IsActive && manager.CurrentTargetGenerator == this)
            {
                return;
            }

            // Đảm bảo GameObject của GeneratorPuzzleUI được kích hoạt
            if (puzzleUI != null && !puzzleUI.gameObject.activeSelf)
            {
                puzzleUI.gameObject.SetActive(true);
            }

            // 4. Mở khóa chuột để người chơi thao tác UI
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // 5. Bắt đầu minigame cho đúng máy phát này
            if (manager != null)
            {
                manager.StartPuzzle(player, this);
            }
            else if (puzzleUI != null)
            {
                puzzleUI.OpenUI(PuzzleStage.Routing);
            }
            else
            {
                Debug.LogError("[GeneratorPuzzle] Không tìm thấy GeneratorPuzzleManager hoặc GeneratorPuzzleUI trong scene!");
            }
        }

        // Vì minigame này dùng UI trực tiếp nên không cần Hold như cũ nữa
        public override void OnHoldProgress(PlayerController player, float progress) { }

        public override void OnCancelInteract(PlayerController player)
        {
            if (GeneratorPuzzleManager.Instance != null && GeneratorPuzzleManager.Instance.IsActive)
            {
                GeneratorPuzzleManager.Instance.ClosePuzzle(false, "Người chơi hủy tương tác");
            }
        }

        public override void Render() { }
    }
}
