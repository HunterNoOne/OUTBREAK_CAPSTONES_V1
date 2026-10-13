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
    private string lobbySceneName = "Trieu_Lobby_V2";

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
            Destroy(old);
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
            if (keyboard.digit1Key.wasPressedThisFrame) _pendingInfectedButtons |= 1;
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

    public async void Disconnect()
    {
        if (runner == null)
            return;

        NetworkRunner old = runner;
        runner = null;
        try
        {
            if (old.IsRunning)
                await old.Shutdown();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[NetWorkManager] Disconnect Shutdown: {ex.Message}");
        }

        try { old.RemoveCallbacks(this); } catch { /* ignore */ }
        if (old != null)
            Destroy(old);

        OnDisconnectedFromRoom?.Invoke();
        Debug.Log("[NetWorkManager] Disconnected from room.");
        UnityEngine.SceneManagement.SceneManager.LoadScene(lobbySceneName);
    }

    public void ReturnAllToLobby()
    {
        if (runner == null || !runner.IsServer)
        {
            Debug.LogWarning("[NetWorkManager] ReturnAllToLobby: chỉ Host mới gọi được!");
            return;
        }

        // 1. Reset sạch sẽ Role Registry để khi về Lobby tất cả người chơi đều trở lại trạng thái bình thường
        OUTBREAK.Game.PlayerRoleRegistry.Clear();

        // 2. Despawn sạch sẽ toàn bộ NetworkObject của người chơi cũ trong trận trước khi load scene Lobby
        foreach (var pc in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
        {
            if (pc != null && pc.Object != null && pc.Object.IsValid && pc.Runner == runner)
            {
                try { runner.Despawn(pc.Object); } catch { /* ignore */ }
            }
        }
        foreach (var ps in FindObjectsByType<OUTBREAK.Game.PlayerState>(FindObjectsSortMode.None))
        {
            if (ps != null && ps.Object != null && ps.Object.IsValid && ps.Runner == runner)
            {
                try { runner.Despawn(ps.Object); } catch { /* ignore */ }
            }
        }
        foreach (var inf in FindObjectsByType<OUTBREAK.Game.InfectedAbilityController>(FindObjectsSortMode.None))
        {
            if (inf != null && inf.Object != null && inf.Object.IsValid && inf.Runner == runner)
            {
                try { runner.Despawn(inf.Object); } catch { /* ignore */ }
            }
        }

        string[] candidatePaths = new string[]
        {
            "Assets/Scenes/Trieu/V3/" + lobbySceneName + ".unity",
            "Assets/Scenes/Dat 1/V3/" + lobbySceneName + ".unity",
            "Assets/Scenes/Phuc/" + lobbySceneName + ".unity",
            "Assets/Scenes/Dat/" + lobbySceneName + ".unity",
            "Assets/Scenes/" + lobbySceneName + ".unity",
            "Assets/Scenes/Lobby/" + lobbySceneName + ".unity",
            "Assets/Scenes/Menu/" + lobbySceneName + ".unity",
            "Assets/Scenes/Trieu/" + lobbySceneName + ".unity",
            "Scenes/Trieu/" + lobbySceneName + ".unity",
            "Scenes/" + lobbySceneName + ".unity",
            lobbySceneName + ".unity",
        };

        int lobbyIndex = -1;
        foreach (var path in candidatePaths)
        {
            int idx = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(path);
            if (idx != -1)
            {
                lobbyIndex = idx;
                break;
            }
        }

        if (lobbyIndex == -1)
        {
            int count = UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings;
            for (int i = 0; i < count; i++)
            {
                string path = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(i);
                if (path.Contains(lobbySceneName))
                {
                    lobbyIndex = i;
                    Debug.Log($"[NetWorkManager] Fallback tìm thấy scene '{lobbySceneName}' tại index {i}: {path}");
                    break;
                }
            }
        }

        if (lobbyIndex == -1)
        {
            Debug.LogError($"[NetWorkManager] Không tìm thấy scene '{lobbySceneName}' trong Build Settings! Kiểm tra lại tên và đường dẫn.");
            return;
        }

        Debug.Log($"[NetWorkManager] Host đang chuyển tất cả players về Lobby (scene index {lobbyIndex})...");
        
        // Lưu room code và bật flag để Lobby biết là đang quay về phòng chờ
        OUTBREAK.Lobby.LobbyUIManager.ReturnedFromGame = true;
        OUTBREAK.Lobby.LobbyUIManager.LastRoomCode = runner.SessionInfo.Name;
        
        runner.LoadScene(SceneRef.FromIndex(lobbyIndex));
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

        if (transform.parent != null)
        {
            transform.SetParent(null);
        }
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

        GameObject existingRoot = GameObject.Find("RunnerSession");
        if (existingRoot != null)
        {
            DestroyImmediate(existingRoot);
        }

        // TẠO ROOT GAMEOBJECT để Fusion gọi DontDestroyOnLoad mà không bị lỗi/cảnh báo Unity
        GameObject runnerObj = new GameObject("RunnerSession");
        runnerObj.transform.SetParent(null);
        runner = runnerObj.AddComponent<NetworkRunner>();
        runner.ProvideInput = true;
        runner.AddCallbacks(this);
    }

    public async void StartHostWithCode(string roomCode)
    {
        if (_isStartingSession)
        {
            Debug.LogWarning("[NetWorkManager] StartHostWithCode đang chạy, bỏ qua lần gọi trùng.");
            return;
        }
        EnsureFreshRunner();

        if (runner != null && runner.IsRunning)
        {
            Debug.Log($"[NetWorkManager] Runner đã chạy — dùng session hiện tại cho Host ({runner.SessionInfo.Name}).");
            OnRoomCreated?.Invoke(string.IsNullOrEmpty(runner.SessionInfo.Name) ? roomCode : runner.SessionInfo.Name);
            return;
        }

        _isStartingSession = true;
        try
        {
            EnsureFreshRunner();

        var sceneManager = GetComponent<NetworkSceneManagerDefault>() ?? gameObject.AddComponent<NetworkSceneManagerDefault>();

        // Hiện Loading Screen khi bắt đầu kết nối
        OUTBREAK.Game.LoadingScreenManager.Instance?.ShowLoading("Đang Tạo Phòng...", $"Đang khởi tạo máy chủ phòng {roomCode}...");

            var result = await runner.StartGame(new StartGameArgs()
            {
                GameMode = GameMode.Host,
                SessionName = roomCode,
                SceneManager = sceneManager
            });

        if (result.Ok)
        {
            // Tắt Loading Screen vì đã vào phòng thành công (để hiện giao diện Lobby phòng chờ)
            OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading();
            
            Debug.Log($"Room {roomCode} Created");
            OnRoomCreated?.Invoke(roomCode);
        }
        else
        {
            // Ẩn Loading Screen nếu thất bại
            OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading();
            
            string reason = result.ShutdownReason.ToString();
            Debug.LogError($"Host failed: {reason}");
            OnHostFailed?.Invoke(reason);
        }
    }
    catch (Exception ex)
    {
        Debug.LogError($"[HOST FAILED] {ex.Message}");
        ClearRunnerReference(runner);
        OnHostFailed?.Invoke($"Thất bại: {ex.Message}");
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
            Debug.LogWarning("[NetWorkManager] JoinRoomWithCode đang chạy, bỏ qua lần gọi trùng.");
            return;
        }

        if (runner != null && runner.IsRunning)
        {
            Debug.LogWarning("[NetWorkManager] Runner đang chạy — Disconnect trước khi Join phòng khác.");
            OnJoinFailed?.Invoke("Đang trong phòng. Hãy thoát phòng rồi tham gia lại.");
            return;
        }

        _isStartingSession = true;
        try
        {
            EnsureFreshRunner();

            Debug.Log($"========== JOIN DEBUG ==========");
            Debug.Log($"[JOIN] Room Code    = '{roomCode}'");
            Debug.Log($"[JOIN] GameMode      = Client");
            Debug.Log($"[JOIN] Runner        = {runner}");
            Debug.Log($"[JOIN] IsRunning     = {runner.IsRunning}");
            Debug.Log($"================================");

            var sceneManager = GetComponent<NetworkSceneManagerDefault>()
                ?? gameObject.AddComponent<NetworkSceneManagerDefault>();

    // Hiện Loading Screen khi bắt đầu kết nối
    OUTBREAK.Game.LoadingScreenManager.Instance?.ShowLoading("Đang Kết Nối...", $"Đang tìm và tham gia phòng {roomCode}...");

    var result = await runner.StartGame(new StartGameArgs()
    {
        GameMode = GameMode.Client,
        SessionName = roomCode,
        SceneManager = sceneManager
    });

    if (result.Ok)
    {
        // Tắt Loading Screen vì đã join thành công
        OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading();

        Debug.Log($"[JOIN SUCCESS] Session = '{roomCode}'");
        OnRoomJoined?.Invoke(roomCode);
    }
    else
    {
        // Ẩn Loading Screen nếu thất bại
        OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading();

        Debug.LogError(
            $"[JOIN FAILED] " +
            $"Session='{roomCode}' " +
            $"Reason={result.ShutdownReason}"
        );

                string reason = result.ShutdownReason.ToString();
                ClearRunnerReference(runner);
                OnJoinFailed?.Invoke(
                    reason == "GameNotFound"
                        ? "Không tìm thấy phòng! Kiểm tra lại mã Code."
                        : $"Thất bại: {reason}"
                );
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[JOIN FAILED] {ex.Message}");
            ClearRunnerReference(runner);
            OnJoinFailed?.Invoke($"Thất bại: {ex.Message}");
        }
        finally
        {
            _isStartingSession = false;
        }
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"[NetWorkManager] {player} Joined session");
        OnPlayerJoinedEvent?.Invoke(runner, player);
        if (!runner.IsServer) return;

        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        var (spawnPos, spawnRot) = (currentScene.Contains("GameScene") || currentScene.Contains("Game"))
            ? GetSpawnTransform(player)
            : (new Vector3(0f, 1f, 0f), Quaternion.identity);

        OUTBREAK.Core.PlayerRole role = OUTBREAK.Game.PlayerRoleRegistry.GetRole(player);
        NetworkPrefabRef prefabToSpawn = (role == OUTBREAK.Core.PlayerRole.Infected && infectedPrefab.IsValid)
            ? infectedPrefab
            : playerPrefab;

        NetworkObject spawnedPlayer = runner.Spawn(prefabToSpawn, spawnPos, spawnRot, player);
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
        OnPlayerLeftEvent?.Invoke(runner, player);
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        Debug.Log($"[NetWorkManager] OnShutdown: {shutdownReason}");
        ClearRunnerReference(runner);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        PlayerCamera.RestoreSceneCamera();
        if (OUTBREAK.Lobby.LobbyCoordinator.Instance != null)
        {
            OUTBREAK.Lobby.LobbyCoordinator.Instance.EnsureSceneCameraActive();
            if (OUTBREAK.Lobby.LobbyCoordinator.Instance.IsInRoom && !OUTBREAK.Lobby.LobbyCoordinator.Instance.IsHost)
            {
                OUTBREAK.Lobby.LobbyCoordinator.Instance.HandleHostDisconnected();
                return;
            }
        }

        string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (!activeScene.Contains("Lobby") && activeScene != lobbySceneName)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(lobbySceneName);
        }
    }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {
        Debug.Log($"[NetWorkManager] OnDisconnectedFromServer: {reason}");
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        PlayerCamera.RestoreSceneCamera();
        if (OUTBREAK.Lobby.LobbyCoordinator.Instance != null)
        {
            OUTBREAK.Lobby.LobbyCoordinator.Instance.EnsureSceneCameraActive();
            if (OUTBREAK.Lobby.LobbyCoordinator.Instance.IsInRoom && !OUTBREAK.Lobby.LobbyCoordinator.Instance.IsHost)
            {
                OUTBREAK.Lobby.LobbyCoordinator.Instance.HandleHostDisconnected();
                return;
            }
        }

        string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (!activeScene.Contains("Lobby") && activeScene != lobbySceneName)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(lobbySceneName);
        }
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
        data.SelectedToolbarSlot = -1;

        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        bool isLobbyScene = currentScene.Contains("Lobby");

        // Trong Lobby: Chỉ block input nếu đang gõ text vào InputField
        bool isTypingInInput = UnityEngine.EventSystems.EventSystem.current != null && 
                               UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject != null && 
                               UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.GetComponent<TMPro.TMP_InputField>() != null;

        bool isLobbyBlocked = isLobbyScene && isTypingInInput;

        if (isLobbyBlocked || OUTBREAK.UI.GamePauseUI.IsGamePaused || Outbreak.UI.InventoryUIManager.IsBagOpen || Outbreak.Crafting.CraftingUI.IsOpen || Outbreak.Interaction.GeneratorPuzzle.GeneratorPuzzleManager.IsPuzzleActive)
        {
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

            // Chỉ cho phép Jump khi không mở QTE và không đang giữ phím E
            if (Keyboard.current.spaceKey.isPressed && !isQTEActive && !Keyboard.current.eKey.isPressed)
                data.Jump = true;

            if (Keyboard.current.eKey.isPressed)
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

            // Phím 1-4: chọn ô toolbar
            data.SelectedToolbarSlot = -1; // không đổi nếu không nhấn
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

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
                data.CancelAbility = true;
        }

        bool isPointerOverUI = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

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
        bool isLobby = currentScene.Contains("Lobby") || currentScene == lobbySceneName;
        Debug.Log($"[NetWorkManager] OnSceneLoadDone: {currentScene} (IsServer: {runner.IsServer}, IsLobby: {isLobby})");

        // Hide loading screen smoothly
        OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading(0.5f);

        if (isLobby)
        {
            // Trong Lobby: Xóa registry role và mở khóa con trỏ chuột
            OUTBREAK.Game.PlayerRoleRegistry.Clear();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // Spawn player characters if we are Server/Host (cho cả Game và Lobby)
        if (runner.IsServer)
        {
            // Remove any leftover PlayerController / PlayerState / Infected objects from previous scenes
            foreach (var pc in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            {
                if (pc != null && pc.Object != null && pc.Object.IsValid && pc.Runner == runner)
                {
                    try { runner.Despawn(pc.Object); } catch { /* ignore */ }
                }
            }
            foreach (var oldPlayer in FindObjectsByType<OUTBREAK.Game.PlayerState>(FindObjectsSortMode.None))
            {
                if (oldPlayer != null && oldPlayer.Object != null && oldPlayer.Object.IsValid && oldPlayer.Runner == runner)
                {
                    try { runner.Despawn(oldPlayer.Object); } catch { /* ignore */ }
                }
            }
            foreach (var inf in FindObjectsByType<OUTBREAK.Game.InfectedAbilityController>(FindObjectsSortMode.None))
            {
                if (inf != null && inf.Object != null && inf.Object.IsValid && inf.Runner == runner)
                {
                    try { runner.Despawn(inf.Object); } catch { /* ignore */ }
                }
            }

            // Refresh MapSpawnManager if present in the loaded scene
            if (OUTBREAK.Game.MapSpawnManager.Instance != null)
            {
                OUTBREAK.Game.MapSpawnManager.Instance.CollectSpawnPoints();
            }

            foreach (PlayerRef player in runner.ActivePlayers)
            {
                var (spawnPos, spawnRot) = GetSpawnTransform(player);
                
                // Trong Lobby: LUÔN spawn playerPrefab để đảm bảo có PlayerController và đầy đủ script sảnh! Tuyệt đối không spawn infectedPrefab trong Lobby.
                NetworkPrefabRef prefabToSpawn = playerPrefab;
                if (!isLobby)
                {
                    OUTBREAK.Core.PlayerRole role = OUTBREAK.Game.PlayerRoleRegistry.GetRole(player);
                    if (role == OUTBREAK.Core.PlayerRole.Infected && infectedPrefab.IsValid)
                    {
                        prefabToSpawn = infectedPrefab;
                    }
                }

                NetworkObject spawnedPlayer = runner.Spawn(prefabToSpawn, spawnPos, spawnRot, player);

                // Ensure CharacterController is aligned with the spawn position and ready state is reset
                if (spawnedPlayer != null)
                {
                    var pc = spawnedPlayer.GetComponent<PlayerController>();
                    if (pc != null)
                    {
                        pc.IsLobbyReady = false; // Reset trạng thái sẵn sàng
                    }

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

