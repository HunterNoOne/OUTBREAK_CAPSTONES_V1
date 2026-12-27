using OUTBREAK.Interaction;
using OUTBREAK.UI;
using UnityEngine;

namespace OUTBREAK.Lobby.QuizBattle
{
    /// <summary>
    /// Updates a WorldLocationLabel above each Quiz Battle laptop in the Lobby
    /// with per-station live status (Idle / In Use / Waiting 1v1 / Playing vs Bot / Playing 1v1).
    /// </summary>
    [RequireComponent(typeof(WorldLocationLabel))]
    public class QuizBattleWorldStatusLabel : MonoBehaviour
    {
        [SerializeField] private WorldLocationLabel locationLabel;
        [SerializeField] private LobbyQuizBattleInteractable stationInteractable;

        [Header("Status Text")]
        [SerializeField] private string title = "QUIZ BATTLE";
        [SerializeField] private string idleSuffix = "[E] PLAY";

        private string _lastText;

        private void Awake()
        {
            if (locationLabel == null) locationLabel = GetComponent<WorldLocationLabel>();
            if (stationInteractable == null) stationInteractable = GetComponent<LobbyQuizBattleInteractable>();
        }

        private void Update()
        {
            if (locationLabel == null) return;

            string status = ResolveStatusText();
            if (status == _lastText) return;
            _lastText = status;
            locationLabel.SetLabelText(status);
        }

        private string ResolveStatusText()
        {
            int idx = stationInteractable != null ? stationInteractable.StationIndex : 0;
            var bridge = QuizBattleNetworkBridge.Instance;
            QuizStationState state = bridge != null ? bridge.GetStationState(idx) : QuizStationState.Idle;

            return state switch
            {
                QuizStationState.Menu => $"{title}\n<color=#00E5FF>IN USE</color>",
                QuizStationState.WaitingPvp => $"{title}\n<color=#FFD93D>WAITING 1v1 (1/2)</color>",
                QuizStationState.PlayingBot => $"{title}\n<color=#00FFA3>PLAYING VS BOT</color>",
                QuizStationState.PlayingPvp => $"{title}\n<color=#FF6B6B>PLAYING 1v1</color>",
                _ => $"{title}\n{idleSuffix}"
            };
        }
    }
}
