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
    private string lobbySceneName = "Lobby";

    [SerializeField]
    public NetworkRunner runner;

    [SerializeField]
    private NetworkPrefabRef playerPrefab;

    [SerializeField]
    private NetworkPrefabRef infectedPrefab;
    private int _pendingInfectedButtons;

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
            if (keyboard.digit3Key.wasPressedThisFrame) _pendingInfectedButtons |= 2;
            if (keyboard.digit4Key.wasPressedThisFrame) _pendingInfectedButtons |= 4;
            if (keyboard.escapeKey.wasPressedThisFrame) _pendingInfectedButtons |= 8;
        }
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            _pendingInfectedButtons |= 8;
    }

    public async void Disconnect()
    {
        if (runner != null)
        {
            await runner.Shutdown();
            OnDisconnectedFromRoom?.Invoke();
            Debug.Log("[NetWorkManager] Disconnected from room.");
            UnityEngine.SceneManagement.SceneManager.LoadScene(lobbySceneName);
        }
    }

    public static NetWorkManager Instance { get; private set; }

    public void ReturnAllToLobby()
    {
        if (runner == null || !runner.IsServer) return;
        int lobbyIndex = -1;
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(i);
            if (path.Contains("Trieu_LobbyScene")) { lobbyIndex = i; break; }
        }
        if (lobbyIndex < 0)
        {
            Debug.LogError("[NetWorkManager] Trieu_LobbyScene không có trong Build Settings.");
            return;
        }
        OUTBREAK.Lobby.LobbyUIManager.ReturnedFromGame = true;
        OUTBREAK.Lobby.LobbyUIManager.LastRoomCode = runner.SessionInfo.Name;
        runner.LoadScene(SceneRef.FromIndex(lobbyIndex));
    }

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

    public async void StartHostWithCode(string roomCode)
    {
        if (runner == null)
        {
            runner = gameObject.AddComponent<NetworkRunner>();
            runner.ProvideInput = true;
            runner.AddCallbacks(this);
        }

        var sceneManager = GetComponent<NetworkSceneManagerDefault>() ?? gameObject.AddComponent<NetworkSceneManagerDefault>();

        var result = await runner.StartGame(new StartGameArgs()
        {
            GameMode = GameMode.Host,
            SessionName = roomCode,
            SceneManager = sceneManager
        });

        if (result.Ok)
        {
            Debug.Log($"Room {roomCode} Created");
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
    roomCode = roomCode.Trim().ToUpperInvariant();

    if (runner == null)
    {
        runner = gameObject.AddComponent<NetworkRunner>();
        runner.ProvideInput = true;
        runner.AddCallbacks(this);
    }

    Debug.Log($"========== JOIN DEBUG ==========");
    Debug.Log($"[JOIN] Room Code    = '{roomCode}'");
    Debug.Log($"[JOIN] GameMode      = Client");
    Debug.Log($"[JOIN] Runner        = {runner}");
    Debug.Log($"[JOIN] IsRunning     = {runner.IsRunning}");
    Debug.Log($"================================");

    var sceneManager = GetComponent<NetworkSceneManagerDefault>();

    if (sceneManager == null)
        sceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>();

    var result = await runner.StartGame(new StartGameArgs()
    {
        GameMode = GameMode.Client,
        SessionName = roomCode,
        SceneManager = sceneManager
    });

    if (result.Ok)
    {
        Debug.Log($"[JOIN SUCCESS] Session = '{roomCode}'");
        OnRoomJoined?.Invoke(roomCode);
    }
    else
    {
        Debug.LogError(
            $"[JOIN FAILED] " +
            $"Session='{roomCode}' " +
            $"Reason={result.ShutdownReason}"
        );

        string reason = result.ShutdownReason.ToString();

        OnJoinFailed?.Invoke(
            reason == "GameNotFound"
                ? "Không tìm thấy phòng! Kiểm tra lại mã Code."
                : $"Thất bại: {reason}"
        );
    }
}

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"[NetWorkManager] {player} Joined session");
        if (!runner.IsServer) return;

        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        var (spawnPos, spawnRot) = (currentScene.Contains("GameScene") || currentScene.Contains("Game"))
            ? GetSpawnTransform(player)
            : (new Vector3(0f, 1f, 0f), Quaternion.identity);

        OUTBREAK.Core.PlayerRole role = OUTBREAK.Game.PlayerRoleRegistry.GetRole(player);
        NetworkPrefabRef prefabToSpawn = role == OUTBREAK.Core.PlayerRole.Infected ? infectedPrefab : playerPrefab;

        NetworkObject spawnedPlayer = runner.Spawn(prefabToSpawn, spawnPos, spawnRot, player);
        Debug.Log($"[NetWorkManager] Đã spawn Player [{player}] (Role: {role}) tại {spawnPos} (Scene: {currentScene})");
    }


    private (Vector3 pos, Quaternion rot) GetSpawnTransform(PlayerRef player)
    {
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
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        Debug.Log($"[NetWorkManager] OnShutdown: {shutdownReason}");
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != lobbySceneName)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(lobbySceneName);
        }
    }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {
        Debug.Log($"[NetWorkManager] OnDisconnectedFromServer: {reason}");
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != lobbySceneName)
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
        if (Outbreak.Crafting.CraftingUI.IsOpen)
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

            // Phím G: Drop item
            if (Keyboard.current.gKey.wasPressedThisFrame)
                data.DropItem = true;

            // Giữ F để dùng item; PlayerController cần giữ liên tục 1.3 giây.
            if (Keyboard.current.fKey.isPressed)
                data.UseItem = true;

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

        if (Mouse.current != null)
        {
            if (Mouse.current.leftButton.isPressed && !isPointerOverUI)
            {
                data.Attack = true;
            }

            // Chuột phải (1 lần) = chọi đồ — tách khỏi Attack để tránh xung đột
            if (Mouse.current.rightButton.wasPressedThisFrame && !isPointerOverUI)
            {
                data.ThrowItem = true;
                data.CancelAbility = true;
            }
        }

        data.Move = move;

        // Camera Yaw for directional movement relative to view angle
        Camera cam = Camera.main;
        if (cam != null)
        {
            data.Yaw = cam.transform.eulerAngles.y;
            float pitch = cam.transform.eulerAngles.x;
            data.Pitch = pitch > 180f ? pitch - 360f : pitch;
        }

        data.Ability1 = (_pendingInfectedButtons & 1) != 0;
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
        Debug.Log($"[NetWorkManager] OnSceneLoadDone: {currentScene} (IsServer: {runner.IsServer})");

        // Hide loading screen smoothly
        OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading(0.5f);

        // Spawn player characters if we are Server/Host and loaded a gameplay map
        if (runner.IsServer && (currentScene.Contains("GameScene") || currentScene.Contains("Game") || currentScene.Contains("Map")))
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
                var (spawnPos, spawnRot) = GetSpawnTransform(player);
                
                OUTBREAK.Core.PlayerRole role = OUTBREAK.Game.PlayerRoleRegistry.GetRole(player);
                NetworkPrefabRef prefabToSpawn = role == OUTBREAK.Core.PlayerRole.Infected ? infectedPrefab : playerPrefab;

                NetworkObject spawnedPlayer = runner.Spawn(prefabToSpawn, spawnPos, spawnRot, player);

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

