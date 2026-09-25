using System;
using System.Collections.Generic;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace OUTBREAK.Lobby
{
    public partial class LobbyNetworkUIBridge
    {
        #region Player List Synchronization (Dynamic >= 4 Players)

        private static Sprite GetAvatarSprite(int index)
        {
            if (cachedAvatars == null)
            {
                cachedAvatars = new Sprite[4];
                for (int i = 0; i < 4; i++)
                {
                    cachedAvatars[i] = Resources.Load<Sprite>($"UI/spr_avatar_{i}");
                }
            }
            int safeIdx = Mathf.Abs(index) % 4;
            return cachedAvatars[safeIdx] ?? cachedAvatars[0];
        }

        public void RefreshPlayerListUI()
        {
            EnsurePanelPlayerListStructure();

            if (!isInRoom)
            {
                SetSlotsUnjoined();
                return;
            }

            NetworkRunner runner = (networkManager != null) ? networkManager.runner : registeredRunner;
            List<PlayerRef> activePlayers = (runner != null && runner.IsRunning)
                ? new List<PlayerRef>(runner.ActivePlayers)
                : new List<PlayerRef>();

            if (activePlayers.Count == 0)
            {
                UpdateStandaloneSlot();
                return;
            }

            if (runner != null && runner.IsRunning)
            {
                RegisterRunnerCallbacks(runner);
            }

            // Identify Host PlayerRef
            var host3D = LobbyPlayer3D.GetHostPlayer();
            PlayerRef hostRef = PlayerRef.None;

            if (runner != null && runner.IsServer)
            {
                hostRef = runner.LocalPlayer;
            }
            else if (host3D != null && host3D.Object != null)
            {
                hostRef = host3D.Object.InputAuthority != PlayerRef.None ? host3D.Object.InputAuthority : host3D.Object.StateAuthority;
            }

            if (hostRef == PlayerRef.None && activePlayers.Count > 0)
            {
                int minId = int.MaxValue;
                foreach (var p in activePlayers)
                {
                    if (p.PlayerId < minId)
                    {
                        minId = p.PlayerId;
                        hostRef = p;
                    }
                }
            }

            // Sort: Host always Slot 0, others by PlayerId ascending
            activePlayers.Sort((a, b) =>
            {
                if (a == hostRef) return -1;
                if (b == hostRef) return 1;
                return a.PlayerId.CompareTo(b.PlayerId);
            });

            // Update Header
            if (txtPlayerListHeader != null)
            {
                txtPlayerListHeader.text = $"DANH SÁCH PHÒNG ({activePlayers.Count})";
            }
            if (txtPlayerListSubtitle != null)
            {
                txtPlayerListSubtitle.text = "(Tối thiểu 4 người để bắt đầu)";
            }

            var lobby3DList = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            List<LobbyPlayerRosterModal.PlayerRosterItemData> rosterDataList = new List<LobbyPlayerRosterModal.PlayerRosterItemData>();

            int displaySlotCount = Mathf.Max(4, activePlayers.Count);

            // Tự động sinh thêm slot UI động nếu danh sách vượt quá số lượng hiện tại
            while (playerSlots.Count < displaySlotCount)
            {
                PlayerSlotUI newSlot = CreateDynamicPlayerSlot(playerListContent, playerSlots.Count);
                playerSlots.Add(newSlot);
            }

            for (int i = 0; i < playerSlots.Count; i++)
            {
                var slot = playerSlots[i];
                if (slot == null || slot.rootSlot == null) continue;

                if (i < displaySlotCount)
                {
                    slot.rootSlot.SetActive(true);

                    if (i < activePlayers.Count)
                    {
                        PlayerRef pRef = activePlayers[i];
                        bool isThisHost = (pRef == hostRef) || (runner != null && runner.IsServer && pRef == runner.LocalPlayer);
                        bool isLocal = (runner != null && pRef == runner.LocalPlayer);

                        LobbyPlayer3D p3D = null;
                        if (lobby3DList != null)
                        {
                            foreach (var lp in lobby3DList)
                            {
                                if (lp != null && lp.Object != null)
                                {
                                    if (lp.Object.InputAuthority == pRef || (isThisHost && lp.Object.HasStateAuthority))
                                    {
                                        p3D = lp;
                                        break;
                                    }
                                }
                            }
                        }

                        // Determine Name
                        string playerName = "";
                        if (isLocal)
                        {
                            if (GameSession.IsAuthenticated && GameSession.CurrentUser != null && !string.IsNullOrEmpty(GameSession.CurrentUser.username))
                            {
                                playerName = GameSession.CurrentUser.username + " (Bạn)";
                            }
                            else
                            {
                                playerName = isThisHost ? "Bạn (Chủ phòng)" : "Bạn (Thành viên)";
                            }
                        }
                        else if (p3D != null && !string.IsNullOrEmpty(p3D.PlayerName))
                        {
                            playerName = p3D.PlayerName;
                        }
                        else
                        {
                            playerName = isThisHost ? $"Chủ phòng (Player {pRef.PlayerId})" : $"Player {pRef.PlayerId}";
                        }

                        // Determine Status
                        string statusText = "";
                        Color statusColor = new Color(0f, 1f, 0.533f); // Emerald green
                        bool isReady = false;

                        if (isThisHost)
                        {
                            statusText = "ĐÃ SẴN SÀNG";
                            statusColor = new Color(0f, 1f, 0.533f);
                            isReady = true;
                        }
                        else if (isLocal)
                        {
                            statusText = isClientReady ? "ĐÃ SẴN SÀNG" : "ĐANG CHUẨN BỊ";
                            statusColor = isClientReady ? new Color(0f, 1f, 0.533f) : new Color(0.9f, 0.7f, 0.2f);
                            isReady = isClientReady;
                        }
                        else if (p3D != null)
                        {
                            statusText = p3D.IsReady ? "ĐÃ SẴN SÀNG" : "ĐANG CHUẨN BỊ";
                            statusColor = p3D.IsReady ? new Color(0f, 1f, 0.533f) : new Color(0.9f, 0.7f, 0.2f);
                            isReady = p3D.IsReady;
                        }
                        else
                        {
                            statusText = "ĐANG CHUẨN BỊ";
                            statusColor = new Color(0.9f, 0.7f, 0.2f);
                            isReady = false;
                        }

                        // Apply to slot UI
                        SetSlotOccupied(slot, i, playerName, statusText, statusColor, isThisHost);

                        // Thêm dữ liệu cho Modal Roster
                        rosterDataList.Add(new LobbyPlayerRosterModal.PlayerRosterItemData
                        {
                            playerRef = pRef,
                            playerName = playerName,
                            isHost = isThisHost,
                            isLocal = isLocal,
                            isReady = isReady,
                            statusText = statusText,
                            statusColor = statusColor,
                            avatarSprite = GetAvatarSprite(i),
                            pingMs = 28
                        });
                    }
                    else
                    {
                        SetSlotWaiting(slot);
                    }
                }
                else
                {
                    slot.rootSlot.SetActive(false);
                }
            }

            if (rosterModal != null)
            {
                rosterModal.RefreshRoster(rosterDataList, IsHost, HandleKickPlayer);
            }
        }

        private void SetSlotOccupied(PlayerSlotUI slot, int index, string playerName, string statusText, Color statusColor, bool isHost)
        {
            if (slot == null) return;

            if (slot.txtPlayerName != null)
            {
                slot.txtPlayerName.text = playerName;
                slot.txtPlayerName.color = Color.white;
                RectTransform pnRect = slot.txtPlayerName.GetComponent<RectTransform>();
                if (pnRect != null) pnRect.anchoredPosition = new Vector2(80f, 12f);
            }

            if (slot.txtStatus != null)
            {
                slot.txtStatus.gameObject.SetActive(true);
                slot.txtStatus.text = statusText;
                slot.txtStatus.color = statusColor;
            }

            if (slot.badgeHost != null)
            {
                slot.badgeHost.SetActive(isHost);
            }

            if (slot.imgAvatar != null)
            {
                slot.imgAvatar.gameObject.SetActive(true);
                slot.imgAvatar.color = Color.white;
                Sprite av = GetAvatarSprite(index);
                if (av != null) slot.imgAvatar.sprite = av;

                Transform plus = slot.imgAvatar.transform.Find("Txt_Plus");
                if (plus != null) plus.gameObject.SetActive(false);
            }

            if (slot.imgPing != null)
            {
                slot.imgPing.gameObject.SetActive(true);
                slot.imgPing.color = new Color(0f, 1f, 0.533f, 0.95f); // Wifi xanh sáng
            }
        }

        private void SetSlotWaiting(PlayerSlotUI slot)
        {
            if (slot == null) return;

            if (slot.txtPlayerName != null)
            {
                slot.txtPlayerName.text = "Đang chờ...";
                slot.txtPlayerName.color = new Color(0.886f, 0.91f, 0.941f, 0.85f);
                RectTransform pnRect = slot.txtPlayerName.GetComponent<RectTransform>();
                if (pnRect != null) pnRect.anchoredPosition = new Vector2(80f, 0f);
            }

            if (slot.txtStatus != null)
            {
                slot.txtStatus.text = "";
                slot.txtStatus.gameObject.SetActive(false);
            }

            if (slot.badgeHost != null)
            {
                slot.badgeHost.SetActive(false);
            }

            if (slot.imgAvatar != null)
            {
                slot.imgAvatar.gameObject.SetActive(true);
                slot.imgAvatar.color = new Color(1f, 1f, 1f, 0.35f);

                Transform plus = slot.imgAvatar.transform.Find("Txt_Plus");
                if (plus != null) plus.gameObject.SetActive(true);
            }

            if (slot.imgPing != null)
            {
                slot.imgPing.gameObject.SetActive(true);
                slot.imgPing.color = new Color(0.4f, 0.5f, 0.6f, 0.45f); // Xám mờ
            }
        }

        private void UpdateStandaloneSlot()
        {
            EnsurePanelPlayerListStructure();

            if (txtPlayerListHeader != null)
            {
                txtPlayerListHeader.text = "DANH SÁCH PHÒNG (1)";
            }
            if (txtPlayerListSubtitle != null)
            {
                txtPlayerListSubtitle.text = "(Tối thiểu 4 người để bắt đầu)";
            }

            string myName = IsHost ? "Bạn (Chủ phòng)" : "Bạn (Thành viên)";
            if (GameSession.IsAuthenticated && GameSession.CurrentUser != null && !string.IsNullOrEmpty(GameSession.CurrentUser.username))
            {
                myName = GameSession.CurrentUser.username + " (Bạn)";
            }

            while (playerSlots.Count < 4)
            {
                PlayerSlotUI newSlot = CreateDynamicPlayerSlot(playerListContent, playerSlots.Count);
                playerSlots.Add(newSlot);
            }

            for (int i = 0; i < playerSlots.Count; i++)
            {
                var slot = playerSlots[i];
                if (slot == null || slot.rootSlot == null) continue;

                if (i < 4)
                {
                    slot.rootSlot.SetActive(true);
                    if (i == 0)
                    {
                        SetSlotOccupied(slot, 0, myName, "ĐÃ SẴN SÀNG", new Color(0f, 1f, 0.533f), IsHost);
                    }
                    else
                    {
                        SetSlotWaiting(slot);
                    }
                }
                else
                {
                    slot.rootSlot.SetActive(false);
                }
            }

            if (rosterModal != null)
            {
                var standaloneRoster = new List<LobbyPlayerRosterModal.PlayerRosterItemData>
                {
                    new LobbyPlayerRosterModal.PlayerRosterItemData
                    {
                        playerRef = PlayerRef.None,
                        playerName = myName,
                        isHost = IsHost,
                        isLocal = true,
                        isReady = true,
                        statusText = "ĐÃ SẴN SÀNG",
                        statusColor = new Color(0f, 1f, 0.533f),
                        avatarSprite = GetAvatarSprite(0),
                        pingMs = 5
                    }
                };
                rosterModal.RefreshRoster(standaloneRoster, IsHost, HandleKickPlayer);
            }
        }

        #endregion
    }
}