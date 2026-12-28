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
    public event Action<NetworkRunner, PlayerRef> OnPlayerJoinedEvent;
    public event Action<NetworkRunner, PlayerRef> OnPlayerLeftEvent;

    [SerializeField]
    private string lobbySceneName = "Trieu_Lobby_V3";

    public string LobbySceneName
    {
        get => lobbySceneName;
        set => lobbySceneName = value;
    }

    [SerializeField]
    public NetworkRunner runner;

    [SerializeField]
    private NetworkPrefabRef playerPrefab;

    [SerializeField]
    private NetworkPrefabRef infectedPrefab;
    private int _pendingInfectedButtons;
    private bool _isStartingSession;
    private bool _isDisconnecting;

    // Pending disconnect notice shown as a modal when returning to Lobby
    private static bool _hasPendingDisconnectNotice;
    private static string _pendingDisconnectTitle;
    private static string _pendingDisconnectMessage;

    public static void SetPendingDisconnectNotice(string title, string message)
    {
        _hasPendingDisconnectNotice = true;
        _pendingDisconnectTitle = title;
        _pendingDisconnectMessage = message;
    }

    public static bool ConsumePendingDisconnectNotice(out string title, out string message)
    {
        if (!_hasPendingDisconnectNotice)
        {
            title = null;
            message = null;
            return false;
        }

        _hasPendingDisconnectNotice = false;
        title = _pendingDisconnectTitle;
        message = _pendingDisconnectMessage;
        _pendingDisconnectTitle = null;
        _pendingDisconnectMessage = null;
        return true;
    }

    private float _gKeyHoldTimer = -1f;
    private bool _pendingDrop = false;
    private bool _pendingThrow = false;


    private void ClearRunnerReference(NetworkRunner shuttingDown)
    {
        if (runner == null || (shuttingDown != null && runner != shuttingDown))
            return;

        NetworkRunner old = runner;
        runner = null;
        try { old.RemoveCallbacks(this); } catch { /* ignore */ }
        if (old != null)
        {
            if (old.gameObject != gameObject)
                Destroy(old.gameObject);
            else
                Destroy(old);
        }
    }

    private void Update()
    {
        // Frame input is buffered until Fusion consumes it; short taps between ticks are not lost.
        if (runner == null || !runner.IsRunning || Cursor.lockState != CursorLockMode.Locked)
        {
            _pendingInfectedButtons = 0;
            return;
        }
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            bool levelSkill = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            if (keyboard.digit1Key.wasPressedThisFrame)
                _pendingInfectedButtons |= levelSkill ? 32 : 1;
            if (keyboard.digit2Key.wasPressedThisFrame) _pendingInfectedButtons |= 16;
            if (keyboard.digit3Key.wasPressedThisFrame) _pendingInfectedButtons |= 2;
            if (keyboard.digit4Key.wasPressedThisFrame) _pendingInfectedButtons |= 4;
            if (keyboard.escapeKey.wasPressedThisFrame) _pendingInfectedButtons |= 8;

            // G Key Logic for Drop/Throw
            if (keyboard.gKey.wasPressedThisFrame)
            {
                _gKeyHoldTimer = 0f;
            }
            if (keyboard.gKey.isPressed && _gKeyHoldTimer >= 0f)
            {
                _gKeyHoldTimer += Time.deltaTime;
                if (_gKeyHoldTimer >= 0.5f) // hold for 0.3s to throw
                {
                    _pendingThrow = true;
                    _gKeyHoldTimer = -1f; // Disable further triggering until re-pressed
                }
            }
            if (keyboard.gKey.wasReleasedThisFrame)
            {
                if (_gKeyHoldTimer >= 0f && _gKeyHoldTimer < 0.3f)
                {
                    _pendingDrop = true;
                }
                _gKeyHoldTimer = -1f;
            }
        }
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            _pendingInfectedButtons |= 8;
    }

    public async System.Threading.Tasks.Task ShutdownRunnerSafe()
    {
        _isStartingSession = false;
        if (runner != null)
        {
            var oldRunner = runner;
            runner = null;
            try { oldRunner.RemoveCallbacks(this); } catch { }
            try
            {
                if (oldRunner.IsRunning)
                {
                    await oldRunner.Shutdown();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[NetWorkManager] ShutdownRunnerSafe: {ex.Message}");
            }

            try
            {
                if (oldRunner != null && oldRunner.gameObject != gameObject)
                    Destroy(oldRunner.gameObject);
                else if (oldRunner != null)
                    Destroy(oldRunner);
            }
            catch { }
        }

        GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var go in allObjects)
        {
            if (go != null && go.name == "RunnerSession")
            {
                Destroy(go);
            }
        }

        await System.Threading.Tasks.Task.Delay(150);
    }

    public string ResolveSafeLobbyScene()
    {
        if (string.Equals(lobbySceneName, "Trieu_Lobby_V2", StringComparison.OrdinalIgnoreCase))
        {
            lobbySceneName = "Trieu_Lobby_V3";
        }

        if (!string.IsNullOrEmpty(lobbySceneName) && Application.CanStreamedLevelBeLoaded(lobbySceneName))
        {
            return lobbySceneName;
        }

        // 2. Kiểm tra tên scene chuẩn của dự án: Trieu_Lobby_V3
        if (Application.CanStreamedLevelBeLoaded("Trieu_Lobby_V3"))
        {
            lobbySceneName = "Trieu_Lobby_V3";
            return lobbySceneName;
        }

        // 3. Quét toàn bộ Scene trong Build Settings tìm Scene chứa chữ "Lobby"
        int sceneCount = UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings;
        for (int i = 0; i < sceneCount; i++)
        {
            string scenePath = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(i);
            if (!string.IsNullOrEmpty(scenePath) && scenePath.IndexOf("Lobby", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                string sceneName = System.IO.Path.GetFileNameWithoutExtension(scenePath);
                lobbySceneName = sceneName;
                return sceneName;
            }
        }

        // 4. Fallback: Lấy scene đầu tiên có trong Build Settings
        if (sceneCount > 0)
        {
            string fallbackPath = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(0);
            return System.IO.Path.GetFileNameWithoutExtension(fallbackPath);
        }

        return "Trieu_Lobby_V3";
    }

    public async void Disconnect()
    {
        if (_isDisconnecting) return;
        _isDisconnecting = true;
        try
        {
            ResetMatchStateForLobby();
            await ShutdownRunnerSafe();
            OnDisconnectedFromRoom?.Invoke();
            Debug.Log("[NetWorkManager] Disconnected from room.");

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            string safeLobbyScene = ResolveSafeLobbyScene();

            if (!activeScene.Contains("Lobby", StringComparison.OrdinalIgnoreCase) && !activeScene.Equals(safeLobbyScene, StringComparison.OrdinalIgnoreCase))
            {
                OUTBREAK.Lobby.LobbyUIManager.ReturnedFromGame = true;
                Debug.Log($"[NetWorkManager] Đang chuyển về Scene Sảnh an toàn: '{safeLobbyScene}' (từ scene '{activeScene}')...");
                try
                {
                    OUTBREAK.Game.LoadingScreenManager.LoadSceneAsyncSafe(safeLobbyScene);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[NetWorkManager] Lỗi khi LoadScene('{safeLobbyScene}'): {ex.Message}");
                }
            }
        }
        finally
        {
            _isDisconnecting = false;
        }
    }

    public void ReturnAllToLobby()
    {
        if (runner == null || !runner.IsServer)
        {
            Debug.LogWarning("[NetWorkManager] ReturnAllToLobby: chỉ Host mới gọi được!");
            return;
        }

        string lobbyPath = $"Assets/Scenes/Trieu/V3/{lobbySceneName}.unity";
        int lobbyIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(lobbyPath);
        if (lobbyIndex < 0) lobbyIndex = 1;

        Debug.Log($"[NetWorkManager] Host đang chuyển tất cả players về Lobby (scene index {lobbyIndex})...");

        // Clear previous match role assignments before returning to Lobby
        ResetMatchStateForLobby();

        // Lưu room code và bật flag để Lobby biết là đang quay về phòng chờ
        OUTBREAK.Lobby.LobbyUIManager.ReturnedFromGame = true;
        OUTBREAK.Lobby.LobbyUIManager.LastRoomCode = runner.SessionInfo.Name;
        
        runner.LoadScene(SceneRef.FromIndex(lobbyIndex));
    }

    private static bool IsLobbyScene(string sceneName)
    {
        return !string.IsNullOrEmpty(sceneName) &&
               sceneName.IndexOf("Lobby", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void ResetMatchStateForLobby()
    {
        OUTBREAK.Game.PlayerRoleRegistry.Clear();
        _pendingInfectedButtons = 0;
        _pendingDrop = false;
        _pendingThrow = false;
        _gKeyHoldTimer = -1f;
    }

    public static NetWorkManager Instance { get; private set; }

    private void Awake()
    {
        // Keep game looping and processing network packets when window loses focus
        Application.runInBackground = true;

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

    private void EnsureFreshRunner()
    {
        if (runner != null)
        {
            try { runner.RemoveCallbacks(this); } catch { }
            try { if (runner.IsRunning) runner.Shutdown(); } catch { }
            try 
            { 
                if (runner.gameObject != gameObject) 
                    Destroy(runner.gameObject); 
                else 
                    Destroy(runner); 
            } 
            catch { }
            runner = null;
        }

        Transform existingChild = transform.Find("RunnerSession");
        if (existingChild != null)
        {
            DestroyImmediate(existingChild.gameObject);
        }

        GameObject runnerObj = new GameObject("RunnerSession");
        runnerObj.transform.SetParent(transform);
        runner = runnerObj.AddComponent<NetworkRunner>();
        runner.ProvideInput = true;
        runner.AddCallbacks(this);

        // Gắn OutbreakNetworkSceneManager trực tiếp lên RunnerSession để báo tiến độ tải thực tế & dọn sạch khi kết thúc phiên
        runnerObj.AddComponent<OUTBREAK.Game.OutbreakNetworkSceneManager>();

        // Xóa component NetworkSceneManagerDefault cũ trên NetWorkManager singleton nếu còn sót
        var oldSm = GetComponent<NetworkSceneManagerDefault>();
        if (oldSm != null) Destroy(oldSm);
    }

    public async void StartHostWithCode(string roomCode)
    {
        if (_isStartingSession)
        {
            Debug.LogWarning("[NetWorkManager] StartHostWithCode is running, skip duplicate calls.");
            return;
        }

        _isStartingSession = true;
        try
        {
            if (runner != null)
            {
                await ShutdownRunnerSafe();
            }

            EnsureFreshRunner();

            var sceneManager = runner.GetComponent<NetworkSceneManagerDefault>();

            // Hiện Loading Screen khi bắt đầu kết nối
            OUTBREAK.Game.LoadingScreenManager.Instance?.ShowLoading("Creating Room", $"Initializing server for room {roomCode}...");

            var result = await runner.StartGame(new StartGameArgs()
            {
                GameMode = GameMode.Host,
                SessionName = roomCode,
                SceneManager = sceneManager
            });

            if (result.Ok)
            {
                OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading();
                Debug.Log($"[NetWorkManager] Room {roomCode} Created");
                OnRoomCreated?.Invoke(roomCode);
            }
            else
            {
                OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading();
                string reason = result.ShutdownReason.ToString();
                Debug.LogError($"[NetWorkManager] Host failed: {reason}");
                ClearRunnerReference(runner);
                OnHostFailed?.Invoke(reason);
            }
        }
        catch (Exception ex)
        {
            OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading();
            Debug.LogError($"[NetWorkManager] Host failed exception: {ex.Message}");
            ClearRunnerReference(runner);
            OnHostFailed?.Invoke($"Failed: {ex.Message}");
        }
        finally
        {
            _isStartingSession = false;
        }
    }

    public async void JoinRoomWithCode(string roomCode)
    {
        roomCode = roomCode.Trim().ToUpperInvariant();

        if (_isStartingSession)
        {
            Debug.LogWarning("[NetWorkManager] JoinRoomWithCode is running, skip duplicate calls.");
            return;
        }

        _isStartingSession = true;
        try
        {
            if (runner != null)
            {
                await ShutdownRunnerSafe();
            }

            EnsureFreshRunner();

            Debug.Log($"========== JOIN DEBUG ==========");
            Debug.Log($"[JOIN] Room Code    = '{roomCode}'");
            Debug.Log($"[JOIN] GameMode      = Client");
            Debug.Log($"[JOIN] Runner        = {runner}");
            Debug.Log($"[JOIN] IsRunning     = {runner.IsRunning}");
            Debug.Log($"================================");

            var sceneManager = runner.GetComponent<NetworkSceneManagerDefault>();

            // Hiện Loading Screen khi bắt đầu kết nối
            OUTBREAK.Game.LoadingScreenManager.Instance?.ShowLoading("Connecting...", $"Searching for and joining a room {roomCode}...");

            var result = await runner.StartGame(new StartGameArgs()
            {
                GameMode = GameMode.Client,
                SessionName = roomCode,
                SceneManager = sceneManager
            });

            if (result.Ok)
            {
                OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading();
                Debug.Log($"[JOIN SUCCESS] Session = '{roomCode}'");
                OnRoomJoined?.Invoke(roomCode);
            }
            else
            {
                OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading();
                string reason = result.ShutdownReason.ToString();
                Debug.LogError($"[JOIN FAILED] Session='{roomCode}' Reason={reason}");
                ClearRunnerReference(runner);
                OnJoinFailed?.Invoke(
                    reason == "GameNotFound"
                        ? "Room not found! Check that room code again."
                        : $"Failed: {reason}"
                );
            }
        }
        catch (Exception ex)
        {
            OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading();
            Debug.LogError($"[JOIN FAILED] {ex.Message}");
            ClearRunnerReference(runner);
            OnJoinFailed?.Invoke($"Failed: {ex.Message}");
        }
        finally
        {
            _isStartingSession = false;
        }
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"[NetWorkManager] {player} Joined session");
        bool isLocal = runner != null && runner.LocalPlayer == player;
        OUTBREAK.Core.OutbreakLog.NetworkPlayerJoined(player.ToString(), isLocal);
        OnPlayerJoinedEvent?.Invoke(runner, player);
        if (!runner.IsServer) return;

        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        bool isLobby = IsLobbyScene(currentScene);
        var (spawnPos, spawnRot) = isLobby
            ? GetLobbySpawnTransform(player)
            : GetSpawnTransform(player);

        OUTBREAK.Core.PlayerRole role = isLobby
            ? OUTBREAK.Core.PlayerRole.Survivor
            : OUTBREAK.Game.PlayerRoleRegistry.GetRole(player);
        NetworkPrefabRef prefabToSpawn = ResolvePlayerPrefab(player, isLobby, role, out string resolvedCharId);

        NetworkObject spawnedPlayer = runner.Spawn(prefabToSpawn, spawnPos, spawnRot, player);
        if (spawnedPlayer != null)
        {
            ApplySpawnTransform(spawnedPlayer, spawnPos, spawnRot);
            if (spawnedPlayer.TryGetComponent<PlayerController>(out var spawnedPc))
                spawnedPc.SelectedCharacterId = resolvedCharId;
        }
        Debug.Log($"[NetWorkManager] Đã spawn Player [{player}] (Role: {role}) tại {spawnPos} (Scene: {currentScene})");
    }


    private (Vector3 pos, Quaternion rot) GetSpawnTransform(PlayerRef player)
    {
        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (currentScene.Contains("Lobby"))
        {
            // Spawn an toàn tại tâm Lobby
            return (new Vector3(0f, 1f, 0f), Quaternion.identity);
        }

        OUTBREAK.Core.PlayerRole role = OUTBREAK.Game.PlayerRoleRegistry.GetRole(player);

        // 1. Use MapSpawnManager in the scene if available
        if (OUTBREAK.Game.MapSpawnManager.Instance != null)
        {
            return OUTBREAK.Game.MapSpawnManager.Instance.GetSpawnTransform(role, player.PlayerId);
        }

        // 2. Try finding SpawnPoint or SpawnArea by role name
        GameObject spawnObj = GameObject.Find($"SpawnPoint_{role}") ?? GameObject.Find($"SpawnArea_{role}");
        if (spawnObj != null)
        {
            Vector3 pos = spawnObj.transform.position + Vector3.up * 1.2f;
            return (pos, spawnObj.transform.rotation);
        }

        Vector3 fallbackPos = role switch
        {
            OUTBREAK.Core.PlayerRole.Infected => new Vector3(-40f, 1.2f, -40f),
            _                                 => new Vector3(0f, 1.2f, 40f)  // DCA & Survivor
        };

        return (fallbackPos, Quaternion.identity);
    }

    private readonly Dictionary<PlayerRef, int> _lobbyPlayerSlots = new Dictionary<PlayerRef, int>();

    private (Vector3 pos, Quaternion rot) GetLobbySpawnTransform(PlayerRef player)
    {
        var points = FindObjectsByType<OUTBREAK.Lobby.LobbySpawnPoint>(FindObjectsSortMode.None);
        System.Array.Sort(points, (a, b) =>
        {
            int cmp = a.SlotIndex.CompareTo(b.SlotIndex);
            return cmp != 0 ? cmp : string.CompareOrdinal(a.name, b.name);
        });

        if (!_lobbyPlayerSlots.TryGetValue(player, out int slot))
        {
            slot = 0;
            while (_lobbyPlayerSlots.ContainsValue(slot)) slot++;
            _lobbyPlayerSlots[player] = slot;
        }

        if (points.Length > 0)
        {
            var pt = points[slot % points.Length];
            return (pt.transform.position + Vector3.up * 0.15f, pt.transform.rotation);
        }

        return (new Vector3((slot - 1.5f) * 1.8f, 1f, 0f), Quaternion.identity);
    }

    private static void ApplySpawnTransform(NetworkObject spawnedObj, Vector3 pos, Quaternion rot)
    {
        if (spawnedObj == null) return;
        if (spawnedObj.TryGetComponent<NetworkCharacterController>(out var ncc))
        {
            ncc.Teleport(pos, rot);
            return;
        }
        if (spawnedObj.TryGetComponent<CharacterController>(out var cc))
        {
            cc.enabled = false;
            spawnedObj.transform.SetPositionAndRotation(pos, rot);
            cc.enabled = true;
            return;
        }
        spawnedObj.transform.SetPositionAndRotation(pos, rot);
    }

    public void RespawnPlayerWithCharacter(PlayerRef player, string characterId)
    {
        OUTBREAK.Game.PlayerCharacterRegistry.SetCharacter(player, characterId);

        if (runner == null || !runner.IsRunning || !runner.IsServer)
        {
            return;
        }

        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (!IsLobbyScene(currentScene))
        {
            return;
        }

        var (spawnPos, spawnRot) = GetLobbySpawnTransform(player);

        var existingPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (var existing in existingPlayers)
        {
            if (existing != null && existing.Object != null && existing.Object.IsValid && existing.Object.InputAuthority == player)
            {
                spawnPos = existing.transform.position;
                spawnRot = existing.transform.rotation;
                runner.Despawn(existing.Object);
                break;
            }
        }

        NetworkPrefabRef prefabToSpawn = ResolvePlayerPrefab(player, true, OUTBREAK.Core.PlayerRole.Survivor, out string resolvedCharId);
        NetworkObject respawned = runner.Spawn(prefabToSpawn, spawnPos, spawnRot, player);
        if (respawned != null)
        {
            ApplySpawnTransform(respawned, spawnPos, spawnRot);
            if (respawned.TryGetComponent<PlayerController>(out var respawnedPc))
                respawnedPc.SelectedCharacterId = resolvedCharId;
        }
    }

    private NetworkPrefabRef ResolvePlayerPrefab(PlayerRef player, bool isLobby, OUTBREAK.Core.PlayerRole role, out string resolvedCharacterId)
    {
        string fallbackId = (runner != null && player == runner.LocalPlayer)
            ? OUTBREAK.PlayerProfileManager.GetSelectedCharacterId()
            : OUTBREAK.PlayerProfileManager.DEFAULT_CHARACTER_ID;

        resolvedCharacterId = OUTBREAK.Game.PlayerCharacterRegistry.GetCharacterId(player, fallbackId);

        if (!isLobby && role == OUTBREAK.Core.PlayerRole.Infected && infectedPrefab.IsValid)
        {
            return infectedPrefab;
        }

        var catalog = OUTBREAK.Character.CharacterCatalog.Instance;
        if (catalog != null)
        {
            var definition = catalog.GetById(resolvedCharacterId);
            if (definition != null && definition.matchPrefab.IsValid)
            {
                resolvedCharacterId = definition.characterId;
                return definition.matchPrefab;
            }
        }

        return playerPrefab;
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
        Debug.Log($"[NetWorkManager] {player} Left session");
        _lobbyPlayerSlots.Remove(player);
        bool isLocal = runner != null && runner.LocalPlayer == player;
        OUTBREAK.Core.OutbreakLog.NetworkPlayerLeft(player.ToString(), isLocal);
        OnPlayerLeftEvent?.Invoke(runner, player);
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        Debug.Log($"[NetWorkManager] OnShutdown: {shutdownReason}");

        // Snapshot runner info BEFORE ClearRunnerReference destroys it
        bool wasServer = runner != null && runner.IsServer;
        int localPlayerId = (runner != null && runner.LocalPlayer.IsValid) ? runner.LocalPlayer.PlayerId : -1;
        var activePlayerIds = new List<int>();
        if (runner != null)
        {
            try
            {
                foreach (var p in runner.ActivePlayers)
                {
                    if (p.IsValid) activePlayerIds.Add(p.PlayerId);
                }
            }
            catch { /* runner may already be partially torn down */ }
        }

        _lobbyPlayerSlots.Clear();
        _isStartingSession = false;
        Time.timeScale = 1f;
        ResetMatchStateForLobby();
        ClearRunnerReference(runner);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        PlayerCamera.RestoreSceneCamera();
        PlayerCamera.ClearRunnerCache(runner);

        if (OUTBREAK.Lobby.LobbyCoordinator.Instance != null)
        {
            OUTBREAK.Lobby.LobbyCoordinator.Instance.EnsureSceneCameraActive();
            if (OUTBREAK.Lobby.LobbyCoordinator.Instance.IsInRoom && !OUTBREAK.Lobby.LobbyCoordinator.Instance.IsHost)
            {
                OUTBREAK.Lobby.LobbyCoordinator.Instance.HandleHostDisconnected(localPlayerId, activePlayerIds);
                return;
            }
        }

        if (_isDisconnecting) return;

        string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        string safeLobbyScene = ResolveSafeLobbyScene();
        if (!activeScene.Contains("Lobby", StringComparison.OrdinalIgnoreCase) && !activeScene.Equals(safeLobbyScene, StringComparison.OrdinalIgnoreCase))
        {
            if (!wasServer)
            {
                SetPendingDisconnectNotice(
                    "MẤT KẾT NỐI VỚI HOST",
                    "Host đã ngắt kết nối giữa trận đấu.\nBạn đã được đưa về màn hình chính Lobby."
                );
            }
            OUTBREAK.Lobby.LobbyUIManager.ReturnedFromGame = true;
            OUTBREAK.Game.LoadingScreenManager.LoadSceneAsyncSafe(safeLobbyScene);
        }
        else
        {
            // Already in Lobby scene: ensure loading screen is not stuck
            OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading(0.15f, ignoreMinDisplayTime: true);
        }
    }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {
        Debug.Log($"[NetWorkManager] OnDisconnectedFromServer: {reason}");
        OUTBREAK.Core.OutbreakLog.NetworkDisconnected(reason.ToString());
        if (runner != null && runner.IsRunning && !_isDisconnecting)
            _ = runner.Shutdown();
    }

    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
    {

    }

    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
    {
        Debug.LogWarning($"[NetWorkManager] OnConnectFailed to {remoteAddress}: {reason}");
        OUTBREAK.Core.OutbreakLog.NetworkConnectFailed(remoteAddress.ToString(), reason.ToString());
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
        data.SelectedToolbarSlot = -1;

        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        bool isLobbyScene = currentScene.Contains("Lobby");

        // Trong Lobby: Chỉ block input di chuyển nếu chưa vào phòng hoặc đang gõ text vào InputField
        bool isTypingInInput = UnityEngine.EventSystems.EventSystem.current != null && 
                               UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject != null && 
                               UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.GetComponent<TMPro.TMP_InputField>() != null;

        // Trong Lobby: Cho phép di chuyển nếu đã vào phòng
        bool isInRoomLobby = (OUTBREAK.Lobby.LobbyCoordinator.Instance != null && OUTBREAK.Lobby.LobbyCoordinator.Instance.IsInRoom);
        bool isLobbyBlocked = isLobbyScene && (!isInRoomLobby || isTypingInInput);
        bool isPreMatchLocked = !isLobbyScene && Outbreak.Game.MatchFlowManager.IsMovementLockedGlobally();
        if (isLobbyBlocked || isPreMatchLocked || OUTBREAK.UI.GamePauseUI.IsGamePaused || Outbreak.UI.InventoryUIManager.IsBagOpen || Outbreak.Crafting.CraftingUI.IsOpen || QuizUIController.IsQuizOpen || OUTBREAK.DCA.DCATabletScreenController.IsTabletOpen)
        {
            // Vẫn gửi Yaw/Pitch của camera để người chơi xoay chuột quan sát trong lúc Briefing
            if (PlayerCamera.CurrentYaws.TryGetValue(runner, out float lockedYaw))
                data.Yaw = lockedYaw;
            else
                data.Yaw = PlayerCamera.CurrentYaw;

            if (PlayerCamera.CurrentPitchs.TryGetValue(runner, out float lockedPitch))
                data.Pitch = lockedPitch;
            else
                data.Pitch = PlayerCamera.CurrentPitch;

            _pendingInfectedButtons = 0;
            input.Set(data);
            return;
        }

        Vector2 move = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
                move.y += 1f;

            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
                move.y -= 1f;

            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                move.x += 1f;

            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                move.x -= 1f;

            bool isQTEActive = Outbreak.Interaction.QTE.QTEManager.Instance != null && Outbreak.Interaction.QTE.QTEManager.Instance.IsActive;
            bool isControllingTabletDoors = OUTBREAK.DCA.DCATabletScreenController.Instance != null && OUTBREAK.DCA.DCATabletScreenController.Instance.IsBrowsingDoors;

            // Chỉ cho phép Jump khi không mở QTE, không đang giữ phím E, và không đang duyệt nút cửa trên máy tính bảng
            if (Keyboard.current.spaceKey.isPressed && !isQTEActive && !Keyboard.current.eKey.isPressed && !isControllingTabletDoors)
                data.Jump = true;

            // Chỉ cho phép tương tác thế giới khi không đang duyệt nút cửa trên máy tính bảng hoặc vừa bật/tắt Tablet
            if (Keyboard.current.eKey.isPressed && !isControllingTabletDoors
                && !OUTBREAK.DCA.DCATabletScreenController.BlocksWorldInteraction
                && !QuizUIController.BlocksWorldInteraction)
                data.Interact = true;

            if (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed)
            {
                data.Sprint = true;
            }


            if (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed)
                data.SlowWalk = true;

            // Phím G: Drop or Throw item
            if (_pendingDrop)
            {
                data.DropItem = true;
                _pendingDrop = false;
            }
            if (_pendingThrow)
            {
                data.ThrowItem = true;
                _pendingThrow = false;
            }

            // Giữ F để dùng item; PlayerController cần giữ liên tục 1.3 giây.
            if (Keyboard.current.fKey.isPressed)
                data.UseItem = true;

            // HUD tiến hóa ghi "GIỮ T ĐỂ TIẾN HÓA" — giữ 4 giây khi đủ EP.
            if (Keyboard.current.tKey.isPressed)
                data.EvolveHold = true;

            // Phím 1-5: chọn ô toolbar
            if (Keyboard.current.digit1Key.wasPressedThisFrame)
            {
                data.SelectedToolbarSlot = 0;
            }
            if (Keyboard.current.digit2Key.wasPressedThisFrame) data.SelectedToolbarSlot = 1;
            if (Keyboard.current.digit3Key.wasPressedThisFrame)
            {
                data.SelectedToolbarSlot = 2;
            }
            if (Keyboard.current.digit4Key.wasPressedThisFrame)
            {
                data.SelectedToolbarSlot = 3;
            }
            if (Keyboard.current.digit5Key.wasPressedThisFrame)
            {
                data.SelectedToolbarSlot = 4;
            }

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
                data.CancelAbility = true;
        }

        // Khi chuột đã khóa để chơi, HUD nằm dưới tâm màn hình không được chặn đòn đánh.
        bool isPointerOverUI = Cursor.lockState != CursorLockMode.Locked
            && UnityEngine.EventSystems.EventSystem.current != null
            && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

        if (Mouse.current != null && !isLobbyScene)
        {
            if (Mouse.current.leftButton.isPressed && !isPointerOverUI)
            {
                data.Attack = true;
            }

            if (Mouse.current.rightButton.isPressed && !isPointerOverUI)
            {
                data.Aim = true;
            }

            // Chuột phải (1 lần) = Hủy chiêu
            if (Mouse.current.rightButton.wasPressedThisFrame && !isPointerOverUI)
            {
                data.CancelAbility = true;
            }
        }

        data.Move = move;

        // Camera Yaw for directional movement relative to view angle
        // Dùng PlayerCamera.CurrentYaws thay vì cam.transform.eulerAngles.y
        // để tránh lag 1 frame (OnInput chạy TRƯỚC LateUpdate nên camera transform chưa được cập nhật)
        if (PlayerCamera.CurrentYaws.TryGetValue(runner, out float yaw))
            data.Yaw = yaw;
        else
            data.Yaw = PlayerCamera.CurrentYaw;
            
        if (PlayerCamera.CurrentPitchs.TryGetValue(runner, out float pitch))
            data.Pitch = pitch;
        else
            data.Pitch = PlayerCamera.CurrentPitch;

        data.Ability1 = (_pendingInfectedButtons & 1) != 0;
        data.UpgradeFever = (_pendingInfectedButtons & 32) != 0;
        data.Ability2 = (_pendingInfectedButtons & 16) != 0;
        data.Ability3 = (_pendingInfectedButtons & 2) != 0;
        data.Ability4 = (_pendingInfectedButtons & 4) != 0;
        data.CancelAbility = data.CancelAbility || (_pendingInfectedButtons & 8) != 0;
        _pendingInfectedButtons = 0;
        input.Set(data);
    }

    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
    {

    }

    public void OnConnectedToServer(NetworkRunner runner)
    {
        Debug.Log("CONNECTED TO SERVER");
        string mode = runner != null ? runner.Mode.ToString() : "Unknown";
        string session = runner != null && runner.SessionInfo != null ? runner.SessionInfo.Name : string.Empty;
        OUTBREAK.Core.OutbreakLog.NetworkConnectSuccess(mode, session);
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
        OUTBREAK.Core.OutbreakLog.NetworkSceneLoadDone(currentScene, runner != null && runner.IsServer);

        bool isLobby = IsLobbyScene(currentScene);
        if (isLobby)
        {
            ResetMatchStateForLobby();
            // Về Lobby không có MatchFlowManager load barrier → tắt loading screen ngay sau khi scene xong
            OUTBREAK.Game.LoadingScreenManager.Instance?.SetProgress(1f, "Lobby ready!");
            OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading(0.25f, ignoreMinDisplayTime: true);
        }
        else
        {
            // Vào Gameplay map: giữ màn hình Loading mở ở mức 75% để MatchFlowManager chạy warm-up & đồng bộ Host-Client
            OUTBREAK.Game.LoadingScreenManager.Instance?.SetProgress(0.75f, "Spawning players & initializing match...");

            // Fallback an toàn: nếu map test không đặt MatchFlowManager thì vẫn tắt Loading sau 1.2s
            if (Outbreak.Game.MatchFlowManager.Instance == null && FindFirstObjectByType<Outbreak.Game.MatchFlowManager>() == null)
            {
                OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading(0.8f);
            }
        }

        // Spawn player characters if we are Server/Host (cho cả Game và Lobby)
        if (runner.IsServer)
        {
            // Remove any leftover PlayerController objects from previous scenes
            foreach (var oldPlayer in FindObjectsByType<OUTBREAK.Game.PlayerState>(FindObjectsSortMode.None))
            {
                if (oldPlayer.Object != null && oldPlayer.Object.IsValid && oldPlayer.Runner == runner)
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
                var (spawnPos, spawnRot) = isLobby
            ? GetLobbySpawnTransform(player)
            : GetSpawnTransform(player);
                
                OUTBREAK.Core.PlayerRole role = isLobby
                    ? OUTBREAK.Core.PlayerRole.Survivor
                    : OUTBREAK.Game.PlayerRoleRegistry.GetRole(player);
                NetworkPrefabRef prefabToSpawn = ResolvePlayerPrefab(player, isLobby, role, out string resolvedCharId);

                NetworkObject spawnedPlayer = runner.Spawn(prefabToSpawn, spawnPos, spawnRot, player);
                if (spawnedPlayer != null && spawnedPlayer.TryGetComponent<PlayerController>(out var spawnedPc))
                {
                    spawnedPc.SelectedCharacterId = resolvedCharId;
                }

                if (spawnedPlayer != null)
                    ApplySpawnTransform(spawnedPlayer, spawnPos, spawnRot);

                Debug.Log($"[NetWorkManager] Player Spawned [{player}] (Role: {OUTBREAK.Game.PlayerRoleRegistry.GetRole(player)}) at {spawnPos}");
            }
        }
    }

    public void OnSceneLoadStart(NetworkRunner runner)
    {
        Debug.Log($"[NetWorkManager] OnSceneLoadStart");
        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        OUTBREAK.Core.OutbreakLog.NetworkSceneLoadStart(currentScene);

        // OutbreakNetworkSceneManager.LoadSceneCoroutine đã gọi ShowLoading với đúng tên Scene đích;
        // chỉ gọi fallback nếu chưa hiển thị.
        var loading = OUTBREAK.Game.LoadingScreenManager.GetOrCreate();
        if (loading != null && !loading.IsLoading)
        {
            string target = OUTBREAK.Game.OutbreakNetworkSceneManager.LastTargetSceneName;
            var (title, desc) = OUTBREAK.Game.LoadingScreenManager.ResolveSceneLoadingCopy(target);
            loading.ShowLoading(title, desc, useRealProgress: true);
        }
    }
}

