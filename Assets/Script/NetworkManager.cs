using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.InputSystem;
public class NetWorkManager : MonoBehaviour, INetworkRunnerCallbacks
{
    public event Action<string> OnJoinFailed;
    public event Action<string> OnHostFailed;
    public event Action<string> OnRoomCreated;
    public event Action<string> OnRoomJoined;
    public event Action OnDisconnectedFromRoom;

    [SerializeField]
    public NetworkRunner runner;

    [SerializeField]
    private NetworkPrefabRef playerPrefab;

    public async void Disconnect()
    {
        if (runner != null)
        {
            await runner.Shutdown();
            OnDisconnectedFromRoom?.Invoke();
            Debug.Log("[NetWorkManager] Disconnected from room.");
        }
    }

    public static NetWorkManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (runner != null)
        {
            runner.AddCallbacks(this);
        }
    }

    public async void StartHostWithCode(string roomCode)
    {
        var sceneManager = GetComponent<NetworkSceneManagerDefault>() ?? gameObject.AddComponent<NetworkSceneManagerDefault>();

        if (runner != null)
        {
            runner.ProvideInput = true;
            runner.AddCallbacks(this);
        }

        int activeSceneIndex = UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
        if (activeSceneIndex < 0)
        {
            string scenePath = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            activeSceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(scenePath);
        }

        var sceneInfo = new NetworkSceneInfo();
        if (activeSceneIndex >= 0)
        {
            sceneInfo.AddSceneRef(SceneRef.FromIndex(activeSceneIndex), UnityEngine.SceneManagement.LoadSceneMode.Additive);
        }

        var result = await runner.StartGame(new StartGameArgs()
        {
            GameMode = GameMode.Host,
            SessionName = roomCode,
            Scene = sceneInfo,
            SceneManager = sceneManager
        });

        if (result.Ok)
        {
            if (runner != null)
            {
                runner.ProvideInput = true;
                runner.AddCallbacks(this);
            }
            Debug.Log($"Room {roomCode} Created (Scene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name})");
            OnRoomCreated?.Invoke(roomCode);
        }
        else
        {
            string reason = result.ShutdownReason.ToString();
            Debug.LogError($"Host failed: {reason}");
            OnHostFailed?.Invoke(reason);
        }
    }

    public async void JoinRoomWithCode(string roomCode)
    {
        Debug.Log($"Joining {roomCode}...");

        var sceneManager = GetComponent<NetworkSceneManagerDefault>() ?? gameObject.AddComponent<NetworkSceneManagerDefault>();

        if (runner != null)
        {
            runner.ProvideInput = true;
            runner.AddCallbacks(this);
        }

        var result = await runner.StartGame(new StartGameArgs()
        {
            GameMode = GameMode.Client,
            SessionName = roomCode,
            SceneManager = sceneManager
        });

        if (result.Ok)
        {
            if (runner != null)
            {
                runner.ProvideInput = true;
                runner.AddCallbacks(this);
            }
            Debug.Log($"Joined {roomCode} successfully!");
            OnRoomJoined?.Invoke(roomCode);
        }
        else
        {
            string reason = result.ShutdownReason.ToString();
            Debug.LogError($"Join failed: {reason}");
            OnJoinFailed?.Invoke(reason == "GameNotFound" ? "Không tìm thấy phòng! Kiểm tra lại mã Code." : $"Thất bại: {reason}");
        }
    }

    public static Vector3 SnapToGround(Vector3 sourcePos)
    {
        Vector3 rayOrigin = new Vector3(sourcePos.x, sourcePos.y + 10f, sourcePos.z);
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 50f, ~0, QueryTriggerInteraction.Ignore))
        {
            return new Vector3(sourcePos.x, hit.point.y + 1.01f, sourcePos.z);
        }

        return new Vector3(sourcePos.x, sourcePos.y + 1.05f, sourcePos.z);
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"[NetWorkManager] {player} Joined session");
        if (!runner.IsServer) return;

        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        var (spawnPos, spawnRot) = GetSpawnTransform(runner, player);

        NetworkObject spawnedPlayer = runner.Spawn(playerPrefab, spawnPos, spawnRot, player);
        if (spawnedPlayer != null)
        {
            var cc = spawnedPlayer.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.enabled = false;
                spawnedPlayer.transform.position = spawnPos;
                spawnedPlayer.transform.rotation = spawnRot;
                cc.enabled = true;
            }
        }

        Debug.Log($"[NetWorkManager] Đã spawn Player [{player}] tại {spawnPos} (Scene: {currentScene})");
    }

    private (Vector3 pos, Quaternion rot) GetSpawnTransform(NetworkRunner runner, PlayerRef player)
    {
        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

        // 1. Game scene (Gameplay map)
        if (currentScene.Contains("GameScene") || currentScene.Contains("Game") || currentScene.Contains("Map"))
        {
            OUTBREAK.Core.PlayerRole role = OUTBREAK.Game.PlayerRoleRegistry.GetRole(player);

            if (OUTBREAK.Game.MapSpawnManager.Instance != null)
            {
                return OUTBREAK.Game.MapSpawnManager.Instance.GetSpawnTransform(role, player.PlayerId);
            }

            GameObject spawnObj = GameObject.Find($"SpawnPoint_{role}") ?? GameObject.Find($"SpawnArea_{role}");
            if (spawnObj != null)
            {
                return (SnapToGround(spawnObj.transform.position), spawnObj.transform.rotation);
            }

            Vector3 fallbackPos = role switch
            {
                OUTBREAK.Core.PlayerRole.DCA      => new Vector3(0f, 0f, 40f),
                OUTBREAK.Core.PlayerRole.Infected => new Vector3(-40f, 0f, -40f),
                _                                 => new Vector3(40f, 0f, -40f)
            };

            return (SnapToGround(fallbackPos), Quaternion.identity);
        }

        // 2. Lobby scene (e.g. Trieu_LobbyScene)
        int playerIndex = 0;
        if (runner != null && runner.ActivePlayers != null)
        {
            int idx = 0;
            foreach (var p in runner.ActivePlayers)
            {
                if (p == player)
                {
                    playerIndex = idx;
                    break;
                }
                idx++;
            }
        }

        // Look for dedicated lobby spawn points: Spawn_0, Spawn_1, Spawn_2, Spawn_3
        GameObject lobbyPoint = GameObject.Find($"Spawn_{playerIndex}")
                             ?? GameObject.Find($"Spawn_{player.PlayerId % 4}")
                             ?? GameObject.Find("Spawn_0");

        if (lobbyPoint != null)
        {
            return (SnapToGround(lobbyPoint.transform.position), lobbyPoint.transform.rotation);
        }

        GameObject container = GameObject.Find("Lobby_SpawnPoints");
        if (container != null && container.transform.childCount > 0)
        {
            int childIdx = playerIndex % container.transform.childCount;
            Transform child = container.transform.GetChild(childIdx);
            return (SnapToGround(child.position), child.rotation);
        }

        // 3. DoorTesting or generic scene fallback
        GameObject testSpawn = GameObject.Find("SpawnPoint") ?? GameObject.Find("Spawn");
        if (testSpawn != null)
        {
            return (SnapToGround(testSpawn.transform.position), testSpawn.transform.rotation);
        }

        return (SnapToGround(Vector3.zero), Quaternion.identity);
    }























    //================================================================================================

    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {

    }

    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {

    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
    }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {

    }

    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
    {

    }

    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
    {

    }

    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message)
    {

    }

    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data)
    {

    }

    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress)
    {

    }

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        NetworkInputData data = new NetworkInputData();

        var (move, jump, yaw) = PlayerController.ReadDirectLocalInput();

        bool isQTEActive = Outbreak.Interaction.QTE.QTEManager.Instance != null && Outbreak.Interaction.QTE.QTEManager.Instance.IsActive;

        bool interact = false;
        try
        {
            if (Keyboard.current != null && Keyboard.current.eKey.isPressed) interact = true;
            if (!interact && Input.GetKey(KeyCode.E)) interact = true;
        }
        catch { }

        data.Move = move;
        data.Jump = jump && !isQTEActive && !interact;
        data.Interact = interact;
        data.Yaw = yaw;

        input.Set(data);
    }

    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
    {

    }

    public void OnConnectedToServer(NetworkRunner runner)
    {
        Debug.Log("CONNECTED TO SERVER");

    }

    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
    {

    }

    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data)
    {

    }

    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken)
    {

    }

    public void OnSceneLoadDone(NetworkRunner runner)
    {
        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        Debug.Log($"[NetWorkManager] OnSceneLoadDone: {currentScene} (IsServer: {runner.IsServer})");

        // Hide loading screen smoothly
        OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading(0.5f);

        // Spawn player characters if we are Server/Host and loaded a gameplay map
        if (runner.IsServer && (currentScene.Contains("GameScene") || currentScene.Contains("Game") || currentScene.Contains("Map")))
        {
            // Remove any leftover PlayerController objects from previous scenes
            foreach (var oldPlayer in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            {
                if (oldPlayer.Object != null && oldPlayer.Object.IsValid)
                {
                    runner.Despawn(oldPlayer.Object);
                }
            }

            // Refresh MapSpawnManager if present in the loaded scene
            if (OUTBREAK.Game.MapSpawnManager.Instance != null)
            {
                OUTBREAK.Game.MapSpawnManager.Instance.CollectSpawnPoints();
            }

            foreach (PlayerRef player in runner.ActivePlayers)
            {
                var (spawnPos, spawnRot) = GetSpawnTransform(runner, player);
                NetworkObject spawnedPlayer = runner.Spawn(playerPrefab, spawnPos, spawnRot, player);

                // Ensure CharacterController is aligned with the spawn position
                if (spawnedPlayer != null)
                {
                    var cc = spawnedPlayer.GetComponent<CharacterController>();
                    if (cc != null)
                    {
                        cc.enabled = false;
                        spawnedPlayer.transform.position = spawnPos;
                        spawnedPlayer.transform.rotation = spawnRot;
                        cc.enabled = true;
                    }
                }

                Debug.Log($"[NetWorkManager] Đã spawn Player [{player}] (Role: {OUTBREAK.Game.PlayerRoleRegistry.GetRole(player)}) tại {spawnPos}");
            }
        }
    }

    public void OnSceneLoadStart(NetworkRunner runner)
    {
        Debug.Log($"[NetWorkManager] OnSceneLoadStart");

        // Auto-create a minimal LoadingScreen if none was setup in the Lobby scene
        if (OUTBREAK.Game.LoadingScreenManager.Instance == null)
        {
            Debug.LogWarning("[NetWorkManager] LoadingScreenManager không tìm thấy trong scene! Hãy chạy OUTBREAK > 2. Setup Lobby & Loading Screen UI để thiết lập đúng cách.");

            // Create a simple fullscreen overlay as fallback
            var canvas = new UnityEngine.GameObject("[LoadingScreen_Auto]");
            var c = canvas.AddComponent<UnityEngine.Canvas>();
            c.renderMode = UnityEngine.RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 999;
            canvas.AddComponent<UnityEngine.UI.CanvasScaler>();
            canvas.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            UnityEngine.Object.DontDestroyOnLoad(canvas);

            var overlay = new UnityEngine.GameObject("LoadingOverlay");
            overlay.transform.SetParent(canvas.transform, false);
            var overlayRect = overlay.AddComponent<UnityEngine.RectTransform>();
            overlayRect.anchorMin = UnityEngine.Vector2.zero;
            overlayRect.anchorMax = UnityEngine.Vector2.one;
            overlayRect.sizeDelta = UnityEngine.Vector2.zero;
            var img = overlay.AddComponent<UnityEngine.UI.Image>();
            img.color = new UnityEngine.Color(0.04f, 0.05f, 0.08f, 1f);
            var cg = overlay.AddComponent<UnityEngine.CanvasGroup>();

            var mgr = overlay.AddComponent<OUTBREAK.Game.LoadingScreenManager>();

            // Short delay before Show so Awake runs first
            StartCoroutine(AutoShowLoading(mgr));
        }
        else
        {
            OUTBREAK.Game.LoadingScreenManager.Instance.ShowLoading("Đang Vào Trận Đấu...", "Đang chuẩn bị khu vực chiến đấu và đồng bộ vị trí Role.");
        }
    }

    private System.Collections.IEnumerator AutoShowLoading(OUTBREAK.Game.LoadingScreenManager mgr)
    {
        yield return null; // Wait one frame for Awake()
        mgr.ShowLoading("Đang Vào Trận Đấu...", "Đang chuẩn bị khu vực chiến đấu và đồng bộ vị trí Role.");
    }
}

