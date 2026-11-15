using System.Collections;
using System.Threading.Tasks;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Module điều khiển nút Sẵn Sàng (Client) và Bắt Đầu Trận (Host).
    /// Khắc phục triệt để lỗi gọi đè Runner và lỗi 3 giây chờ.
    /// Gắn trực tiếp lên Btn_Ready.
    /// </summary>
    public class LobbyMatchStartModule : MonoBehaviour
    {
        [Header("UI Controls")]
        [SerializeField] private Button btnAction;
        [SerializeField] private TextMeshProUGUI txtActionLabel;
        [SerializeField] private Image imgBackground;

        [Header("Scene Indices")]
        [SerializeField] private int sceneIndexMap1 = 2;
        [SerializeField] private int sceneIndexMap2 = 2;

        public bool IsClientReady { get; private set; } = false;
        private bool isHost = true;
        private bool isStarting = false;
        private Coroutine warningFeedbackCoroutine;

        public void RefreshMatchButtonState()
        {
            if (gameObject != null && gameObject.activeInHierarchy)
            {
                UpdateVisuals();
            }
        }

        private void Reset() => AutoBind();
        private void Awake() => AutoBind();

        private void AutoBind()
        {
            if (btnAction == null) btnAction = GetComponent<Button>();
            if (txtActionLabel == null) txtActionLabel = GetComponentInChildren<TextMeshProUGUI>();
            if (imgBackground == null && btnAction != null) imgBackground = btnAction.GetComponent<Image>();
        }

        private void OnEnable()
        {
            isStarting = false;
            if (btnAction != null)
            {
                btnAction.onClick.RemoveListener(HandleActionClicked);
                btnAction.onClick.AddListener(HandleActionClicked);
            }
            UpdateVisuals();
        }

        private void OnDisable()
        {
            if (btnAction != null) btnAction.onClick.RemoveListener(HandleActionClicked);
            StopAllCoroutines();
        }

        public void SetHostState(bool host)
        {
            isHost = host;
            IsClientReady = false;
            isStarting = false;
            if (gameObject != null && !gameObject.activeSelf) gameObject.SetActive(true);
            if (btnAction != null && !btnAction.gameObject.activeSelf) btnAction.gameObject.SetActive(true);
            UpdateVisuals();
        }

        private float pollTimer = 0f;

        private void Update()
        {
            if (isStarting) return;

            pollTimer += Time.deltaTime;
            if (pollTimer >= 0.3f)
            {
                pollTimer = 0f;

                var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
                if (net != null && net.runner != null && net.runner.IsRunning)
                {
                    if (net.runner.IsServer != isHost)
                    {
                        isHost = net.runner.IsServer;
                    }

                    // Nếu là Client: Luôn đồng bộ IsClientReady với Networked IsLobbyReady thực tế trên PlayerController
                    if (!isHost)
                    {
                        var localPlayer = net.runner.LocalPlayer;
                        var pcs = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
                        foreach (var pc in pcs)
                        {
                            if (pc != null && pc.Object != null && pc.Object.IsValid &&
                                (pc.Object.HasInputAuthority || (localPlayer != PlayerRef.None && pc.Object.InputAuthority == localPlayer)))
                            {
                                if (IsClientReady != (bool)pc.IsLobbyReady)
                                {
                                    IsClientReady = (bool)pc.IsLobbyReady;
                                }
                                break;
                            }
                        }
                    }
                }

                UpdateVisuals();
            }
        }

        public bool AreAllClientsReady()
        {
            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net == null || net.runner == null || !net.runner.IsRunning) return true;

            var activePlayers = new System.Collections.Generic.List<PlayerRef>(net.runner.ActivePlayers);
            PlayerRef localHost = net.runner.LocalPlayer;

            var lobby3DList = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            var pcList = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);

            foreach (var player in activePlayers)
            {
                if (player == localHost) continue; // Bỏ qua Host

                bool ready = false;
                if (lobby3DList != null)
                {
                    foreach (var lp in lobby3DList)
                    {
                        if (lp != null && lp.Object != null && lp.Object.IsValid && lp.Object.InputAuthority == player)
                        {
                            if (lp.IsReady)
                            {
                                ready = true;
                                break;
                            }
                        }
                    }
                }

                if (!ready && pcList != null)
                {
                    foreach (var pc in pcList)
                    {
                        if (pc != null && pc.Object != null && pc.Object.IsValid && pc.Object.InputAuthority == player)
                        {
                            if (pc.IsLobbyReady)
                            {
                                ready = true;
                                break;
                            }
                        }
                    }
                }

                if (!ready)
                {
                    return false; // Còn người chơi chưa bấm sẵn sàng
                }
            }

            return true;
        }

        public bool CheckAllPlayersPurchasedMap2(out string unownedPlayerName)
        {
            unownedPlayerName = string.Empty;

            // Kiểm tra Host trước
            if (!LobbyShopManager.IsMapPurchased(1))
            {
                unownedPlayerName = "BẠN";
                return false;
            }

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net == null || net.runner == null || !net.runner.IsRunning)
            {
                return true;
            }

            var activePlayers = new System.Collections.Generic.List<PlayerRef>(net.runner.ActivePlayers);
            PlayerRef localHost = net.runner.LocalPlayer;

            var lobby3DList = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            foreach (var player in activePlayers)
            {
                if (player == localHost) continue;

                bool purchased = false;
                string pName = $"Người chơi #{player.PlayerId}";

                if (lobby3DList != null)
                {
                    foreach (var lp in lobby3DList)
                    {
                        if (lp != null && lp.Object != null && lp.Object.IsValid && lp.Object.InputAuthority == player)
                        {
                            if (!string.IsNullOrEmpty(lp.PlayerName)) pName = lp.PlayerName;
                            if (lp.HasPurchasedMap2)
                            {
                                purchased = true;
                            }
                            break;
                        }
                    }
                }

                if (!purchased)
                {
                    unownedPlayerName = pName;
                    return false;
                }
            }

            return true;
        }

        public void ShowWarningFeedback(string message)
        {
            isStarting = false;
            if (warningFeedbackCoroutine != null) StopCoroutine(warningFeedbackCoroutine);
            warningFeedbackCoroutine = StartCoroutine(RoutineShowWarning(message));
        }

        private IEnumerator RoutineShowWarning(string message)
        {
            if (txtActionLabel != null)
            {
                txtActionLabel.text = message;
            }

            if (imgBackground != null)
            {
                imgBackground.color = new Color(0.9f, 0.15f, 0.15f, 1f); // Đỏ còi báo động khẩn cấp
            }

            yield return new WaitForSeconds(3.5f);

            warningFeedbackCoroutine = null;
            UpdateVisuals();
        }

        private void UpdateVisuals()
        {
            if (warningFeedbackCoroutine != null) return;

            if (btnAction != null && !btnAction.gameObject.activeSelf)
            {
                btnAction.gameObject.SetActive(true);
            }

            bool allClientsReady = isHost ? AreAllClientsReady() : true;

            var mapModule = FindAnyObjectByType<LobbyMapModule>();
            int selectedMap = mapModule != null ? mapModule.SelectedMapIndex : 0;
            bool isMap2 = selectedMap == 1;

            if (btnAction != null)
            {
                btnAction.interactable = !isStarting && (!isHost || allClientsReady);
            }

            if (txtActionLabel != null)
            {
                if (isStarting)
                {
                    txtActionLabel.text = "ĐANG TẢI TRẬN...";
                }
                else if (isHost)
                {
                    if (isMap2 && !LobbyShopManager.IsMapPurchased(1))
                    {
                        txtActionLabel.text = "MAP 2 ĐANG KHÓA (CHƯA MUA)";
                    }
                    else if (isMap2 && !CheckAllPlayersPurchasedMap2(out string _))
                    {
                        txtActionLabel.text = "CÓ NGƯỜI CHƯA MUA MAP 2";
                    }
                    else
                    {
                        txtActionLabel.text = allClientsReady ? "BẮT ĐẦU TRẬN" : "CHỜ NGƯỜI CHƠI SẴN SÀNG...";
                    }
                }
                else
                {
                    txtActionLabel.text = IsClientReady ? "HỦY SẴN SÀNG" : "SẴN SÀNG";
                }
            }

            if (imgBackground != null)
            {
                if (isStarting)
                {
                    imgBackground.color = new Color(0.35f, 0.35f, 0.35f, 1f);
                }
                else if (isHost)
                {
                    if (isMap2 && !LobbyShopManager.IsMapPurchased(1))
                    {
                        // Chưa mua Map 2 -> Đỏ đậm cảnh báo
                        imgBackground.color = new Color(0.55f, 0.15f, 0.15f, 0.95f);
                    }
                    else
                    {
                        // Chủ phòng: Đỏ rực chiến thuật nếu client đã sẵn sàng, đỏ thẫm/tối nếu đang chờ
                        imgBackground.color = allClientsReady
                            ? new Color(0.84f, 0.19f, 0.19f, 1f)     // #D63031 Tactical Crimson
                            : new Color(0.45f, 0.18f, 0.18f, 0.9f);  // Muted Dark Red
                    }
                }
                else
                {
                    // Client vào phòng cùng phong cách:
                    imgBackground.color = IsClientReady
                        ? new Color(0.84f, 0.19f, 0.19f, 1f)     // #D63031 Đỏ để Hủy sẵn sàng
                        : new Color(0.06f, 0.73f, 0.69f, 1f);    // #0FB9B1 Xanh Teal nổi bật để Sẵn sàng
                }
            }
        }

        private void HandleActionClicked()
        {
            if (isStarting) return;

            if (isHost)
            {
                StartGameAsHost();
            }
            else
            {
                ToggleClientReady();
            }
        }

        private void ToggleClientReady()
        {
            IsClientReady = !IsClientReady;
            UpdateVisuals();
            Debug.Log($"<color=#00FF88>[MatchStart] Client đổi trạng thái Sẵn Sàng: {IsClientReady}</color>");

            StopCoroutine("RoutineSyncReadyToNetwork");
            StartCoroutine(RoutineSyncReadyToNetwork(IsClientReady));
        }

        private IEnumerator RoutineSyncReadyToNetwork(bool targetReady)
        {
            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            PlayerRef localPlayer = (net != null && net.runner != null && net.runner.IsRunning) ? net.runner.LocalPlayer : PlayerRef.None;

            bool synced = false;
            float timeout = 4f;
            float elapsed = 0f;

            while (!synced && elapsed < timeout)
            {
                var activeLobbyPlayers = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
                if (activeLobbyPlayers != null)
                {
                    foreach (var lp in activeLobbyPlayers)
                    {
                        if (lp != null && lp.Object != null && lp.Object.IsValid && (lp.Object.HasInputAuthority || (localPlayer != PlayerRef.None && lp.Object.InputAuthority == localPlayer)))
                        {
                            lp.RpcSetReady(targetReady);
                            synced = true;
                            break;
                        }
                    }
                }

                var localPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
                if (localPlayers != null)
                {
                    foreach (var pc in localPlayers)
                    {
                        if (pc != null && pc.Object != null && pc.Object.IsValid && (pc.Object.HasInputAuthority || (localPlayer != PlayerRef.None && pc.Object.InputAuthority == localPlayer)))
                        {
                            pc.RPC_SetLobbyReady(targetReady);
                            synced = true;
                            break;
                        }
                    }
                }

                if (synced) break;

                elapsed += 0.2f;
                yield return new WaitForSeconds(0.2f);
            }

            var roster = FindAnyObjectByType<LobbyPlayerRosterModule>();
            if (roster != null) roster.RefreshRoster();
        }

        public async void StartGameAsHost()
        {
            Debug.Log("<color=#00FF88>[MatchStart] Host bấm BẮT ĐẦU TRẬN!</color>");

            // Kiểm tra quyền sở hữu bản đồ nếu chọn Map 2: Khu Rừng
            var mapModule = FindAnyObjectByType<LobbyMapModule>();
            int selectedMap = mapModule != null ? mapModule.SelectedMapIndex : 0;

            if (selectedMap == 1) // Map 2: Khu Rừng
            {
                if (!LobbyShopManager.IsMapPurchased(1))
                {
                    Debug.LogWarning("<color=#FF4444>[MatchStart] Host chưa mua Map 2 (Khu Rừng)!</color>");
                    ShowWarningFeedback("BẠN CHƯA MUA MAP 2 (KHU RỪNG)!");
                    return;
                }

                if (!CheckAllPlayersPurchasedMap2(out string unownedPlayerName))
                {
                    Debug.LogWarning($"<color=#FF4444>[MatchStart] Người chơi {unownedPlayerName} chưa mua Map 2!</color>");
                    ShowWarningFeedback($"CHƯA MUA MAP 2: {unownedPlayerName.ToUpper()}");
                    return;
                }
            }

            if (!AreAllClientsReady())
            {
                Debug.LogWarning("<color=#FFD700>[MatchStart] Không thể bắt đầu trận: Vẫn còn người chơi chưa sẵn sàng!</color>");
                UpdateVisuals();
                return;
            }

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net == null)
            {
                Debug.LogError("[MatchStart] Không tìm thấy NetWorkManager!");
                return;
            }

            isStarting = true;
            UpdateVisuals();

            // Chờ Runner hoàn tất trạng thái IsRunning nếu đang trong tiến trình kết nối
            float waited = 0f;
            while ((net.runner == null || !net.runner.IsRunning) && waited < 5.0f)
            {
                await Task.Delay(100);
                waited += 0.1f;
            }

            if (net.runner == null || !net.runner.IsRunning)
            {
                Debug.LogError("[MatchStart] Không thể bắt đầu trận: Máy chủ mạng chưa sẵn sàng!");
                isStarting = false;
                UpdateVisuals();
                return;
            }

            if (!net.runner.IsServer)
            {
                Debug.LogWarning("[MatchStart] Chỉ Host mới có quyền chuyển Scene!");
                isStarting = false;
                UpdateVisuals();
                return;
            }

            // Tự động gán Role cho các người chơi
            if (!RoleAssigner.AutoAssignRoles(net.runner))
            {
                isStarting = false;
                UpdateVisuals();
                return;
            }

            // Xác định Scene gameplay cần load từ MapDatabase
            if (mapModule != null) selectedMap = mapModule.SelectedMapIndex;
            var mapInfo = MapDatabase.GetMap(selectedMap);

            int targetSceneIndex = -1;
            if (mapInfo != null && !string.IsNullOrEmpty(mapInfo.ScenePath))
            {
                targetSceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(mapInfo.ScenePath);
            }

            // Fallback nếu không tìm thấy qua ScenePath
            if (targetSceneIndex < 0)
            {
                targetSceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Dat 1/V3/Map_bio_1_V3.unity");
            }

            if (targetSceneIndex < 0)
            {
                targetSceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Trieu/V3/Map_bio_1_V3.unity");
            }

            if (targetSceneIndex < 0)
            {
                targetSceneIndex = (selectedMap == 1) ? sceneIndexMap2 : sceneIndexMap1;
            }

            if (targetSceneIndex < 0)
            {
                int sceneCount = UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings;
                for (int i = 0; i < sceneCount; i++)
                {
                    string path = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(i);
                    if (path.Contains("Map_bio_1_V3") || path.Contains("Map_bio"))
                    {
                        targetSceneIndex = i;
                        break;
                    }
                }
                if (targetSceneIndex < 0) targetSceneIndex = 1;
            }

            Debug.Log($"<color=#00FF88>[MatchStart] Bắt đầu tải Scene Gameplay Index: {targetSceneIndex} (Path: {mapInfo?.ScenePath})</color>");
            await net.runner.LoadScene(SceneRef.FromIndex(targetSceneIndex));
        }
    }
}
