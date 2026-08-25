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
        Debug.Log($"Joining {roomCode}...");

        var sceneManager = GetComponent<NetworkSceneManagerDefault>() ?? gameObject.AddComponent<NetworkSceneManagerDefault>();

        var result = await runner.StartGame(new StartGameArgs()
        {
            GameMode = GameMode.Client,
            SessionName = roomCode,
            SceneManager = sceneManager
        });

        if (result.Ok)
        {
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

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"[NetWorkManager] {player} Joined session");
        if (!runner.IsServer) return;

        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        Vector3 spawnPos = (currentScene.Contains("GameScene") || currentScene.Contains("Game"))
            ? GetSpawnPosition(player)
            : new Vector3(0f, 1f, 0f);

        NetworkObject spawnedPlayer = runner.Spawn(playerPrefab, spawnPos, Quaternion.identity, player);
        Debug.Log($"[NetWorkManager] Đã spawn Player [{player}] tại {spawnPos} (Scene: {currentScene})");
    }

    private Vector3 GetSpawnPosition(PlayerRef player)
    {
        OUTBREAK.Core.PlayerRole role = OUTBREAK.Game.PlayerRoleRegistry.GetRole(player);

        // Look for tagged spawn points in the scene
        string tagName = role switch
        {
            OUTBREAK.Core.PlayerRole.DCA      => "SpawnPoint_DCA",
            OUTBREAK.Core.PlayerRole.Infected => "SpawnPoint_Infected",
            _                                 => "SpawnPoint_Survivor"
        };

        GameObject spawnObj = GameObject.Find(tagName);
        if (spawnObj != null)
        {
            Debug.Log($"[NetWorkManager] Spawning {player} ({role}) at {spawnObj.transform.position}");
            return spawnObj.transform.position;
        }

        // Fallback: spread along x-axis
        Debug.LogWarning($"[NetWorkManager] SpawnPoint not found for role {role}. Using fallback.");
        return new Vector3(player.PlayerId * 2f, 1f, 0f);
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

            if (Keyboard.current.spaceKey.isPressed)
                data.Jump = true;
        }

        data.Move = move;

        // Camera Yaw for directional movement relative to view angle
        Camera cam = Camera.main;
        if (cam != null)
        {
            data.Yaw = cam.transform.eulerAngles.y;
        }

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

        // Spawn player characters if we are Server/Host and loaded GameScene
        if (runner.IsServer && (currentScene.Contains("GameScene") || currentScene.Contains("Game")))
        {
            foreach (PlayerRef player in runner.ActivePlayers)
            {
                Vector3 spawnPos = GetSpawnPosition(player);
                NetworkObject spawnedPlayer = runner.Spawn(playerPrefab, spawnPos, Quaternion.identity, player);
                Debug.Log($"[NetWorkManager] Đã spawn Player [{player}] (Role: {OUTBREAK.Game.PlayerRoleRegistry.GetRole(player)}) tại {spawnPos}");
            }
        }
    }

    public void OnSceneLoadStart(NetworkRunner runner)
    {
        Debug.Log($"[NetWorkManager] OnSceneLoadStart");
    }
}
