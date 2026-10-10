using UnityEngine;
using UnityEngine.Events;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    public enum PuzzleStage
    {
        None,
        Routing,     // Vòng 1: Nối Ống / Truyền động
        Voltage,     // Vòng 2: Điện áp (220V)
        Frequency,   // Vòng 3: Khớp Tần số sóng
        Completed
    }

    public class GeneratorPuzzleManager : MonoBehaviour
    {
        public static GeneratorPuzzleManager Instance { get; private set; }

        [Header("Puzzle Settings")]
        public PuzzleStage currentStage = PuzzleStage.None;

        [Header("Events")]
        public UnityEvent OnPuzzleStarted;
        public UnityEvent<PuzzleStage> OnStageChanged;
        public UnityEvent OnPuzzleCompleted;
        public UnityEvent OnPuzzleFailed;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        public void StartPuzzle()
        {
            currentStage = PuzzleStage.Routing;
            OnPuzzleStarted?.Invoke();
            OnStageChanged?.Invoke(currentStage);
            Debug.Log("[GeneratorPuzzle] Bắt đầu Vòng 1: Truyền động!");
        }

        public void CompleteCurrentStage()
        {
            if (currentStage == PuzzleStage.Routing)
            {
                currentStage = PuzzleStage.Voltage;
                Debug.Log("[GeneratorPuzzle] Hoàn thành Vòng 1! Chuyển sang Vòng 2: Cân bằng Điện áp.");
            }
            else if (currentStage == PuzzleStage.Voltage)
            {
                currentStage = PuzzleStage.Frequency;
                Debug.Log("[GeneratorPuzzle] Hoàn thành Vòng 2! Chuyển sang Vòng 3: Khớp Tần số.");
            }
            else if (currentStage == PuzzleStage.Frequency)
            {
                currentStage = PuzzleStage.Completed;
                Debug.Log("[GeneratorPuzzle] HOÀN THÀNH TOÀN BỘ MINIGAME MÁY PHÁT ĐIỆN!");
                OnPuzzleCompleted?.Invoke();
                return;
            }

            OnStageChanged?.Invoke(currentStage);
        }

        public void FailPuzzle()
        {
            Debug.LogWarning("[GeneratorPuzzle] Giải sai! Máy phát chập điện.");
            currentStage = PuzzleStage.None;
            OnPuzzleFailed?.Invoke();
        }
    }
}
