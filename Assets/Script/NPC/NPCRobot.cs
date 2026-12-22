using System.Collections.Generic;
using OUTBREAK.Core;
using OUTBREAK.Game;
using Outbreak.Game;
using Outbreak.Infected;
using TMPro;
using UnityEngine;

/// <summary>
/// AI điều khiển cho NPC_Robot:
/// - Tuần tra vòng tròn khép kín trên NPC_Robot_Path.
/// - Phát hiện Infected: Trói trong 15 giây.
/// - Bỏ qua hoàn toàn Survivor và DCA.
/// - Sau khi tấn công: Cooldown 45 giây (hiển thị đếm ngược '...s' trên đầu robot),
///   quay về waypoint gần nhất của NPC_Robot_Path cũ hoặc qua NPC_Finding_Path nếu đi quá xa.
/// - Tiếp nhận lệnh điều khiển từ DCA Tablet để chuyển sang NPC_Robot_Path khác thông qua NPC_Finding_Path.
/// </summary>
[SelectionBase]
[RequireComponent(typeof(Rigidbody))]
[AddComponentMenu("OUTBREAK/NPC/NPC Robot")]
public class NPCRobot : MonoBehaviour
{
    public enum RobotState
    {
        Patrolling,             // Đang tuần tra vòng tròn trên NPCRobotPath
        ChasingInfected,        // Đang đuổi bắt người chơi Infected
        ReturningToPath,        // Quay về path cũ sau khi tấn công
        TraversingFindingPath   // Đang đi qua NPCFindingPath (để về path cũ do quá xa, hoặc sang path mới do DCA chỉ định)
    }

    [Header("Robot Identification")]
    [Tooltip("Tên định danh của Robot (VD: Robot Alpha, Robot Beta)")]
    [SerializeField] private string robotName = "NPC_Robot";
    [SerializeField] private int robotId = 0;

    [Header("Patrol & Movement")]
    [Tooltip("Tuyến đường tuần tra hiện tại.")]
    [SerializeField] private NPCRobotPath currentPath;
    [SerializeField, Min(0.5f)] private float moveSpeed = 3.5f;
    [SerializeField, Min(0.1f)] private float rotationSpeed = 360f;
    [SerializeField, Min(0.1f)] private float arrivalDistance = 0.5f;
    [SerializeField, Min(0.1f)] private float obstacleCheckDistance = 1.0f;
    [SerializeField] private LayerMask obstacleMask = ~0;

    [Header("Detection (Infected Only)")]
    [SerializeField, Min(1f)] private float detectionRange = 12f;
    [SerializeField, Range(10f, 360f)] private float fieldOfView = 180f;
    [SerializeField] private LayerMask lineOfSightMask = ~0;
    [SerializeField, Min(0.05f)] private float targetRefreshInterval = 0.2f;

    [Header("Attack & Bind")]
    [SerializeField, Min(0.5f)] private float attackRange = 1.8f;
    [SerializeField, Min(1f)] private float bindDuration = 15f;
    [SerializeField, Min(1f)] private float cooldownDuration = 45f;

    [Header("Path Transition")]
    [Tooltip("Ngưỡng khoảng cách (m). Nếu sau khi bắt Infected mà cách path cũ xa hơn ngưỡng này, Robot sẽ đi qua NPC_Finding_Path.")]
    [SerializeField, Min(2f)] private float tooFarThreshold = 15f;
    [Tooltip("Khoảng cách tiếp cận path đích để thoát khỏi NPC_Finding_Path.")]
    [SerializeField, Min(0.5f)] private float exitFindingDistance = 5f;

    [Header("Cooldown Display (3D Text - Không dùng Canvas)")]
    [Tooltip("TextMesh 3D gắn sẵn trên đầu Robot hiển thị thời gian hồi chiêu.")]
    [SerializeField] private TextMesh cooldownTextMesh;
    [Tooltip("Hoặc TextMeshPro 3D (Mesh, không phải Canvas TMP_UGUI).")]
    [SerializeField] private TextMeshPro cooldownTextMeshPro;
    [Tooltip("Độ cao offset chữ hiển thị trên đầu Robot.")]
    [SerializeField] private float textHeightOffset = 1.8f;

