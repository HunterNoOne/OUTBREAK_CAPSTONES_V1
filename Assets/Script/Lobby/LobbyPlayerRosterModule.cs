using System;
using System.Collections.Generic;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Module quản lý hiển thị danh sách 4 thẻ người chơi trong phòng.
    /// Gắn trực tiếp lên Panel_PlayerList.
    /// </summary>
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

        [Header("Player Slots (4 Slots)")]
        [SerializeField] private List<PlayerSlotUI> playerSlots = new List<PlayerSlotUI>();
        [SerializeField] private Sprite defaultAvatarSprite;

        private float pollTimer = 0f;

        private void Reset() => AutoBind();
        private void Awake() => AutoBind();

        private void AutoBind()
        {
            if (playerSlots == null || playerSlots.Count == 0)
            {
                playerSlots = new List<PlayerSlotUI>();
                for (int i = 0; i < 4; i++)
                {
                    Transform slotTr = transform.Find($"Slot_{i}") ?? transform.Find($"Slot_{i + 1}");
                    if (slotTr != null)
                    {
                        var slot = new PlayerSlotUI();
                        slot.rootSlot = slotTr.gameObject;

                        var nameTr = slotTr.Find("Txt_PlayerName") ?? slotTr.Find("Text_PlayerName") ?? slotTr.Find("Name");
                        if (nameTr != null) slot.txtPlayerName = nameTr.GetComponent<TextMeshProUGUI>();

                        var statusTr = slotTr.Find("Txt_Status") ?? slotTr.Find("Status");
                        if (statusTr != null) slot.txtStatus = statusTr.GetComponent<TextMeshProUGUI>();

                        var avatarTr = slotTr.Find("Img_Avatar") ?? slotTr.Find("Avatar");
                        if (avatarTr != null)
                        {
                            slot.imgAvatar = avatarTr.GetComponent<Image>();
                            var plusTr = avatarTr.Find("Txt_Plus") ?? avatarTr.Find("Text_Plus") ?? avatarTr.Find("Plus");
                            if (plusTr != null) slot.txtPlus = plusTr.GetComponent<TextMeshProUGUI>();
                            if (defaultAvatarSprite == null && i == 0 && slot.imgAvatar != null && slot.imgAvatar.sprite != null)
                            {
                                defaultAvatarSprite = slot.imgAvatar.sprite;
                            }
                        }

                        var pingTr = slotTr.Find("Img_Ping") ?? slotTr.Find("Ping");
                        if (pingTr != null) slot.imgPing = pingTr.GetComponent<Image>();

                        var badgeTr = slotTr.Find("Badge_Host") ?? slotTr.Find("Host_Badge");
                        if (badgeTr != null) slot.badgeHost = badgeTr.gameObject;

                        playerSlots.Add(slot);
                    }
                }

                if (defaultAvatarSprite == null && playerSlots.Count > 0 && playerSlots[0].imgAvatar != null && playerSlots[0].imgAvatar.sprite != null)
                {
                    defaultAvatarSprite = playerSlots[0].imgAvatar.sprite;
                }
            }
        }

        private void Update()
        {
            pollTimer += Time.deltaTime;
            if (pollTimer >= 0.5f)
            {
                pollTimer = 0f;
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
            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            NetworkRunner runner = net != null ? net.runner : null;

            if (runner == null || !runner.IsRunning)
            {
                if (LobbyCoordinator.Instance != null && !LobbyCoordinator.Instance.IsInRoom)
                {
                    return;
                }

                bool isHost = LobbyCoordinator.Instance == null || LobbyCoordinator.Instance.IsHost;
                DisplaySingleLocalPlayer(isHost ? "Bạn (Chủ phòng)" : "Bạn");
                return;
            }

            var lobby3DList = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            var pcList = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            var activePlayers = new List<PlayerRef>(runner.ActivePlayers);

            // Host luôn đứng đầu danh sách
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

            // Lấy sprite avatar từ Slot 0 nếu defaultAvatarSprite chưa có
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

                string myAccountName = GameSession.IsAuthenticated && GameSession.CurrentUser != null && !string.IsNullOrEmpty(GameSession.CurrentUser.username)
                    ? GameSession.CurrentUser.username
                    : "Bạn";

                string name = isLocal ? myAccountName : 
                              (p3D != null && !string.IsNullOrEmpty(p3D.PlayerName) ? p3D.PlayerName : 
                              (pcPlayer != null && !string.IsNullOrEmpty(pcPlayer.PlayerName) ? pcPlayer.PlayerName : $"Người chơi {player.PlayerId}"));

                if (isThisHost) name += " (Chủ phòng)";

                if (slot.txtPlayerName != null)
                {
                    slot.txtPlayerName.text = name;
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
                    if (isReady)
                    {
                        slot.txtStatus.text = "<color=#00FF88>ĐÃ SẴN SÀNG</color>";
                    }
                    else
                    {
                        slot.txtStatus.text = "<color=#FFD700>CHƯA SẴN SÀNG</color>";
                    }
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

            // Để trống các slot chưa có người
            for (int i = slotIndex; i < playerSlots.Count; i++)
            {
                var slot = playerSlots[i];
                if (slot.txtPlayerName != null)
                {
                    slot.txtPlayerName.text = "Đang chờ...";
                    slot.txtPlayerName.color = new Color(0.7f, 0.7f, 0.7f, 0.5f);
                }
                if (slot.txtStatus != null)
                {
                    slot.txtStatus.text = "";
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

        private void DisplaySingleLocalPlayer(string localName)
        {
            if (playerSlots.Count == 0) return;

            string myName = GameSession.IsAuthenticated && GameSession.CurrentUser != null && !string.IsNullOrEmpty(GameSession.CurrentUser.username)
                ? GameSession.CurrentUser.username
                : (!string.IsNullOrEmpty(localName) ? localName : "Bạn");

            var slot0 = playerSlots[0];
            if (slot0.rootSlot != null) slot0.rootSlot.SetActive(true);
            if (slot0.txtPlayerName != null) slot0.txtPlayerName.text = $"{myName} (Chủ phòng)";
            if (slot0.txtStatus != null) slot0.txtStatus.text = "<color=#00FF88>ĐÃ SẴN SÀNG</color>";
            if (slot0.badgeHost != null) slot0.badgeHost.SetActive(true);

            for (int i = 1; i < playerSlots.Count; i++)
            {
                var slot = playerSlots[i];
                if (slot.txtPlayerName != null) slot.txtPlayerName.text = "Đang chờ...";
                if (slot.txtStatus != null) slot.txtStatus.text = "";
                if (slot.badgeHost != null) slot.badgeHost.SetActive(false);
            }
        }
    }
}
