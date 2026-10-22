using System.Collections.Generic;
using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;

/// <summary>
/// Quản lý trung tâm danh sách NPC_Robot, NPC_Robot_Path và NPC_Finding_Path.
/// Cung cấp API trực tiếp cho giao diện DCA Tablet và đồng bộ lệnh điều khiển qua mạng.
/// </summary>
public class NPCRobotManager : MonoBehaviour
{
    private static NPCRobotManager _instance;
    public static NPCRobotManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<NPCRobotManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    private readonly List<NPCRobot> _robots = new List<NPCRobot>();
    private readonly List<NPCRobotPath> _robotPaths = new List<NPCRobotPath>();
    private readonly List<NPCFindingPath> _findingPaths = new List<NPCFindingPath>();

    public IReadOnlyList<NPCRobot> Robots => _robots;
    public IReadOnlyList<NPCRobotPath> RobotPaths => _robotPaths;
    public IReadOnlyList<NPCFindingPath> FindingPaths => _findingPaths;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        RefreshAllLists();
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    /// <summary>
    /// Làm mới danh sách Robot và các Path trong Scene.
    /// </summary>
    public void RefreshAllLists()
    {
        _robots.Clear();
        _robots.AddRange(FindObjectsByType<NPCRobot>(FindObjectsSortMode.None));

        _robotPaths.Clear();
        _robotPaths.AddRange(FindObjectsByType<NPCRobotPath>(FindObjectsSortMode.None));

        _findingPaths.Clear();
        _findingPaths.AddRange(FindObjectsByType<NPCFindingPath>(FindObjectsSortMode.None));
    }

    public void RegisterRobot(NPCRobot robot)
    {
        if (robot != null && !_robots.Contains(robot))
        {
            _robots.Add(robot);
        }
    }

    public void UnregisterRobot(NPCRobot robot)
    {
        if (robot != null)
        {
            _robots.Remove(robot);
        }
    }

    public void RegisterPath(NPCRobotPath path)
    {
        if (path != null && !_robotPaths.Contains(path))
        {
            _robotPaths.Add(path);
        }
    }

    public void UnregisterPath(NPCRobotPath path)
    {
        if (path != null)
        {
            _robotPaths.Remove(path);
        }
    }

    public void RegisterFindingPath(NPCFindingPath path)
    {
        if (path != null && !_findingPaths.Contains(path))
        {
            _findingPaths.Add(path);
        }
    }

    public void UnregisterFindingPath(NPCFindingPath path)
    {
        if (path != null)
        {
            _findingPaths.Remove(path);
        }
    }

    /// <summary>
    /// Lấy danh sách các NPC_Robot_Path hợp lệ cho Robot cụ thể.
    /// BẮT BUỘC: Loại trừ NPC_Robot_Path mà Robot đó hiện đang đứng!
    /// Ví dụ: Có 4 path, Robot đang đứng ở Path 1 -> Chỉ trả về Path 2, 3, 4.
    /// </summary>
    public List<NPCRobotPath> GetAvailablePathsForRobot(NPCRobot robot)
    {
        List<NPCRobotPath> available = new List<NPCRobotPath>();
        if (robot == null) return available;

        if (_robotPaths.Count == 0)
        {
            RefreshAllLists();
        }

        NPCRobotPath current = robot.CurrentPath;

        for (int i = 0; i < _robotPaths.Count; i++)
        {
            NPCRobotPath p = _robotPaths[i];
            if (p == null) continue;

            // Bỏ qua path mà robot hiện đang đứng
            if (p == current) continue;

            available.Add(p);
        }

        return available;
    }

    /// <summary>
    /// Gọi từ DCA Tablet để yêu cầu chuyển path cho Robot.
    /// Xử lý tự động cả trường hợp Host/Server lẫn Client thông qua RPC.
    /// </summary>
    public void RequestAssignRobotPath(int robotIndex, int targetPathIndex)
    {
        if (robotIndex < 0 || robotIndex >= _robots.Count)
        {
            Debug.LogWarning($"[NPCRobotManager] robotIndex {robotIndex} không hợp lệ.");
            return;
        }

        NPCRobot robot = _robots[robotIndex];
        if (robot == null) return;

        List<NPCRobotPath> availablePaths = GetAvailablePathsForRobot(robot);
        if (targetPathIndex < 0 || targetPathIndex >= availablePaths.Count)
        {
            Debug.LogWarning($"[NPCRobotManager] targetPathIndex {targetPathIndex} không hợp lệ.");
            return;
        }

        NPCRobotPath targetPath = availablePaths[targetPathIndex];
        int globalPathIndex = _robotPaths.IndexOf(targetPath);

        // Kiểm tra quyền Server
        if (HasServerAuthority())
        {
            ExecuteAssignRobotPathOnServer(robotIndex, globalPathIndex);
        }
        else
        {
            // Client DCA: Gửi RPC tới Server thông qua PlayerController local
            PlayerController localPlayer = GetLocalPlayerController();
            if (localPlayer != null)
            {
                localPlayer.RPC_RequestChangeRobotPath(robotIndex, globalPathIndex);
            }
            else
            {
                // Fallback nếu chưa tìm thấy local player
                ExecuteAssignRobotPathOnServer(robotIndex, globalPathIndex);
            }
        }
    }

    /// <summary>
    /// Tìm PlayerController đại diện cho người chơi cục bộ (HasInputAuthority).
    /// </summary>
    public static PlayerController GetLocalPlayerController()
    {
        if (PlayerController.LocalPlayer != null) return PlayerController.LocalPlayer;

        PlayerController[] all = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].Object != null && all[i].Object.IsValid && all[i].HasInputAuthority)
            {
                return all[i];
            }
        }
        return null;
    }

    /// <summary>
    /// Thực thi trực tiếp trên Server để chuyển path cho Robot.
    /// </summary>
    public void ExecuteAssignRobotPathOnServer(int robotIndex, int globalPathIndex)
    {
        if (robotIndex < 0 || robotIndex >= _robots.Count) return;
        if (globalPathIndex < 0 || globalPathIndex >= _robotPaths.Count) return;

        NPCRobot robot = _robots[robotIndex];
        NPCRobotPath path = _robotPaths[globalPathIndex];

        if (robot != null && path != null)
        {
            robot.AssignNewPath(path);
            Debug.Log($"[NPCRobotManager] Đã điều động '{robot.RobotName}' chuyển sang tuyến đường '{path.PathName}' thành công!");
        }
    }

    private static bool HasServerAuthority()
    {
        NetWorkManager networkManager = NetWorkManager.Instance;
        return networkManager == null || networkManager.runner == null
            || !networkManager.runner.IsRunning || networkManager.runner.IsServer;
    }
}
