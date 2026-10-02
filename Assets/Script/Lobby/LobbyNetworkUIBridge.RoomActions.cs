using System;
using System.Collections;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public partial class LobbyNetworkUIBridge
    {

        #region Lobby State Management (Chưa vào phòng vs Đã vào phòng)

        /// <summary>
        /// Chuyển đổi 2 trạng thái cốt lõi của sảnh chờ:
        /// inRoom == false: Hiện Panel_RoomActions (Tạo/Vào phòng), ẩn Area_RoomCode, ẩn Exit & Ready, slot báo "Chưa vào phòng".
        /// inRoom == true: Ẩn Panel_RoomActions, hiện Area_RoomCode (mã thật + Copy), hiện Exit & Ready, load người chơi.
        /// </summary>
        public void SetLobbyState(bool inRoom, string roomCode = "")
        {
            isInRoom = inRoom;
            if (!string.IsNullOrEmpty(roomCode)) currentRoomCode = roomCode;

            gameObject.SetActive(true);
            Canvas canvas = GetComponent<Canvas>();
            if (canvas != null) canvas.enabled = true;

            if (panelRoom != null && panelRoom != this.gameObject) panelRoom.SetActive(true);
            if (panelMenuModal != null && panelMenuModal != this.gameObject) panelMenuModal.SetActive(false);

            EnsurePanelRoomActions();
            EnsurePanelPlayerListStructure();
            EnsureMapCardStructure(btnMapResearchLab, "KHUYÊN DÙNG");
            EnsureMapCardStructure(btnMapSchool, "THỬ THÁCH");

            // Toggles
            if (panelRoomActions != null) panelRoomActions.SetActive(!inRoom);
            if (areaRoomCode != null) areaRoomCode.SetActive(inRoom);
            if (btnExitRoom != null) btnExitRoom.gameObject.SetActive(inRoom);
            if (btnReady != null) btnReady.gameObject.SetActive(inRoom);

            // Luôn hiển thị đầy đủ toàn bộ UI sảnh 2 bên theo thiết kế (cả khi chưa vào phòng lẫn khi đã vào phòng)
            if (panelMapSelection != null) panelMapSelection.SetActive(true);
            if (panelPlayerList != null) panelPlayerList.SetActive(true);

            // Căn chỉnh vị trí tiêu đề: Ra lề trái 60 khi chưa vào phòng, dời sang 205 khi đã vào phòng (nhường chỗ cho nút Rời phòng)
            Transform topBar = transform.Find("Panel_Room/Header_TopBar") ?? transform.Find("Header_TopBar");
            if (topBar != null)
            {
                Transform titleT = topBar.Find("Txt_LobbyTitle");
                if (titleT != null)
                {
                    RectTransform titleRect = titleT.GetComponent<RectTransform>();
                    if (titleRect != null)
                    {
                        titleRect.anchoredPosition = new Vector2(inRoom ? 205f : 60f, 0f);
                    }
                }
            }

            if (inRoom)
            {
                if (networkManager != null && networkManager.runner != null)
                {
                    RegisterRunnerCallbacks(networkManager.runner);
                }

                UpdateRoomCodeDisplay();
                RefreshPlayerListUI();
                UpdateHostPrivileges();

                int curMap = (mapSelectionUI != null) ? mapSelectionUI.SelectedMapIndex : lastSyncedMapIndex;
                if (curMap < 0) curMap = 0;
                SetSelectedMap(curMap);
            }
            else
            {
                SetSlotsUnjoined();

                int curMap = (mapSelectionUI != null) ? mapSelectionUI.SelectedMapIndex : lastSyncedMapIndex;
                if (curMap < 0) curMap = 0;
                SetSelectedMap(curMap);
            }
        }

        public void ShowRoom(string code)
        {
            SetLobbyState(true, code);
        }

        public void ShowMenu()
        {
            SetLobbyState(false);
        }

        private void SetSlotsUnjoined()
        {
            if (txtPlayerListHeader != null)
            {
                txtPlayerListHeader.text = "DANH SÁCH PHÒNG (0)";
            }
            if (txtPlayerListSubtitle != null)
            {
                txtPlayerListSubtitle.text = "(Tối thiểu 4 người để bắt đầu)";
            }

            for (int i = 0; i < playerSlots.Count; i++)
            {
                var slot = playerSlots[i];
                if (slot == null || slot.rootSlot == null) continue;

                if (i < 4)
                {
                    slot.rootSlot.SetActive(true);
                    if (slot.txtPlayerName != null)
                    {
                        slot.txtPlayerName.text = "Chưa vào phòng";
                        slot.txtPlayerName.color = new Color(0.6f, 0.7f, 0.8f, 0.6f);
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
                        slot.imgPing.color = new Color(0.3f, 0.4f, 0.5f, 0.3f);
                    }
                }
                else
                {
                    slot.rootSlot.SetActive(false);
                }
            }
        }

        #endregion


        #region Actions: Tạo & Vào Phòng (Direct & Modal)

        public void OnCreateRoomClicked()
        {
            Debug.Log("<color=#00F5FF>[LobbyUIBridge] Người chơi bấm TẠO PHÒNG...</color>");

            if (lobbyUIManager != null)
            {
                lobbyUIManager.OnCreateRoomClicked();
                string code = lobbyUIManager.CurrentRoomCode;
                if (string.IsNullOrEmpty(code)) code = GenerateRandomCode(6);
                SetLobbyState(true, code);
            }
            else if (networkManager != null)
            {
                string code = GenerateRandomCode(6);
                currentRoomCode = code;
                networkManager.StartHostWithCode(code);
                SetLobbyState(true, code);
            }
            else
            {
                SetLobbyState(true, "OUT-" + UnityEngine.Random.Range(1000, 9999));
            }
        }

        public void OnJoinRoomClicked()
        {
            string code = "";
            if (inputJoinCode != null && !string.IsNullOrEmpty(inputJoinCode.text))
            {
                code = inputJoinCode.text.Trim().ToUpper();
            }
            else if (inputRoomCode != null && !string.IsNullOrEmpty(inputRoomCode.text))
            {
                code = inputRoomCode.text.Trim().ToUpper();
            }

            if (string.IsNullOrEmpty(code))
            {
                Debug.LogWarning("[LobbyUIBridge] Vui lòng nhập mã phòng hợp lệ để tham gia!");
                return;
            }

            Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Người chơi tham gia phòng mã: {code}</color>");
            currentRoomCode = code;

            if (lobbyUIManager != null)
            {
                if (lobbyUIManager.InputRoomCode != null)
                    lobbyUIManager.InputRoomCode.text = code;
                lobbyUIManager.OnJoinRoomClicked(code);
            }
            else if (networkManager != null)
            {
                networkManager.JoinRoomWithCode(code);
            }
        }

        public void OnExitRoomClicked()
        {
            Debug.Log("<color=#FFD700>[LobbyUIBridge] Thoát phòng, quay lại trạng thái Chưa Vào Phòng.</color>");
            isClientReady = false;

            if (networkManager != null)
            {
                networkManager.Disconnect();
            }

            SetLobbyState(false);
        }

        public void OnSettingsClicked()
        {
            if (settingsModal != null)
            {
                settingsModal.Open();
            }
            else
            {
                ResolveReferences();
                if (settingsModal != null) settingsModal.Open();
            }
        }

        #endregion

        #region Network Callbacks

        private void OnRoomCreatedHandler(string code)
        {
            if (networkManager != null && networkManager.runner != null)
            {
                RegisterRunnerCallbacks(networkManager.runner);
            }
            EnsureSingleAudioListener();
            SetLobbyState(true, code);
            RefreshPlayerListUI();
        }

        private void OnRoomJoinedHandler(string code)
        {
            if (networkManager != null && networkManager.runner != null)
            {
                RegisterRunnerCallbacks(networkManager.runner);
                if (!networkManager.runner.IsServer)
                {
                    try
                    {
                        var key = ReliableKey.FromInts(1338, 0, 0, 0);
                        networkManager.runner.SendReliableDataToServer(key, new byte[] { 1 });
                    }
                    catch { }
                }
            }
            EnsureSingleAudioListener();
            SetLobbyState(true, code);
            RefreshPlayerListUI();
        }

        private void HandleNetworkPlayerJoined(NetworkRunner r, PlayerRef p)
        {
            RegisterRunnerCallbacks(r);
            EnsureSingleAudioListener();
            RefreshPlayerListUI();

            if (r != null && r.IsServer && p != r.LocalPlayer)
            {
                try
                {
                    var key = ReliableKey.FromInts(1337, 0, 0, 0);
                    byte[] payload = new byte[] { (byte)lastSyncedMapIndex };
                    r.SendReliableDataToPlayer(p, key, payload);
                }
                catch { }
            }
        }

        private void HandleNetworkPlayerLeft(NetworkRunner r, PlayerRef p)
        {
            EnsureSingleAudioListener();
            RefreshPlayerListUI();
        }

        private void OnNetworkErrorHandler(string reason)
        {
            Debug.LogError($"[LobbyUIBridge] Network error: {reason}");
            SetLobbyState(false);
        }

        private void OnDisconnectedHandler()
        {
            SetLobbyState(false);
        }

        #endregion
    }
}