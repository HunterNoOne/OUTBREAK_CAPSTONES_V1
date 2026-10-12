using Outbreak.Interaction;
using Outbreak.Game;
using UnityEngine;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    public class GeneratorPuzzleInteractable : NetworkInteractableObject
    {
        [Header("UI Reference")]
        public GameObject generatorPuzzleUIPanel; // Kéo thả Canvas Minigame vào đây

        // Dummies for UI
        public bool IsRepaired => GeneratorPuzzleManager.Instance != null && GeneratorPuzzleManager.Instance.currentStage == PuzzleStage.Completed;
        public float RepairProgress => GeneratorPuzzleManager.Instance != null ? (float)GeneratorPuzzleManager.Instance.currentStage : 0f;
        public float TotalRepairTime => (float)PuzzleStage.Completed;

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (GeneratorPuzzleManager.Instance != null && 
                GeneratorPuzzleManager.Instance.currentStage == PuzzleStage.Completed)
            {
                return "Máy Phát Điện Đã Hoạt Động (100%)";
            }
            return "Nhấn [E] Bật Bảng Điều Khiển";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (GeneratorPuzzleManager.Instance != null && 
                GeneratorPuzzleManager.Instance.currentStage == PuzzleStage.Completed)
            {
                return false;
            }

            var taskObj = GetComponent<GameTaskObject>();
            if (taskObj != null && !taskObj.IsTaskActive) return false;

            return Vector3.Distance(transform.position, player.transform.position) <= maxInteractionDistance;
        }

        public override void OnInteract(PlayerController player)
        {
            // Bật UI và bắt đầu Vòng 1
            if (generatorPuzzleUIPanel != null)
            {
                generatorPuzzleUIPanel.SetActive(true);
                GeneratorPuzzleManager.Instance.StartPuzzle();
            }
        }
        
        // Vì minigame này dùng UI nên không cần Hold như cũ nữa
        public override void OnHoldProgress(PlayerController player, float progress) { }
        public override void OnCancelInteract(PlayerController player) { }
        public override void Render() { }
    }
}
