using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public class LobbyMatchStartModule : MonoBehaviour
    {
        private static readonly Color ColorStarting = new Color(0.35f, 0.35f, 0.35f, 1f);
        private static readonly Color ColorMapLocked = new Color(0.55f, 0.15f, 0.15f, 0.95f);
        private static readonly Color ColorHostReady = new Color(0.84f, 0.19f, 0.19f, 1f);
        private static readonly Color ColorHostWaiting = new Color(0.45f, 0.18f, 0.18f, 0.9f);
        private static readonly Color ColorClientReady = new Color(0.84f, 0.19f, 0.19f, 1f);
        private static readonly Color ColorClientNotReady = new Color(0.06f, 0.73f, 0.69f, 1f);
        private static readonly Color ColorWarning = new Color(0.9f, 0.15f, 0.15f, 1f);

        private static readonly string[] FallbackMapScenePaths =
        {
            "Assets/Scenes/Dat 1/V3/Map_bio_1_V3.unity",
            "Assets/Scenes/Trieu/V3/Map_bio_1_V3.unity"
        };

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
        private float _nextPollTime = 0f;
        private LobbyMapModule _cachedMapModule;
        private readonly List<PlayerRef> _activePlayersBuffer = new List<PlayerRef>(8);
        private Coroutine warningFeedbackCoroutine;
        private Coroutine syncReadyCoroutine;

        private void Reset() => AutoBind();
        private void Awake() => AutoBind();

        private void OnEnable()
        {
            isStarting = false;
            if (btnAction != null)
            {
                btnAction.onClick.RemoveListener(HandleActionClicked);
                btnAction.onClick.AddListener(HandleActionClicked);
            }
            LobbyShopManager.OnMapPurchased -= HandleMapPurchased;
            LobbyShopManager.OnMapPurchased += HandleMapPurchased;
            UpdateVisuals();
        }

        private void OnDisable()
        {
            if (btnAction != null) btnAction.onClick.RemoveListener(HandleActionClicked);
            LobbyShopManager.OnMapPurchased -= HandleMapPurchased;
            StopAllCoroutines();
            warningFeedbackCoroutine = null;
            syncReadyCoroutine = null;
        }

        private void Update()
        {
            if (isStarting) return;

            if (Time.unscaledTime < _nextPollTime) return;
            _nextPollTime = Time.unscaledTime + 0.3f;

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null && net.runner != null && net.runner.IsRunning)
            {
                isHost = net.runner.IsServer;
                if (!isHost) SyncClientReadyFromNetwork(net.runner.LocalPlayer);
            }

            UpdateVisuals();
        }

        public void RefreshMatchButtonState()
        {
            if (gameObject != null && gameObject.activeInHierarchy)
            {
                UpdateVisuals();
            }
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

        public bool AreAllClientsReady()
        {
            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net == null || net.runner == null || !net.runner.IsRunning) return true;

            _activePlayersBuffer.Clear();
            _activePlayersBuffer.AddRange(net.runner.ActivePlayers);
            var activePlayers = _activePlayersBuffer;
            PlayerRef localHost = net.runner.LocalPlayer;
            var lobby3DList = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            var pcList = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);

            foreach (var player in activePlayers)
            {
                if (player == localHost) continue;
                if (!IsPlayerReady(player, lobby3DList, pcList)) return false;
            }

            return true;
        }

        public bool CheckAllPlayersPurchasedMap2(out string unownedPlayerName)
        {
            unownedPlayerName = string.Empty;
            if (!LobbyShopManager.IsMapPurchased(1))
            {
                unownedPlayerName = "YOU";
                return false;
            }
            return true;
        }

        public void ShowWarningFeedback(string message)
        {
            isStarting = false;
            if (warningFeedbackCoroutine != null) StopCoroutine(warningFeedbackCoroutine);
            warningFeedbackCoroutine = StartCoroutine(RoutineShowWarning(message));
        }

        public async void StartGameAsHost()
        {
            Debug.Log("<color=#00FF88>[MatchStart] Host press START MATCH! </color>");

            var mapModule = FindAnyObjectByType<LobbyMapModule>();
            int selectedMap = mapModule != null ? mapModule.SelectedMapIndex : 0;

            if (selectedMap == 1 && !LobbyShopManager.IsMapPurchased(1))
            {
                Debug.LogWarning("<color=#FF4444>[MatchStart] Host haven't buy that map 2 yet!</color>");
                ShowWarningFeedback("YOU HAVEN'T BUY MAP 2 (THE FOREST) YET!");
                return;
            }

            if (!AreAllClientsReady())
            {
                Debug.LogWarning("<color=#FFD700>[MatchStart] Cannot start the match: Some players are not yet ready!</color>");
                UpdateVisuals();
                return;
            }

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net == null)
            {
                Debug.LogError("[MatchStart] NetWorkManager Not Found!");
                return;
            }

            isStarting = true;
            UpdateVisuals();

            float waited = 0f;
            while ((net.runner == null || !net.runner.IsRunning) && waited < 5.0f)
            {
                await Task.Delay(100);
                waited += 0.1f;
            }

            if (net.runner == null || !net.runner.IsRunning)
            {
                Debug.LogError("[MatchStart] Cannot start the match: Network server is not ready!");
                ResetStartingState();
                return;
            }

            if (!net.runner.IsServer)
            {
                Debug.LogWarning("[MatchStart] Only Host can change Scene");
                ResetStartingState();
                return;
            }

            if (!RoleAssigner.AutoAssignRoles(net.runner))
            {
                ResetStartingState();
                return;
            }

            SnapshotSelectedCharacters();

            if (mapModule != null) selectedMap = mapModule.SelectedMapIndex;
            var mapInfo = MapDatabase.GetMap(selectedMap);
            int targetSceneIndex = ResolveTargetSceneIndex(selectedMap, mapInfo?.ScenePath);

            Debug.Log($"<color=#00FF88>[MatchStart] Starting Opening Scene Gameplay Index: {targetSceneIndex} (Path: {mapInfo?.ScenePath})</color>");
            await net.runner.LoadScene(SceneRef.FromIndex(targetSceneIndex));
        }

        private static void SnapshotSelectedCharacters()
        {
            var lobbyPlayers = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            foreach (var lp in lobbyPlayers)
            {
                if (lp == null || lp.Object == null || !lp.Object.IsValid) continue;
                string charId = lp.SelectedCharacterId.ToString();
                if (!string.IsNullOrWhiteSpace(charId))
                {
                    OUTBREAK.Game.PlayerCharacterRegistry.SetCharacter(lp.Object.InputAuthority, charId);
                }
            }

            var playerControllers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var pc in playerControllers)
            {
                if (pc == null || pc.Object == null || !pc.Object.IsValid) continue;
                string charId = pc.SelectedCharacterId.ToString();
                if (!string.IsNullOrWhiteSpace(charId))
                {
                    OUTBREAK.Game.PlayerCharacterRegistry.SetCharacter(pc.Object.InputAuthority, charId);
                }
            }
        }

        private void AutoBind()
        {
            if (btnAction == null) btnAction = GetComponent<Button>();
            if (txtActionLabel == null) txtActionLabel = GetComponentInChildren<TextMeshProUGUI>();
            if (imgBackground == null && btnAction != null) imgBackground = btnAction.GetComponent<Image>();
        }

        private void HandleMapPurchased(int mapIdx) => UpdateVisuals();

        private void ResetStartingState()
        {
            isStarting = false;
            UpdateVisuals();
        }

        private void SyncClientReadyFromNetwork(PlayerRef localPlayer)
        {
            var pcs = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var pc in pcs)
            {
                if (pc != null && IsOwnedByLocalPlayer(pc.Object, localPlayer))
                {
                    IsClientReady = (bool)pc.IsLobbyReady;
                    break;
                }
            }
        }

        private static bool IsOwnedByLocalPlayer(NetworkObject obj, PlayerRef localPlayer)
        {
            return obj != null && obj.IsValid
                   && (obj.HasInputAuthority || (localPlayer != PlayerRef.None && obj.InputAuthority == localPlayer));
        }

        private static bool IsPlayerReady(PlayerRef player, LobbyPlayer3D[] lobby3DList, PlayerController[] pcList)
        {
            if (lobby3DList != null)
            {
                foreach (var lp in lobby3DList)
                {
                    if (lp != null && lp.Object != null && lp.Object.IsValid && lp.Object.InputAuthority == player && lp.IsReady)
                        return true;
                }
            }

            if (pcList != null)
            {
                foreach (var pc in pcList)
                {
                    if (pc != null && pc.Object != null && pc.Object.IsValid && pc.Object.InputAuthority == player && pc.IsLobbyReady)
                        return true;
                }
            }

            return false;
        }

        private IEnumerator RoutineShowWarning(string message)
        {
            if (txtActionLabel != null) txtActionLabel.text = message;
            if (imgBackground != null) imgBackground.color = ColorWarning;

            yield return new WaitForSeconds(3.5f);

            warningFeedbackCoroutine = null;
            UpdateVisuals();
        }

        private void UpdateVisuals()
        {
            if (warningFeedbackCoroutine != null) return;

            if (btnAction != null && !btnAction.gameObject.activeSelf)
                btnAction.gameObject.SetActive(true);

            bool allClientsReady = !isHost || AreAllClientsReady();
            if (_cachedMapModule == null) _cachedMapModule = FindAnyObjectByType<LobbyMapModule>();
            bool isMap2Locked = (_cachedMapModule != null ? _cachedMapModule.SelectedMapIndex : 0) == 1 && !LobbyShopManager.IsMapPurchased(1);

            if (btnAction != null)
                btnAction.interactable = !isStarting && (!isHost || allClientsReady);

            if (txtActionLabel != null)
            {
                string desiredLabel;
                if (isStarting)
                    desiredLabel = "LOADING MATCH...";
                else if (isHost)
                    desiredLabel = isMap2Locked
                        ? "MAP 2 LOCKED (NOT BOUGHT YET)"
                        : (allClientsReady ? "START MATCH" : "WAITING PLAYER READY...");
                else
                    desiredLabel = IsClientReady ? "CANCEL" : "READY";

                if (txtActionLabel.text != desiredLabel)
                    txtActionLabel.text = desiredLabel;
            }

            if (imgBackground != null)
            {
                if (isStarting)
                    imgBackground.color = ColorStarting;
                else if (isHost)
                    imgBackground.color = isMap2Locked
                        ? ColorMapLocked
                        : (allClientsReady ? ColorHostReady : ColorHostWaiting);
                else
                    imgBackground.color = IsClientReady ? ColorClientReady : ColorClientNotReady;
            }
        }

        private void HandleActionClicked()
        {
            if (isStarting) return;

            if (isHost)
                StartGameAsHost();
            else
                ToggleClientReady();
        }

        private void ToggleClientReady()
        {
            IsClientReady = !IsClientReady;
            UpdateVisuals();
            Debug.Log($"<color=#00FF88>[MatchStart] Client changes status to Ready: {IsClientReady}</color>");

            if (syncReadyCoroutine != null) StopCoroutine(syncReadyCoroutine);
            syncReadyCoroutine = StartCoroutine(RoutineSyncReadyToNetwork(IsClientReady));
        }

        private IEnumerator RoutineSyncReadyToNetwork(bool targetReady)
        {
            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            PlayerRef localPlayer = (net != null && net.runner != null && net.runner.IsRunning)
                ? net.runner.LocalPlayer
                : PlayerRef.None;

            bool synced = false;
            float elapsed = 0f;

            while (!synced && elapsed < 4f)
            {
                var activeLobbyPlayers = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
                foreach (var lp in activeLobbyPlayers)
                {
                    if (lp != null && IsOwnedByLocalPlayer(lp.Object, localPlayer))
                    {
                        lp.RpcSetReady(targetReady);
                        synced = true;
                        break;
                    }
                }

                var localPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
                foreach (var pc in localPlayers)
                {
                    if (pc != null && IsOwnedByLocalPlayer(pc.Object, localPlayer))
                    {
                        pc.RPC_SetLobbyReady(targetReady);
                        synced = true;
                        break;
                    }
                }

                if (synced) break;

                elapsed += 0.2f;
                yield return new WaitForSeconds(0.2f);
            }

            syncReadyCoroutine = null;
            var roster = FindAnyObjectByType<LobbyPlayerRosterModule>();
            if (roster != null) roster.RefreshRoster();
        }

        private int ResolveTargetSceneIndex(int selectedMap, string scenePath)
        {
            int targetSceneIndex = !string.IsNullOrEmpty(scenePath)
                ? SceneUtility.GetBuildIndexByScenePath(scenePath)
                : -1;

            if (targetSceneIndex < 0)
            {
                foreach (string fallbackPath in FallbackMapScenePaths)
                {
                    targetSceneIndex = SceneUtility.GetBuildIndexByScenePath(fallbackPath);
                    if (targetSceneIndex >= 0) break;
                }
            }

            if (targetSceneIndex < 0)
                targetSceneIndex = (selectedMap == 1) ? sceneIndexMap2 : sceneIndexMap1;

            if (targetSceneIndex < 0)
            {
                int sceneCount = SceneManager.sceneCountInBuildSettings;
                for (int i = 0; i < sceneCount; i++)
                {
                    string path = SceneUtility.GetScenePathByBuildIndex(i);
                    if (path.Contains("Map_bio_1_V3") || path.Contains("Map_bio"))
                    {
                        targetSceneIndex = i;
                        break;
                    }
                }
                if (targetSceneIndex < 0) targetSceneIndex = 1;
            }

            return targetSceneIndex;
        }
    }
}
