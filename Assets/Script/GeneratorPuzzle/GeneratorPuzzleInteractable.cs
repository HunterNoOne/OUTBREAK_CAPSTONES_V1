using Fusion;
using Outbreak.Interaction;
using Outbreak.Game;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    public class GeneratorPuzzleInteractable : NetworkInteractableObject, ILocalClientInteractable
    {
        [Header("UI Reference")]
        [Tooltip("Kéo thả GeneratorPuzzleUI_Canvas hoặc Panel_GeneratorPuzzle vào đây")]
        public GameObject generatorPuzzleUIPanel;

        [Networked] public NetworkBool NetworkedIsRepaired { get; set; }
        [Networked] public int NetworkedStage { get; set; }
        private bool _localIsRepaired = false;
        private int _localStage = (int)PuzzleStage.Routing;

        // Trạng thái sửa riêng của máy phát này
        public bool IsRepaired => (Object != null && Object.IsValid) ? (bool)NetworkedIsRepaired : _localIsRepaired;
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
            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority)
                {
                    NetworkedIsRepaired = repaired;
                    if (repaired) NetworkedStage = (int)PuzzleStage.Completed;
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

        public override InteractType InteractionType
        {
            get
            {
                PlayerState local = PlayerState.FindLocalPlayer();
                return local != null && local.IsInfected ? InteractType.Hold : interactionType;
            }
        }

        public override float HoldDuration => Outbreak.Infected.InfectedSabotage.Duration;

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SetRepaired(NetworkBool repaired)
        {
            NetworkedIsRepaired = repaired;
            if (repaired) NetworkedStage = (int)PuzzleStage.Completed;
            else NetworkedStage = (int)PuzzleStage.Routing;

            var taskObj = GetComponent<GameTaskObject>();
            if (taskObj != null)
            {
                if (repaired) taskObj.ReportComplete();
                else taskObj.Reopen();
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
                if (!IsRepaired) return $"{gameObject.name} chưa hoạt động";
                if (stunned) return string.Empty;
                return $"Giữ [E] Phá {gameObject.name}";
            }

            // Kiểm tra điều kiện nhiên liệu (Tầng 1 -> Tầng 2)
            if (!HasFuelSupply())
            {
                return $"⚠️ Cần cấp nguyên liệu cho máy phát trước!";
            }

            if (IsRepaired)
            {
                return $"{gameObject.name} Đã Hoạt Động (100%)";
            }
            return $"Nhấn [E] Căn chỉnh / Sửa {gameObject.name}";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (player == null) return false;

            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out _))
            {
                if (state != null && state.IsInfected)
                {
                    if (state.IsIncapacitated || stunned) return false;
                    if (!IsRepaired) return false; // Chỉ phá khi máy đang chạy
                    return IsWithinDistance(player.transform.position);
                }
            }

            if (IsRepaired) return false;

            // Kiểm tra điều kiện nguyên liệu: Nếu có PowerGridManager và MainGenerator trong scene, bắt buộc phải có nhiên liệu
            if (!HasFuelSupply()) return false;

            // Nếu có GameTaskObject nhưng TaskManager chưa kích hoạt trong ván này thì bỏ qua
            var taskObj = GetComponent<GameTaskObject>();
            if (taskObj != null && TaskManager.Instance != null && !taskObj.IsTaskActive)
            {
                return false;
            }

            return IsWithinDistance(player.transform.position);
        }

        private bool HasFuelSupply()
        {
            if (PowerGridManager.Instance != null && PowerGridManager.Instance.MainGenerator != null)
            {
                return PowerGridManager.Instance.IsMainGeneratorOnline;
            }
            return true;
        }

        private bool IsWithinDistance(Vector3 playerPos)
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                Vector3 closestPoint = col.ClosestPoint(playerPos);
                return Vector3.Distance(closestPoint, playerPos) <= maxInteractionDistance;
            }
            return Vector3.Distance(transform.position, playerPos) <= maxInteractionDistance;
        }

        public override void OnInteract(PlayerController player)
        {
            if (player == null || !CanInteract(player)) return;

            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out _)
                && state != null && state.IsInfected)
            {
                SabotageGenerator(state, stunned);
                return;
            }

            // Mở puzzle cục bộ trên người chơi bấm E
            OpenPuzzleLocal(player);
        }

        private void SabotageGenerator(PlayerState state, bool stunned)
        {
            if (state == null || state.IsIncapacitated || stunned) return;
            if (!IsRepaired) return;

            SetRepaired(false);
            SetStage(PuzzleStage.Routing);

            state.AddEvolutionPoints(15f);
            NoiseManager.Instance?.MakeNoise(transform.position, 40f, NoiseType.GeneratorFail);
            Debug.Log($"<color=#FF5555>[GeneratorPuzzle] {gameObject.name} đã bị Infected phá hoại!</color>");

            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.EvaluateGrid();
            }
        }

        public void OnLocalInteract(PlayerController player)
        {
            OpenPuzzleLocal(player);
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
