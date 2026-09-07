using Fusion;
using UnityEngine;

namespace Outbreak.Game
{
    public class TaskManager : NetworkBehaviour
    {
        public static TaskManager Instance { get; private set; }

        [Header("Task Settings")]
        [SerializeField] private int requiredTotalTasks = 3;
        public int RequiredTotalTasks => requiredTotalTasks;

        [Networked] public int CompletedTasks { get; set; }
        [Networked] public NetworkBool IsGameWon { get; set; }

        private ChangeDetector _changeDetector;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        public override void Spawned()
        {
            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
        }

        public override void Render()
        {
            foreach (var change in _changeDetector.DetectChanges(this))
            {
                switch (change)
                {
                    case nameof(IsGameWon):
                        if (IsGameWon)
                        {
                            OnGameWon();
                        }
                        break;
                }
            }
        }

        public void CompleteTask(int taskValue = 1)
        {
            if (!HasStateAuthority) return;

            CompletedTasks += taskValue;
            Debug.Log($"[TaskManager] Nhiệm vụ đã hoàn thành! ({CompletedTasks}/{requiredTotalTasks})");

            if (CompletedTasks >= requiredTotalTasks && !IsGameWon)
            {
                TriggerGameWin();
            }
        }

        public void TriggerGameWin()
        {
            if (!HasStateAuthority) return;
            
            if (!IsGameWon)
            {
                IsGameWon = true;
                Debug.Log("[TaskManager] Trò chơi kết thúc, Survivor đã chiến thắng!");
            }
        }

        private void OnGameWon()
        {
            // TODO: Bật màn hình Win Screen, dừng game, kết thúc trận đấu.
            Debug.Log(">>> WIN SCREEN: NHIỆM VỤ HOÀN TẤT! CHIẾN THẮNG! <<<");
        }
    }
}
