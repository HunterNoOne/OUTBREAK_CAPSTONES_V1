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

        #region Room Code & Copy

        public void SetRoomCode(string code)
        {
            currentRoomCode = code;
            UpdateRoomCodeDisplay();
        }

        private void UpdateRoomCodeDisplay()
        {
            if (txtRoomCode != null)
            {
                txtRoomCode.text = $"MÃ PHÒNG: {currentRoomCode}";
            }
        }

        #endregion

        #region Host Privileges & Map Selection (Bi-directional Synchronization)

        public bool IsHost
        {
            get
            {
                if (networkManager == null || networkManager.runner == null || !networkManager.runner.IsRunning)
                    return true;

                return networkManager.runner.IsServer;
            }
        }

        private void UpdateHostPrivileges()
        {
            bool host = IsHost;

            // Khóa tương tác nếu là Client, chỉ Host mới có quyền click đổi Map
            if (btnMapResearchLab != null)
            {
                btnMapResearchLab.interactable = host;
                btnMapResearchLab.transition = Selectable.Transition.None;
            }

            if (btnMapSchool != null)
            {
                btnMapSchool.interactable = host;
                btnMapSchool.transition = Selectable.Transition.None;
            }

            // Nút Ready / Start:
            // Host: "BẮT ĐẦU TRẬN"
            // Client: "SẴN SÀNG" hoặc "HỦY SẴN SÀNG"
            if (txtReady != null)
            {
                if (host)
                {
                    txtReady.text = "BẮT ĐẦU TRẬN";
                }
                else
                {
                    txtReady.text = isClientReady ? "ĐÃ SẴN SÀNG" : "SẴN SÀNG";
                }
            }
        }

        private void OnSelectMap0()
        {
            if (!IsHost) return;
            SetSelectedMap(0);
        }

        private void OnSelectMap1()
        {
            if (!IsHost) return;
            SetSelectedMap(1);
        }

        public void SelectMap(int mapIndex)
        {
            SetSelectedMap(mapIndex);
        }

        /// <summary>
        /// Cập nhật hiển thị visual chọn map trên toàn bộ các máy trong phòng.
        /// Chuyển viền sáng và badge "ĐÃ CHỌN" sang đúng thẻ map, đồng thời khóa tương tác phía Client.
        /// </summary>
        public void UpdateMapSelectionVisual(int selectedIndex)
        {
            SetSelectedMap(selectedIndex);
        }

        public void ApplyMapSelectionVisual(int mapIndex)
        {
            SetSelectedMap(mapIndex);
        }

        /// <summary>
        /// Đồng bộ và hiển thị chính xác bản đồ được chọn giữa Map 1 (0) và Map 2 (1).
        /// Hỗ trợ chuyển đổi qua lại vô hạn lần hai chiều mà không bị dính đơ.
        /// </summary>
        public void SetSelectedMap(int mapIndex)
        {
            lastSyncedMapIndex = mapIndex;

            EnsureMapCardStructure(btnMapResearchLab, "KHUYÊN DÙNG");
            EnsureMapCardStructure(btnMapSchool, "THỬ THÁCH");

            // Chuyển viền sáng Selection_Outline và badge "ĐÃ CHỌN" sang đúng thẻ map
            ApplyMapCardState(btnMapResearchLab, isSelected: mapIndex == 0, defaultBadgeText: "KHUYÊN DÙNG");
            ApplyMapCardState(btnMapSchool, isSelected: mapIndex == 1, defaultBadgeText: "THỬ THÁCH");

            if (mapSelectionUI != null)
            {
                mapSelectionUI.SelectedMapIndex = mapIndex;
            }

            if (mapToggle != null)
            {
                mapToggle.SetMapIndexVisualOnly(mapIndex);
            }

            // Đảm bảo phía Client vẫn giữ nguyên trạng thái khóa tương tác (interactable = false)
            // để Client không tự bấm phá chọn map của Host
            bool host = IsHost;
            if (btnMapResearchLab != null)
            {
                btnMapResearchLab.interactable = host;
            }
            if (btnMapSchool != null)
            {
                btnMapSchool.interactable = host;
            }

            if (host)
            {
                Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Host đã chọn Bản đồ {mapIndex + 1} (SelectedMapIndex = {mapIndex})</color>");
                BroadcastMapSelection(mapIndex);
            }
            else
            {
                Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Client đã đồng bộ hiển thị Bản đồ {mapIndex + 1} từ Host</color>");
            }
        }

        private void BroadcastMapSelection(int mapIndex)
        {
            NetworkRunner runner = (networkManager != null && networkManager.runner != null && networkManager.runner.IsRunning)
                ? networkManager.runner
                : registeredRunner;

            if (runner != null && runner.IsRunning && runner.IsServer)
            {
                var key = ReliableKey.FromInts(1337, 0, 0, 0);
                byte[] payload = new byte[] { (byte)mapIndex };
                foreach (var p in runner.ActivePlayers)
                {
                    if (p != runner.LocalPlayer)
                    {
                        try
                        {
                            runner.SendReliableDataToPlayer(p, key, payload);
                            Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Host đã phát sóng map {mapIndex + 1} tới Player {p.PlayerId} qua Photon ReliableData.</color>");
                        }
                        catch (Exception ex)
                        {
                            Debug.LogWarning($"[LobbyUIBridge] SendReliableDataToPlayer lỗi: {ex.Message}");
                        }
                    }
                }
            }

            var activeLobbyPlayers = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            if (activeLobbyPlayers != null)
            {
                foreach (var lp in activeLobbyPlayers)
                {
                    if (lp.Object != null && lp.Object.HasStateAuthority)
                    {
                        lp.SelectedMapIndex = mapIndex;
                        lp.RpcSyncSelectedMap(mapIndex);
                        break;
                    }
                }
            }
        }

        private void SyncMapSelectionFromHost()
        {
            if (IsHost) return;

            // Luôn đảm bảo Client bị khóa tương tác
            if (btnMapResearchLab != null && btnMapResearchLab.interactable)
                btnMapResearchLab.interactable = false;

            if (btnMapSchool != null && btnMapSchool.interactable)
                btnMapSchool.interactable = false;

            var hostPlayer = LobbyPlayer3D.GetHostPlayer();
            if (hostPlayer != null && hostPlayer.SelectedMapIndex != lastSyncedMapIndex)
            {
                UpdateMapSelectionVisual(hostPlayer.SelectedMapIndex);
            }
            else if (mapSelectionUI != null && mapSelectionUI.SelectedMapIndex != lastSyncedMapIndex)
            {
                UpdateMapSelectionVisual(mapSelectionUI.SelectedMapIndex);
            }
        }

        #endregion

        #region Ready & Start Game Logic

        private void OnReadyOrStartClicked()
        {
            if (IsHost)
            {
                StartGameAsHost();
            }
            else
            {
                ToggleClientReady();
            }
        }

        public void StartGameAsHostDirect()
        {
            StartGameAsHost();
        }

        private void StartGameAsHost()
        {
            Debug.Log("<color=#00FF88>[LobbyUIBridge] Host nhấn BẮT ĐẦU TRẬN!</color>");

            // [TẠM TẮT ĐỂ TEST - MỞ LẠI KHI CẦN] Quy tắc tối thiểu 4 người chơi
            /*
            int activeCount = GetActivePlayerCount();
            if (activeCount < 4)
            {
                Debug.LogWarning($"[LobbyUIBridge] Không thể bắt đầu: Phòng mới có {activeCount}/4 người chơi!");
                ShowToast("Cần tối thiểu 4 người chơi để bắt đầu trận đấu!");
                if (btnReady != null) btnReady.interactable = true;
                UpdateReadyButtonVisuals();
                return;
            }
            */

            // Kiểm tra toàn bộ người chơi khác đã Sẵn sàng chưa
            if (!CheckAllClientsReady())
            {
                Debug.LogWarning("[LobbyUIBridge] Không thể bắt đầu: Vẫn còn người chơi chưa Sẵn sàng!");
                ShowToast("Vẫn còn người chơi đang chuẩn bị!");
                if (btnReady != null) btnReady.interactable = true;
                UpdateReadyButtonVisuals();
                return;
            }

            if (btnReady != null)
                btnReady.interactable = false;

            if (txtReady != null)
                txtReady.text = "ĐANG TẢI TRẬN...";

            if (networkManager == null)
            {
                networkManager = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            }

            // Trường hợp 1: Phòng đã chạy sẵn -> Load Scene ngay
            if (networkManager != null && networkManager.runner != null && networkManager.runner.IsRunning)
            {
                ExecuteHostSceneLoad();
                return;
            }

            // Trường hợp 2: Chưa vào phòng -> Tự động khởi tạo Host với mã phòng rồi load Scene
            string codeToUse = !string.IsNullOrEmpty(currentRoomCode) ? currentRoomCode : "OUT-" + UnityEngine.Random.Range(1000, 9999);
            currentRoomCode = codeToUse;

            Action<string> onCreatedHandler = null;
            onCreatedHandler = (code) =>
            {
                if (networkManager != null) networkManager.OnRoomCreated -= onCreatedHandler;
                ExecuteHostSceneLoad();
            };

            Action<string> onFailedHandler = null;
            onFailedHandler = (err) =>
            {
                if (networkManager != null) networkManager.OnHostFailed -= onFailedHandler;
                Debug.LogError($"[LobbyUIBridge] Khởi tạo Host thất bại: {err}");
                if (btnReady != null) btnReady.interactable = true;
                if (txtReady != null) txtReady.text = "BẮT ĐẦU TRẬN";
            };

            if (networkManager != null)
            {
                networkManager.OnRoomCreated += onCreatedHandler;
                networkManager.OnHostFailed += onFailedHandler;
                networkManager.StartHostWithCode(codeToUse);
            }
            else
            {
                ExecuteHostSceneLoad();
            }
        }

        private async void ExecuteHostSceneLoad()
        {
            if (networkManager == null)
            {
                networkManager = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            }

            // Chờ tối đa 3 giây (poll mỗi 100ms) để Runner hoàn tất kích hoạt IsRunning
            float waitTime = 0f;
            while ((networkManager == null || networkManager.runner == null || !networkManager.runner.IsRunning) && waitTime < 3.0f)
            {
                await System.Threading.Tasks.Task.Delay(100);
                waitTime += 0.1f;
            }

            if (networkManager == null || networkManager.runner == null || !networkManager.runner.IsRunning)
            {
                Debug.LogError("[LobbyUIBridge] Runner không khả dụng sau 3 giây chờ!");
                if (btnReady != null) btnReady.interactable = true;
                if (txtReady != null) txtReady.text = "BẮT ĐẦU TRẬN";
                return;
            }

            if (!networkManager.runner.IsServer)
            {
                Debug.LogWarning("[LobbyUIBridge] Chỉ Server/Host mới có quyền chuyển Scene!");
                if (btnReady != null) btnReady.interactable = true;
                if (txtReady != null) txtReady.text = "BẮT ĐẦU TRẬN";
                return;
            }

            RoleAssigner.AutoAssignRoles(networkManager.runner);

            int sceneIndex = ResolveGameplaySceneIndex();
            if (sceneIndex == -1)
            {
                Debug.LogError("[LobbyUIBridge] Không tìm thấy scene gameplay hợp lệ trong Build Settings!");
                if (btnReady != null) btnReady.interactable = true;
                if (txtReady != null) txtReady.text = "BẮT ĐẦU TRẬN";
                return;
            }

            string scenePath = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(sceneIndex);
            Debug.Log($"<color=#00FFA3>[LobbyUIBridge] Tải màn chơi {scenePath} (Index={sceneIndex})...</color>");
            networkManager.runner.LoadScene(SceneRef.FromIndex(sceneIndex));
        }

        private int ResolveGameplaySceneIndex()
        {
            string scenePath = mapSelectionUI != null && mapSelectionUI.CurrentMap != null
                ? mapSelectionUI.CurrentMap.ScenePath
                : MapDatabase.GetMap(0).ScenePath;

            int sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(scenePath);
            if (sceneIndex != -1) return sceneIndex;

            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Dat/Map bio 1.unity");
            if (sceneIndex != -1) return sceneIndex;

            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Dat/Map1_MedicalFacility.unity");
            if (sceneIndex != -1) return sceneIndex;

            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Trieu/Map1_MedicalFacility.unity");
            if (sceneIndex != -1) return sceneIndex;

            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Map1_MedicalFacility.unity");
            if (sceneIndex != -1) return sceneIndex;

            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Trieu/Map2_BioResearch.unity");
            if (sceneIndex != -1) return sceneIndex;

            int sceneCount = UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings;
            for (int i = 0; i < sceneCount; i++)
            {
                string path = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(i);
                if (path.Contains("Map1") || path.Contains("Medical") || path.Contains("GameScene") || path.Contains("BioResearch"))
                {
                    return i;
                }
            }

            return -1;
        }

        private void ToggleClientReady()
        {
            isClientReady = !isClientReady;
            Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Trạng thái Client Ready: {isClientReady}</color>");

            // Đồng bộ sang Fusion Networked Object nếu có
            var activeLobbyPlayers = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            if (activeLobbyPlayers != null)
            {
                foreach (var lp in activeLobbyPlayers)
                {
                    if (lp.Object != null && lp.Object.HasInputAuthority)
                    {
                        lp.IsReady = isClientReady;
                        break;
                    }
                }
            }

            RefreshPlayerListUI();
        }

        private int GetActivePlayerCount()
        {
            if (networkManager != null && networkManager.runner != null && networkManager.runner.IsRunning)
            {
                return new List<PlayerRef>(networkManager.runner.ActivePlayers).Count;
            }
            return 1;
        }

        private bool CheckAllClientsReady()
        {
            if (networkManager == null || networkManager.runner == null || !networkManager.runner.IsRunning) return true;

            var activeLobbyPlayers = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            if (activeLobbyPlayers == null || activeLobbyPlayers.Length == 0) return true;

            foreach (var lp in activeLobbyPlayers)
            {
                if (lp != null && lp.Object != null)
                {
                    bool isHost = lp.Object.HasStateAuthority || (networkManager.runner.IsServer && lp.Object.InputAuthority == networkManager.runner.LocalPlayer);
                    if (!isHost && !lp.IsReady)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        public void UpdateReadyButtonVisuals()
        {
            UpdateHostPrivileges();
        }

        #endregion


        #region Setup Helper for Editor

        public void SetupReferences(
            GameObject menuModal,
            GameObject room,
            Button createRoomBtn,
            TMP_InputField roomCodeInput,
            Button joinRoomBtn,
            TextMeshProUGUI menuStatusTxt,
            Button testDirectBtn,
            Button exitRoomBtn,
            TextMeshProUGUI roomCodeText,
            Button copyBtn,
            Button readyBtn,
            TextMeshProUGUI readyTxt,
            Button map1Btn,
            Button map2Btn,
            LobbyMapSelectionToggle toggle,
            Button settingsBtn,
            List<PlayerSlotUI> slots,
            GameObject roomActionsPanel = null,
            Button createRoomActionBtn = null,
            TMP_InputField joinCodeInput = null,
            Button joinRoomActionBtn = null,
            GameObject roomCodeArea = null,
            LobbySettingsModal settings = null)
        {
            panelMenuModal = menuModal;
            panelRoom = room;

            btnCreateRoom = createRoomBtn;
            inputRoomCode = roomCodeInput;
            btnJoinRoom = joinRoomBtn;
            txtMenuStatus = menuStatusTxt;

            btnExitRoom = exitRoomBtn;
            txtRoomCode = roomCodeText;
            btnCopyRoomCode = copyBtn;
            btnReady = readyBtn;
            txtReady = readyTxt;
            btnMapResearchLab = map1Btn;
            btnMapSchool = map2Btn;
            mapToggle = toggle;
            btnSettings = settingsBtn;
            if (settings != null) settingsModal = settings;
            playerSlots = slots;

            panelRoomActions = roomActionsPanel;
            btnCreateRoomAction = createRoomActionBtn;
            inputJoinCode = joinCodeInput;
            btnJoinRoomAction = joinRoomActionBtn;
            areaRoomCode = roomCodeArea;

            ResolveReferences();
        }

        #endregion

        private string GenerateRandomCode(int length)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            char[] stringChars = new char[length];
            for (int i = 0; i < length; i++)
            {
                stringChars[i] = chars[UnityEngine.Random.Range(0, chars.Length)];
            }
            return new string(stringChars);
        }
    }
}