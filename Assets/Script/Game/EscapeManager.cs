using Fusion;
using UnityEngine;

namespace Outbreak.Game
{
    public class EscapeManager : NetworkBehaviour
    {
        public static EscapeManager Instance { get; private set; }

        [Header("Escape Settings")]
        [SerializeField] private int requiredGenerators = 3;
        public int RequiredGenerators => requiredGenerators;

        [Networked] public int RepairedGenerators { get; set; }
        [Networked] public NetworkBool IsEscapeAvailable { get; set; }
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

        public void OnGeneratorRepaired()
        {
            if (!HasStateAuthority) return;

            RepairedGenerators++;
            Debug.Log($"[EscapeManager] Máy phát điện đã được sửa! ({RepairedGenerators}/{requiredGenerators})");

            if (RepairedGenerators >= requiredGenerators && !IsEscapeAvailable)
            {
                IsEscapeAvailable = true;
                Debug.Log("[EscapeManager] Đã đủ máy phát điện. CỬA THOÁT HIỂM ĐÃ MỞ!");
            }
        }

        public override void Render()
        {
            foreach (var change in _changeDetector.DetectChanges(this))
            {
                switch (change)
                {
                    case nameof(IsEscapeAvailable):
                        if (IsEscapeAvailable)
                        {
                            // Trigger UI or Audio on all clients
                            OnEscapeAvailable();
                        }
                        break;
                    case nameof(IsGameWon):
                        if (IsGameWon)
                        {
                            OnGameWon();
                        }
                        break;
                }
            }
        }

        private void OnEscapeAvailable()
        {
            // TODO: Mở nhạc kịch tính, hiện UI thông báo
            Debug.Log(">>> TOÀN THỂ NGƯỜI CHƠI: CỬA THOÁT HIỂM ĐÃ MỞ! CHẠY VÀO KHU VỰC THOÁT HIỂM! <<<");
        }

        public void TriggerGameWin()
        {
            if (!HasStateAuthority) return;
            
            if (!IsGameWon)
            {
                IsGameWon = true;
                Debug.Log("[EscapeManager] Trò chơi kết thúc, người chơi đã chiến thắng!");
            }
        }

        private void OnGameWon()
        {
            // TODO: Bật màn hình Win Screen, dừng game, kết thúc trận đấu.
            Debug.Log(">>> WIN SCREEN: MỌI NGƯỜI ĐÃ THOÁT THÀNH CÔNG! <<<");
        }
    }
}
