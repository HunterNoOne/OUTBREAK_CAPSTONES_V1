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
        [SerializeField] private int sceneIndexMap1 = 1;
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

        private void UpdateVisuals()
        {
            if (btnAction != null) btnAction.interactable = !isStarting;

            if (txtActionLabel == null) return;

            if (isStarting)
            {
                txtActionLabel.text = "ĐANG TẢI TRẬN...";
            }
            else if (isHost)
            {
                txtActionLabel.text = "BẮT ĐẦU TRẬN";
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

            // Xác định Scene gameplay cần load
            var mapModule = FindAnyObjectByType<LobbyMapModule>();
            int selectedMap = mapModule != null ? mapModule.SelectedMapIndex : 0;
            int targetSceneIndex = (selectedMap == 1) ? sceneIndexMap2 : sceneIndexMap1;

            Debug.Log($"<color=#00FF88>[MatchStart] Bắt đầu tải Scene Gameplay Index: {targetSceneIndex}</color>");
            await net.runner.LoadScene(SceneRef.FromIndex(targetSceneIndex));
        }
    }
}