    // Runtime state
    private RobotState _currentState = RobotState.Patrolling;
    private PlayerState _targetInfected;
    private float _nextTargetRefreshTime;
    private float _cooldownEndTime;
    private int _currentWaypointIndex = 0;

    // Finding Path tracking
    private NPCFindingPath _activeFindingPath;
    private int _findingWaypointIndex = 0;
    private NPCRobotPath _targetDestinationPath; // Path đích cần đến sau khi đi qua Finding Path
    private bool _isHeadingToOldPathDueToFarDistance = false;

    private Rigidbody _rb;

    public string RobotName => string.IsNullOrEmpty(robotName) ? gameObject.name : robotName;
    public int RobotId { get => robotId; set => robotId = value; }
    public NPCRobotPath CurrentPath => currentPath;
    public RobotState CurrentState => _currentState;
    public bool IsInCooldown => Time.time < _cooldownEndTime;
    public float RemainingCooldown => Mathf.Max(0f, _cooldownEndTime - Time.time);
    public bool IsHeadingToOldPathDueToFarDistance => _isHeadingToOldPathDueToFarDistance;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        if (_rb != null)
        {
            _rb.isKinematic = true; // Di chuyển AI trực tiếp để đảm bảo mượt mà
            _rb.useGravity = false;
        }

