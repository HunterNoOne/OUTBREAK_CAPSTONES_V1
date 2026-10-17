using Fusion;
using Outbreak.Interaction;
using Outbreak.Game;
using UnityEngine;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    public class GeneratorPuzzleInteractable : NetworkInteractableObject
    {
        [Header("UI Reference")]
        [Tooltip("Kéo thả GeneratorPuzzleUI_Canvas hoặc Panel_GeneratorPuzzle vào đây")]
        public GameObject generatorPuzzleUIPanel;

        [Networked] public NetworkBool NetworkedIsRepaired { get; set; }
        private bool _localIsRepaired = false;

        // Trạng thái sửa riêng của máy phát này
        public bool IsRepaired => (Object != null && Object.IsValid) ? (bool)NetworkedIsRepaired : _localIsRepaired;
        public float RepairProgress => IsRepaired ? (float)PuzzleStage.Completed : (GeneratorPuzzleManager.Instance != null && GeneratorPuzzleManager.Instance.CurrentTargetGenerator == this ? (float)GeneratorPuzzleManager.Instance.currentStage : 0f);
        public float TotalRepairTime => (float)PuzzleStage.Completed;

        public void SetRepaired(bool repaired)
        {
            _localIsRepaired = repaired;
            if (Object != null && Object.IsValid && HasStateAuthority)
            {
                NetworkedIsRepaired = repaired;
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

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (IsRepaired)
            {
                return $"{gameObject.name} Đã Hoạt Động (100%)";
            }
            return $"Nhấn [E] Sửa {gameObject.name}";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (player == null) return false;
            if (IsRepaired) return false;

            // Nếu có GameTaskObject nhưng TaskManager chưa kích hoạt trong ván này thì bỏ qua
            // (Tuy nhiên nếu không có TaskManager trong scene - chế độ test độc lập - thì vẫn cho tương tác)
            var taskObj = GetComponent<GameTaskObject>();
            if (taskObj != null && TaskManager.Instance != null && !taskObj.IsTaskActive)
            {
                return false;
            }

            // Tính khoảng cách chuẩn: ưu tiên điểm gần nhất trên Collider nếu có
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                Vector3 closestPoint = col.ClosestPoint(player.transform.position);
                return Vector3.Distance(closestPoint, player.transform.position) <= maxInteractionDistance;
            }

            return Vector3.Distance(transform.position, player.transform.position) <= maxInteractionDistance;
        }

        public override void OnInteract(PlayerController player)
        {
            if (player != null && !CanInteract(player)) return;

            // Mở puzzle cục bộ trên người chơi bấm E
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
