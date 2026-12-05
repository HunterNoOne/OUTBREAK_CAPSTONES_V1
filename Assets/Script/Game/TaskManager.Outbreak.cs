using System.Collections;
using Fusion;
using UnityEngine;
using Outbreak.UI;

namespace Outbreak.Game
{
    /// <summary>
    /// Màn Infected thắng (TriggerInfectedWin → IsGameLost → ShowEndgameUI(false)):
    /// key art + nhạc thắng, rồi Host đưa cả phòng về Lobby sau đếm ngược.
    /// </summary>
    public partial class TaskManager
    {
        [Header("Infected Victory")]
        [Tooltip("Số giây hiện màn Infected thắng trước khi Host đưa mọi người về Lobby.")]
        [SerializeField] private float outbreakReturnToLobbyDelay = 15f;

        /// <summary>Lý do Infected thắng (Host ghi trong TriggerInfectedWin, client đọc để hiện lên màn thắng).</summary>
        [Networked] private NetworkString<_128> InfectedWinReason { get; set; }

        /// <summary>Bài nhạc thắng do Host chọn (vị trí trong InfectedVictoryPlaylist).</summary>
        [Networked] private int VictoryTrackIndex { get; set; }

        // Host: số Survivor cao nhất từng có trong trận (CheckAllSurvivorsDowned).
        private int _maxSurvivorsSeen;

        /// <summary>Mọi client: gọi từ ShowEndgameUI(false).</summary>
        private void ShowOutbreakEndgame()
        {
            bool networked = Object != null && Object.IsValid;
            string reason = networked ? InfectedWinReason.ToString() : string.Empty;
            int trackIndex = networked ? VictoryTrackIndex : -1;
            if (string.IsNullOrEmpty(reason)) reason = "The outbreak has spread across the facility.";

            string subtitle =
                $"{reason}\n" +
                "<size=75%><i>Every infected person becomes a new source of transmission — an unbroken chain turns into a pandemic.</i></size>";

            var winUI = WinScreenUI.GetOrCreate(infectedWinPrefab);
            if (winUI != null)
                winUI.Show(MatchOutcome.OutbreakWin, subtitle, outbreakReturnToLobbyDelay, trackIndex);

            if (HasStateAuthority)
                StartCoroutine(ReturnToLobbyAfter(outbreakReturnToLobbyDelay));
        }

        private IEnumerator ReturnToLobbyAfter(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            NetWorkManager.Instance?.ReturnAllToLobby();
        }
    }
}
