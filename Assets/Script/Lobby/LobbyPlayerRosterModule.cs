using System;
using System.Collections.Generic;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public class LobbyPlayerRosterModule : MonoBehaviour
    {
        [Serializable]
        public class PlayerSlotUI
        {
            public GameObject rootSlot;
            public TextMeshProUGUI txtPlayerName;
            public TextMeshProUGUI txtStatus;
            public Image imgAvatar;
            public TextMeshProUGUI txtPlus;
            public Image imgPing;
            public GameObject badgeHost;
        }

        [Header("Player Slots (6 Slots)")]
        [SerializeField] private List<PlayerSlotUI> playerSlots = new List<PlayerSlotUI>();
        [SerializeField] private Sprite defaultAvatarSprite;

        private float _nextPollTime = 0f;
        private readonly List<PlayerRef> _activePlayersBuffer = new List<PlayerRef>(8);

        private void Update()
        {
            if (Time.unscaledTime >= _nextPollTime)
            {
                _nextPollTime = Time.unscaledTime + 0.5f;
                RefreshRoster();
            }
        }

        public void SetSlots(List<PlayerSlotUI> slots)
        {
            playerSlots = slots;
            RefreshRoster();
        }

        public void RefreshRoster()
        {
            var net = NetWorkManager.Instance != null ? NetWorkManager.Instance : FindAnyObjectByType<NetWorkManager>();
            NetworkRunner runner = net != null ? net.runner : null;

            if (runner == null || !runner.IsRunning)
            {
                if (LobbyCoordinator.Instance != null && !LobbyCoordinator.Instance.IsInRoom)
                {
                    return;
                }

                DisplaySingleLocalPlayer();
                return;
            }

            var lobby3DList = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            var pcList = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            _activePlayersBuffer.Clear();
            _activePlayersBuffer.AddRange(runner.ActivePlayers);
            var activePlayers = _activePlayersBuffer;

            PlayerRef hostRef = runner.IsServer ? runner.LocalPlayer : PlayerRef.None;
            if (hostRef == PlayerRef.None && activePlayers.Count > 0)
            {
                int minId = int.MaxValue;
                foreach (var p in activePlayers)
                {
                    if (p.PlayerId < minId) { minId = p.PlayerId; hostRef = p; }
                }
            }

            activePlayers.Sort((a, b) =>
            {
                if (a == hostRef) return -1;
                if (b == hostRef) return 1;
                return a.PlayerId.CompareTo(b.PlayerId);
            });

            if (defaultAvatarSprite == null && playerSlots.Count > 0 && playerSlots[0].imgAvatar != null && playerSlots[0].imgAvatar.sprite != null)
            {
                defaultAvatarSprite = playerSlots[0].imgAvatar.sprite;
            }

            int slotIndex = 0;
            foreach (var player in activePlayers)
            {
                if (slotIndex >= playerSlots.Count) break;

                var slot = playerSlots[slotIndex];
                if (slot.rootSlot != null) slot.rootSlot.SetActive(true);

                bool isThisHost = (player == hostRef) || (runner.IsServer && player == runner.LocalPlayer);
                bool isLocal = (player == runner.LocalPlayer);

                LobbyPlayer3D p3D = null;
                if (lobby3DList != null)
                {
                    foreach (var lp in lobby3DList)
                    {
                        if (lp != null && lp.Object != null && (lp.Object.InputAuthority == player || (isThisHost && lp.Object.HasStateAuthority)))
                        {
                            p3D = lp;
                            break;
                        }
                    }
                }

                PlayerController pcPlayer = null;
                if (pcList != null)
                {
                    foreach (var pc in pcList)
                    {
                        if (pc != null && pc.Object != null && pc.Object.IsValid && (pc.Object.InputAuthority == player || (isThisHost && pc.Object.HasStateAuthority)))
                        {
                            pcPlayer = pc;
                            break;
                        }
                    }
                }

                string myAccountName = PlayerProfileManager.GetNickname();

                string name = isLocal ? myAccountName : 
                              (p3D != null && !string.IsNullOrEmpty(p3D.PlayerName) ? p3D.PlayerName : 
                              (pcPlayer != null && !string.IsNullOrEmpty(pcPlayer.PlayerName) ? pcPlayer.PlayerName : $"Player {player.PlayerId}"));

                if (isThisHost) name += " (HOST)";

                if (slot.txtPlayerName != null)
                {
                    if (slot.txtPlayerName.text != name) slot.txtPlayerName.text = name;
                    slot.txtPlayerName.color = Color.white;
                }
                if (slot.badgeHost != null) slot.badgeHost.SetActive(isThisHost);

                bool isReady = false;
                if (isThisHost)
                {
                    isReady = true;
                }
                else
                {
                    if (p3D != null && p3D.Object != null && p3D.Object.IsValid && p3D.IsReady) isReady = true;
                    if (pcPlayer != null && pcPlayer.Object != null && pcPlayer.Object.IsValid && pcPlayer.IsLobbyReady) isReady = true;
                }

                if (slot.txtStatus != null)
                {
                    slot.txtStatus.gameObject.SetActive(true);
                    string statusText = isReady ? "<color=#00FF88>READY</color>" : "<color=#FFD700>NOT READY YET</color>";
                    if (slot.txtStatus.text != statusText) slot.txtStatus.text = statusText;
                }

                if (slot.imgAvatar != null)
                {
                    slot.imgAvatar.gameObject.SetActive(true);
                    slot.imgAvatar.color = Color.white;
                    if (defaultAvatarSprite != null)
                    {
                        slot.imgAvatar.sprite = defaultAvatarSprite;
                    }
                }

                if (slot.txtPlus != null)
                {
                    slot.txtPlus.gameObject.SetActive(false);
                }

                if (slot.imgPing != null)
                {
                    slot.imgPing.gameObject.SetActive(true);
                    slot.imgPing.color = new Color(0.2f, 0.9f, 0.3f, 1f);
                }

                slotIndex++;
            }

            for (int i = slotIndex; i < playerSlots.Count; i++)
            {
                var slot = playerSlots[i];
                if (slot.txtPlayerName != null)
                {
                    if (slot.txtPlayerName.text != "WAITING...") slot.txtPlayerName.text = "WAITING...";
                    slot.txtPlayerName.color = new Color(0.7f, 0.7f, 0.7f, 0.5f);
                }
                if (slot.txtStatus != null)
                {
                    if (slot.txtStatus.text != "") slot.txtStatus.text = "";
                    slot.txtStatus.gameObject.SetActive(false);
                }
                if (slot.imgAvatar != null)
                {
                    slot.imgAvatar.color = new Color(1f, 1f, 1f, 0.2f);
                }
                if (slot.txtPlus != null)
                {
                    slot.txtPlus.gameObject.SetActive(true);
                }
                if (slot.badgeHost != null) slot.badgeHost.SetActive(false);
                if (slot.imgPing != null) slot.imgPing.color = new Color(0.4f, 0.4f, 0.4f, 0.2f);
            }
        }

        private void DisplaySingleLocalPlayer()
        {
            if (playerSlots.Count == 0) return;

            string myName = PlayerProfileManager.GetNickname();

            var slot0 = playerSlots[0];
            if (slot0.rootSlot != null) slot0.rootSlot.SetActive(true);
            if (slot0.txtPlayerName != null) slot0.txtPlayerName.text = $"{myName} (Host)";
            if (slot0.txtStatus != null) slot0.txtStatus.text = "<color=#00FF88>READY</color>";
            if (slot0.badgeHost != null) slot0.badgeHost.SetActive(true);

            for (int i = 1; i < playerSlots.Count; i++)
            {
                var slot = playerSlots[i];
                if (slot.txtPlayerName != null) slot.txtPlayerName.text = "WAITING...";
                if (slot.txtStatus != null) slot.txtStatus.text = "";
                if (slot.badgeHost != null) slot.badgeHost.SetActive(false);
            }
        }
    }
}