        AutoFindTextDisplay();
    }

    private void Start()
    {
        // Đăng ký vào Robot Manager nếu có
        if (NPCRobotManager.Instance != null)
        {
            NPCRobotManager.Instance.RegisterRobot(this);
        }

        // Tự động tìm path nếu chưa gán
        if (currentPath == null)
        {
            currentPath = FindNearestRobotPath();
        }

        if (currentPath != null)
        {
            _currentWaypointIndex = currentPath.GetNearestWaypointIndex(transform.position);
        }

        HideCooldownText();
    }

    private void OnDestroy()
    {
        if (NPCRobotManager.Instance != null)
        {
            NPCRobotManager.Instance.UnregisterRobot(this);
        }
    }

    private void Update()
    {
        // Cập nhật hiển thị text đếm ngược Cooldown trên đầu robot
        UpdateCooldownTextDisplay();

        // AI ra quyết định chỉ chạy trên Host/Server authority
        if (!HasServerAuthority()) return;

        switch (_currentState)
        {
            case RobotState.Patrolling:
                UpdatePatrol();
                break;

            case RobotState.ChasingInfected:
                UpdateChaseInfected();
                break;

            case RobotState.ReturningToPath:
                UpdateReturningToOldPath();
                break;

            case RobotState.TraversingFindingPath:
                UpdateTraversingFindingPath();
                break;
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    // PATROL LOGIC
    // ─────────────────────────────────────────────────────────────────────

    private void UpdatePatrol()
    {
        // 1. Quét tìm Infected nếu không trong thời gian Cooldown
        if (!IsInCooldown && Time.time >= _nextTargetRefreshTime)
        {
            _nextTargetRefreshTime = Time.time + targetRefreshInterval;
            PlayerState infected = FindVisibleInfectedTarget();
            if (infected != null)
            {
                _targetInfected = infected;
                _currentState = RobotState.ChasingInfected;
                return;
            }
        }

        // 2. Di chuyển tuần hoàn trên NPCRobotPath
        if (currentPath == null || currentPath.WaypointCount == 0) return;

        Vector3 targetWaypointPos = currentPath.GetWaypointPosition(_currentWaypointIndex);
        MoveTowardsPosition(targetWaypointPos);

        if (HorizontalDistanceTo(targetWaypointPos) <= arrivalDistance)
        {
            _currentWaypointIndex = currentPath.GetNextWaypointIndex(_currentWaypointIndex);
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    // CHASE & BIND INFECTED
    // ─────────────────────────────────────────────────────────────────────

    private void UpdateChaseInfected()
    {
        // Nếu mục tiêu mất hoặc không còn hợp lệ -> quay về path
        if (_targetInfected == null || !IsValidInfectedTarget(_targetInfected))
        {
            _targetInfected = null;
            ReturnToOldPathAfterCombat();
            return;
        }

        Vector3 targetPos = _targetInfected.transform.position;
        MoveTowardsPosition(targetPos);

        float distance = HorizontalDistanceTo(targetPos);

        // Khi tiếp cận trong tầm đánh -> Trói 15 giây
        if (distance <= attackRange)
        {
            ExecuteBindInfected(_targetInfected);
        }
    }

    private void ExecuteBindInfected(PlayerState infected)
    {
        InfectedController infectedController = infected.GetComponent<InfectedController>();
        if (infectedController != null)
        {
            // Trói trong 15 giây
            infectedController.ApplyNPCDetention(bindDuration);
            StunVFX.Show(infectedController, bindDuration);
            Debug.Log($"[NPCRobot] '{RobotName}' đã trói Infected '{infected.name}' trong {bindDuration}s!", this);
        }

        // Bắt đầu Cooldown 20 giây
        _cooldownEndTime = Time.time + cooldownDuration;
        _targetInfected = null;

        // Quay về path cũ
        ReturnToOldPathAfterCombat();
    }

    private void ReturnToOldPathAfterCombat()
    {
        if (currentPath == null)
        {
            currentPath = FindNearestRobotPath();
        }

        if (currentPath == null)
        {
            _currentState = RobotState.Patrolling;
            return;
        }

        int nearestWpIndex = currentPath.GetNearestWaypointIndex(transform.position);
        Vector3 nearestWpPos = currentPath.GetWaypointPosition(nearestWpIndex);
        float distanceToPath = HorizontalDistanceTo(nearestWpPos);

        // Nếu đi quá xa (> tooFarThreshold) -> Dùng NPCFindingPath trung gian
        if (distanceToPath > tooFarThreshold)
        {
            NPCFindingPath findingPath = FindNearestFindingPath();
            if (findingPath != null && findingPath.WaypointCount > 0)
            {
                _activeFindingPath = findingPath;
                _findingWaypointIndex = findingPath.GetNearestWaypointIndex(transform.position);
                _targetDestinationPath = currentPath;
                _isHeadingToOldPathDueToFarDistance = true;
                _currentState = RobotState.TraversingFindingPath;
                Debug.Log($"[NPCRobot] '{RobotName}' đi quá xa ({distanceToPath:F1}m > {tooFarThreshold}m), vào NPCFindingPath '{findingPath.PathName}' để quay về '{currentPath.PathName}'.", this);
                return;
            }
        }

        // Khoảng cách bình thường -> Quay thẳng về waypoint gần nhất của path cũ
        _currentWaypointIndex = nearestWpIndex;
        _currentState = RobotState.ReturningToPath;
        Debug.Log($"[NPCRobot] '{RobotName}' trở lại NPC_Robot_Path cũ '{currentPath.PathName}' tại waypoint #{_currentWaypointIndex}.", this);
    }

    private void UpdateReturningToOldPath()
    {
        if (currentPath == null)
        {
            _currentState = RobotState.Patrolling;
            return;
        }

        Vector3 targetWp = currentPath.GetWaypointPosition(_currentWaypointIndex);
        MoveTowardsPosition(targetWp);

        if (HorizontalDistanceTo(targetWp) <= arrivalDistance)
        {
            // Đã về đến waypoint của path cũ -> Bắt đầu tuần tra vòng tròn tiếp
            _currentWaypointIndex = currentPath.GetNextWaypointIndex(_currentWaypointIndex);
            _currentState = RobotState.Patrolling;
            Debug.Log($"[NPCRobot] '{RobotName}' đã về đến path '{currentPath.PathName}', tiếp tục tuần tra.", this);
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    // FINDING PATH TRAVERSAL (Chuyển path hoặc quay về do quá xa)
    // ─────────────────────────────────────────────────────────────────────

    private void UpdateTraversingFindingPath()
    {
        if (_activeFindingPath == null || _activeFindingPath.WaypointCount == 0)
        {
            ExitFindingPath();
            return;
        }

        Vector3 targetWpPos = _activeFindingPath.GetWaypointPosition(_findingWaypointIndex);
        MoveTowardsPosition(targetWpPos);

        if (HorizontalDistanceTo(targetWpPos) <= arrivalDistance)
        {
            // Di chuyển sang waypoint tiếp theo (tự động quay vòng lặp nếu path bật isClosedLoop)
            _findingWaypointIndex = _activeFindingPath.GetNextWaypointIndex(_findingWaypointIndex);

            // Kiểm tra đã đủ gần path đích chưa
            if (_targetDestinationPath != null)
            {
                int targetNearestWp = _targetDestinationPath.GetNearestWaypointIndex(transform.position);
                Vector3 targetPos = _targetDestinationPath.GetWaypointPosition(targetNearestWp);
                float distToTarget = HorizontalDistanceTo(targetPos);

                if (distToTarget <= exitFindingDistance)
                {
                    ExitFindingPath();
                    return;
                }
            }
            else
            {
                ExitFindingPath();
                return;
            }
        }
    }

    private void ExitFindingPath()
    {
        if (_targetDestinationPath != null)
        {
            currentPath = _targetDestinationPath;
            _currentWaypointIndex = currentPath.GetNearestWaypointIndex(transform.position);
            Debug.Log($"[NPCRobot] '{RobotName}' đã đến path '{currentPath.PathName}' (waypoint #{_currentWaypointIndex}), chuyển sang tuần tra.", this);
        }

        _activeFindingPath = null;
        _targetDestinationPath = null;
        _isHeadingToOldPathDueToFarDistance = false;
        _currentState = RobotState.Patrolling;
    }

    /// <summary>
    /// DCA Tablet ra lệnh chuyển sang NPC_Robot_Path khác.
    /// Robot sẽ tìm NPC_Finding_Path gần nhất để chuyển giao.
    /// </summary>
    public bool AssignNewPath(NPCRobotPath newPath)
    {
        if (newPath == null || newPath == currentPath)
        {
            Debug.LogWarning($"[NPCRobot] Không thể gán path null hoặc trùng với path hiện tại của '{RobotName}'.");
            return false;
        }

        _targetDestinationPath = newPath;

        NPCFindingPath findingPath = FindNearestFindingPath();
        if (findingPath != null && findingPath.WaypointCount > 0)
        {
            _activeFindingPath = findingPath;
            _findingWaypointIndex = findingPath.GetNearestWaypointIndex(transform.position);
            _isHeadingToOldPathDueToFarDistance = false;
            _currentState = RobotState.TraversingFindingPath;
            Debug.Log($"[NPCRobot] DCA điều khiển '{RobotName}': Vào NPCFindingPath '{findingPath.PathName}' để chuyển sang '{newPath.PathName}'.", this);
        }
        else
        {
            // Không có Finding Path trong Scene -> Đi thẳng đến path mới
            currentPath = newPath;
            _currentWaypointIndex = newPath.GetNearestWaypointIndex(transform.position);
            _currentState = RobotState.ReturningToPath;
            Debug.Log($"[NPCRobot] Không tìm thấy Finding Path, '{RobotName}' đi thẳng đến path mới '{newPath.PathName}'.", this);
        }

        return true;
    }

    // ─────────────────────────────────────────────────────────────────────
    // TARGET DETECTION (CHỈ INFECTED - BỎ QUA SURVIVOR & DCA)
    // ─────────────────────────────────────────────────────────────────────

    private PlayerState FindVisibleInfectedTarget()
    {
        PlayerState bestInfected = null;
        float closestSqr = detectionRange * detectionRange;

        var allPlayers = PlayerState.AllPlayers;
        if (allPlayers == null) return null;

        for (int i = 0; i < allPlayers.Count; i++)
        {
            PlayerState candidate = allPlayers[i];
            if (!IsValidInfectedTarget(candidate)) continue;

            Vector3 offset = candidate.transform.position - transform.position;
            offset.y = 0f;
            float sqrDist = offset.sqrMagnitude;

            if (sqrDist > closestSqr) continue;
            if (!HasLineOfSight(candidate, offset)) continue;

            bestInfected = candidate;
            closestSqr = sqrDist;
        }

        return bestInfected;
    }

    private bool IsValidInfectedTarget(PlayerState candidate)
    {
        if (candidate == null || !candidate.gameObject.activeInHierarchy) return false;
        if (!candidate.IsNetworkReady || candidate.Object == null || !candidate.Object.IsValid) return false;

        // Bỏ qua nếu bị gục ngã
        if (candidate.IsIncapacitated) return false;

        // QUY TẮC CỐT LÕI: Chỉ tấn công người chơi Infected!
        // Nếu là Survivor hoặc DCA -> BỎ QUA HOÀN TOÀN
        if (candidate.CurrentRole != PlayerRole.Infected)
        {
            return false;
        }

        // Bỏ qua nếu Infected đang bị choáng/trói
        InfectedController infectedController = candidate.GetComponent<InfectedController>();
        if (infectedController != null && infectedController.IsStunned)
        {
            return false;
        }

        return true;
    }

    private bool HasLineOfSight(PlayerState candidate, Vector3 flatOffset)
    {
        float distance = flatOffset.magnitude;
        if (distance <= 0.05f) return true;

        if (Vector3.Angle(transform.forward, flatOffset / distance) > fieldOfView * 0.5f)
            return false;

        Vector3 origin = transform.position + Vector3.up * 0.8f;
        Vector3 target = candidate.transform.position + Vector3.up * 0.8f;
        Vector3 ray = target - origin;

        if (Physics.Raycast(origin, ray.normalized, out RaycastHit hit, ray.magnitude, lineOfSightMask, QueryTriggerInteraction.Ignore))
        {
            return hit.transform == candidate.transform || hit.transform.IsChildOf(candidate.transform);
        }

        return true;
    }

    // ─────────────────────────────────────────────────────────────────────
    // MOVEMENT & OBSTACLE AVOIDANCE
    // ─────────────────────────────────────────────────────────────────────

    private void MoveTowardsPosition(Vector3 targetWorldPos)
    {
        Vector3 direction = targetWorldPos - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f) return;

        Vector3 moveDir = direction.normalized;

        // Kiểm tra vật cản phía trước và né nhẹ nếu gặp vật cản
        if (Physics.Raycast(transform.position + Vector3.up * 0.5f, moveDir, out RaycastHit hit, obstacleCheckDistance, obstacleMask, QueryTriggerInteraction.Ignore))
        {
            Vector3 right = Vector3.Cross(Vector3.up, moveDir);
            moveDir = (moveDir + right * 0.6f).normalized;
        }

        // Xoay mặt mượt mà
        Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);

        // Di chuyển vị trí
        transform.position += moveDir * (moveSpeed * Time.deltaTime);
    }

    private float HorizontalDistanceTo(Vector3 point)
    {
        Vector3 offset = point - transform.position;
        offset.y = 0f;
        return offset.magnitude;
    }

    // ─────────────────────────────────────────────────────────────────────
    // COOLDOWN DISPLAY (3D TEXT - TUYỆT ĐỐI KHÔNG TẠO CANVAS BẰNG CODE)
    // ─────────────────────────────────────────────────────────────────────

    private void AutoFindTextDisplay()
    {
        if (cooldownTextMesh == null)
            cooldownTextMesh = GetComponentInChildren<TextMesh>(true);

        if (cooldownTextMeshPro == null)
            cooldownTextMeshPro = GetComponentInChildren<TextMeshPro>(true);
    }

    private Camera _cachedMainCamera;
    private int _lastCooldownSeconds = -1;
    private string _cachedCooldownText;

    private void UpdateCooldownTextDisplay()
    {
        if (IsInCooldown)
        {
            int remainingSeconds = Mathf.CeilToInt(RemainingCooldown);
            bool textChanged = remainingSeconds != _lastCooldownSeconds || _cachedCooldownText == null;
            if (textChanged)
            {
                _lastCooldownSeconds = remainingSeconds;
                _cachedCooldownText = $"{remainingSeconds}s";
            }

            if (cooldownTextMesh != null)
            {
                if (!cooldownTextMesh.gameObject.activeSelf) cooldownTextMesh.gameObject.SetActive(true);
                if (textChanged) cooldownTextMesh.text = _cachedCooldownText;
                BillboardObject(cooldownTextMesh.transform);
            }

            if (cooldownTextMeshPro != null)
            {
                if (!cooldownTextMeshPro.gameObject.activeSelf) cooldownTextMeshPro.gameObject.SetActive(true);
                if (textChanged) cooldownTextMeshPro.text = _cachedCooldownText;
                BillboardObject(cooldownTextMeshPro.transform);
            }
        }
        else
        {
            _lastCooldownSeconds = -1;
            HideCooldownText();
        }
    }

    private void BillboardObject(Transform t)
    {
        Camera mainCam = _cachedMainCamera != null && _cachedMainCamera.isActiveAndEnabled
            ? _cachedMainCamera
            : (_cachedMainCamera = Camera.main);
        if (mainCam != null && t != null)
        {
            t.rotation = Quaternion.LookRotation(t.position - mainCam.transform.position);
        }
    }

    private void HideCooldownText()
    {
        if (cooldownTextMesh != null && cooldownTextMesh.gameObject.activeSelf)
            cooldownTextMesh.gameObject.SetActive(false);

        if (cooldownTextMeshPro != null && cooldownTextMeshPro.gameObject.activeSelf)
            cooldownTextMeshPro.gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────
    // UTILITIES & AUTHORITY
    // ─────────────────────────────────────────────────────────────────────

    private static bool HasServerAuthority()
    {
        NetWorkManager networkManager = NetWorkManager.Instance;
        return networkManager == null || networkManager.runner == null
            || !networkManager.runner.IsRunning || networkManager.runner.IsServer;
    }

    private NPCRobotPath FindNearestRobotPath()
    {
        NPCRobotPath[] all = FindObjectsByType<NPCRobotPath>(FindObjectsSortMode.None);
        if (all == null || all.Length == 0) return null;

        NPCRobotPath nearest = null;
        float minSqr = float.MaxValue;

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null || all[i].WaypointCount == 0) continue;
            int idx = all[i].GetNearestWaypointIndex(transform.position);
            Vector3 pos = all[i].GetWaypointPosition(idx);
            float sqr = (pos - transform.position).sqrMagnitude;
            if (sqr < minSqr)
            {
                minSqr = sqr;
                nearest = all[i];
            }
        }

        return nearest;
    }

    private NPCFindingPath FindNearestFindingPath()
    {
        NPCFindingPath[] all = FindObjectsByType<NPCFindingPath>(FindObjectsSortMode.None);
        if (all == null || all.Length == 0) return null;

        NPCFindingPath nearest = null;
        float minSqr = float.MaxValue;

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null || all[i].WaypointCount == 0) continue;
            int idx = all[i].GetNearestWaypointIndex(transform.position);
            Vector3 pos = all[i].GetWaypointPosition(idx);
            float sqr = (pos - transform.position).sqrMagnitude;
            if (sqr < minSqr)
            {
                minSqr = sqr;
                nearest = all[i];
            }
        }

        return nearest;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

#if UNITY_EDITOR
        if (Application.isPlaying && IsInCooldown)
        {
            UnityEditor.Handles.color = Color.red;
            UnityEditor.Handles.Label(transform.position + Vector3.up * textHeightOffset,
                $"[COOLDOWN]: {Mathf.CeilToInt(RemainingCooldown)}s");
        }
#endif
    }
}
