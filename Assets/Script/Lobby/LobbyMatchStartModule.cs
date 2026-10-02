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

        [Header("Scene Indices")]
        [SerializeField] private int sceneIndexMap1 = 2;
        [SerializeField] private int sceneIndexMap2 = 2;

        public bool IsClientReady { get; private set; } = false;
        private bool isHost = true;
        private bool isStarting = false;

        private void Reset() => AutoBind();
        private void Awake() => AutoBind();

        private void AutoBind()
        {
            if (btnAction == null) btnAction = GetComponent<Button>();
            if (txtActionLabel == null) txtActionLabel = GetComponentInChildren<TextMeshProUGUI>();
        }

        private void OnEnable()
        {
            if (btnAction != null) btnAction.onClick.AddListener(HandleActionClicked);
            UpdateVisuals();
        }

        private void OnDisable()
        {
            if (btnAction != null) btnAction.onClick.RemoveListener(HandleActionClicked);
        }

        public void SetHostState(bool host)
        {
            isHost = host;
            IsClientReady = false;
            isStarting = false;
            UpdateVisuals();
        }

        private float pollTimer = 0f;

        private void Update()
        {
            if (isHost && !isStarting)
            {
                pollTimer += Time.deltaTime;
                if (pollTimer >= 0.3f)
                {
                    pollTimer = 0f;
                    UpdateVisuals();
                }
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
                        if (lp != null && lp.Object != null && lp.Object.InputAuthority == player)
                        {
                            if (lp.IsReady) ready = true;
                            break;
                        }
                    }
                }

                if (!ready && pcList != null)
                {
                    foreach (var pc in pcList)
                    {
                        if (pc != null && pc.Object != null && pc.Object.InputAuthority == player)
                        {
                            if (pc.IsLobbyReady) ready = true;
                            break;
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

        private void UpdateVisuals()
        {
            bool allClientsReady = isHost ? AreAllClientsReady() : true;

            if (btnAction != null)
            {
                btnAction.interactable = !isStarting && (!isHost || allClientsReady);
            }

            if (txtActionLabel == null) return;

            if (isStarting)
            {
                txtActionLabel.text = "ĐANG TẢI TRẬN...";
            }
            else if (isHost)
            {
                txtActionLabel.text = allClientsReady ? "BẮT ĐẦU TRẬN" : "CHỜ NGƯỜI CHƠI SẴN SÀNG...";
            }
            else
            {
                txtActionLabel.text = IsClientReady ? "HỦY SẴN SÀNG" : "SẴN SÀNG";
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

            // Đồng bộ trạng thái IsReady qua mạng tới Host và các người chơi khác
            var activeLobbyPlayers = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            if (activeLobbyPlayers != null)
            {
                foreach (var lp in activeLobbyPlayers)
                {
                    if (lp != null && lp.Object != null && lp.Object.HasInputAuthority)
                    {
                        lp.RpcSetReady(IsClientReady);
                        break;
                    }
                }
            }

            var localPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            if (localPlayers != null)
            {
                foreach (var pc in localPlayers)
                {
                    if (pc != null && pc.Object != null && pc.Object.HasInputAuthority)
                    {
                        pc.RPC_SetLobbyReady(IsClientReady);
                        break;
                    }
                }
            }

            var roster = FindAnyObjectByType<LobbyPlayerRosterModule>();
            if (roster != null) roster.RefreshRoster();
        }

        public async void StartGameAsHost()
        {
            Debug.Log("<color=#00FF88>[MatchStart] Host bấm BẮT ĐẦU TRẬN!</color>");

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
            RoleAssigner.AutoAssignRoles(net.runner);

            // Xác định Scene gameplay cần load từ MapDatabase
            var mapModule = FindAnyObjectByType<LobbyMapModule>();
            int selectedMap = mapModule != null ? mapModule.SelectedMapIndex : 0;
            var mapInfo = MapDatabase.GetMap(selectedMap);

            int targetSceneIndex = -1;
            if (mapInfo != null && !string.IsNullOrEmpty(mapInfo.ScenePath))
            {
                targetSceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(mapInfo.ScenePath);
            }

            // Fallback nếu không tìm thấy qua ScenePath
            if (targetSceneIndex < 0)
            {
                targetSceneIndex = (selectedMap == 1) ? sceneIndexMap2 : sceneIndexMap1;
            }

            // Fallback an toàn cho Dat 1/V2 (Index 2 là Map_bio_1)
            if (targetSceneIndex < 0)
            {
                targetSceneIndex = 2;
            }

            Debug.Log($"<color=#00FF88>[MatchStart] Bắt đầu tải Scene Gameplay Index: {targetSceneIndex} (Path: {mapInfo?.ScenePath})</color>");
            await net.runner.LoadScene(SceneRef.FromIndex(targetSceneIndex));
        }
    }
}
