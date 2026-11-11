using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Main Coordinator for presentation and micro-interactions in the Multiplayer Lobby UI.
    /// </summary>
    public class LobbyUIInteractivePresenter : MonoBehaviour
    {
        [Header("Sub-Controllers")]
        [SerializeField] private LobbyMapSelectionToggle mapToggle;
        [SerializeField] private CopyRoomCodeButton copyButton;
        [SerializeField] private UIReadyPulseEffect readyPulse;

        [Header("Player Slots Visuals")]
        [SerializeField] private List<TextMeshProUGUI> playerNames = new List<TextMeshProUGUI>();
        [SerializeField] private List<Image> playerAvatars = new List<Image>();

        private void Awake()
        {
            if (mapToggle == null) mapToggle = GetComponentInChildren<LobbyMapSelectionToggle>(true);
            if (copyButton == null) copyButton = GetComponentInChildren<CopyRoomCodeButton>(true);
            if (readyPulse == null) readyPulse = GetComponentInChildren<UIReadyPulseEffect>(true);
        }

        private float syncTimer = 0f;

        private void Update()
        {
            if (playerNames == null || playerNames.Count == 0) return;

            syncTimer += Time.deltaTime;
            if (syncTimer >= 0.5f)
            {
                syncTimer = 0f;
                SyncNetworkPlayers();
            }
        }

        private void SyncNetworkPlayers()
        {
            var activeLobbyPlayers = Object.FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            if (activeLobbyPlayers == null || activeLobbyPlayers.Length == 0) return;

            for (int i = 0; i < playerNames.Count; i++)
            {
                if (i < activeLobbyPlayers.Length && !string.IsNullOrEmpty(activeLobbyPlayers[i].PlayerName))
                {
                    playerNames[i].text = activeLobbyPlayers[i].PlayerName;
                }
            }
        }
    }
}
