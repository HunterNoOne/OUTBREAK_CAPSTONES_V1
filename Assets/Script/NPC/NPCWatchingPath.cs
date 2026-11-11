using System.Collections.Generic;
using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;

/// <summary>
/// Điều khiển đường đi cho NPC cube tấn công. Script này không tự tạo NPC hoặc
/// chỉnh sửa Scene: gắn nó lên khối NPC đã có và gán các waypoint nếu cần.
///
/// NPC_Attack_Cube được đặt từ menu OUTBREAK/NPC trong Editor, sau đó tuần tra
/// quanh map và phản ứng với người chơi trong tầm nhìn.
/// </summary>
[SelectionBase]
public class NPCWatchingPath : MonoBehaviour
{
    public enum MovementMode { Patrol, DCACommand, FollowDCA, CombatChase, Escorting, Departing }

    [Header("Autonomous patrol")]
    [Tooltip("Các điểm NPC tự đi qua. Nếu để trống, các Transform con trực tiếp sẽ được dùng làm waypoint.")]
    [SerializeField] private List<Transform> watchPoints = new List<Transform>();
    [SerializeField, Min(0.1f)] private float moveSpeed = 3.5f;
    [SerializeField, Min(0.05f)] private float arrivalDistance = 0.45f;
    [SerializeField, Min(0f)] private float waitAtPointSeconds = 0.75f;
    [SerializeField] private bool loopPath = true;
    [SerializeField, Min(0f)] private float rotationSpeed = 360f;

    [Header("Collision avoidance")]
    [Tooltip("Layer vật cản NPC không được đi xuyên qua. Để Everything nếu tường dùng layer Default.")]
    [SerializeField] private LayerMask obstacleMask = ~0;
    [Tooltip("Khoảng hở nhỏ giữ NPC đứng trước bề mặt vật cản.")]
    [SerializeField, Min(0f)] private float collisionSkinWidth = 0.15f;
    [Tooltip("Chiều cao bước chân (m): Bỏ qua va chạm với sàn và vật cản/props thấp bên dưới độ cao này")]
    [SerializeField, Min(0f)] private float stepOffset = 0.35f;

    [Header("DCA command")]
    [Tooltip("Khi bật, NPC sẽ đi theo DCA đã được chỉ định sau khi hết lệnh di chuyển.")]
    [SerializeField] private bool followCommanderAfterCommand;
    [SerializeField, Min(0.1f)] private float commanderFollowDistance = 2f;

    private int _waypointIndex;
    private int _pathDirection = 1;
    private float _waitTimer;
    private readonly List<Vector3> _runtimePatrolPoints = new List<Vector3>();
    private int _runtimePatrolIndex;
    private Vector3 _commandDestination;
    private Vector3 _combatDestination;
    private Vector3 _escortDestination;
    private Vector3 _departureDestination;
    private float _despawnAtTime = -1f;
    private bool _hasCommandDestination;
    private bool _hasCombatDestination;
    private bool _hasEscortDestination;
    private PlayerState _commander;
    private Collider _movementCollider;
    private readonly RaycastHit[] _collisionHits = new RaycastHit[16];
    private bool _isRouteMarker;
    private bool _phaseThroughWalls;
    private float _speedMultiplier = 1f;

    public MovementMode CurrentMode { get; private set; } = MovementMode.Patrol;
    public PlayerState Commander => _commander;
    public Vector3 CurrentDestination { get; private set; }

    /// <summary>Bật tuần tra tự tạo quanh map cho NPC được đặt bằng menu Editor.</summary>
    public void EnableMapPatrol()
    {
        followCommanderAfterCommand = false;
        _hasCommandDestination = false;
        _hasCombatDestination = false;
        CreateMapPatrolRoute();
        CurrentMode = MovementMode.Patrol;
    }

    /// <summary>
    /// Gán route thủ công cho NPC. Route này được ưu tiên hơn tuyến tự sinh quanh map.
    /// </summary>
    public void SetPatrolRoute(Transform routeRoot)
    {
        watchPoints.Clear();
        if (routeRoot != null)
        {
            NPCWatchingPath marker = routeRoot.GetComponent<NPCWatchingPath>();
            if (marker != null && marker != this)
                marker.CopyWatchPointsInto(watchPoints);

            if (watchPoints.Count == 0)
            {
                foreach (Transform point in routeRoot)
                    if (point != null) watchPoints.Add(point);
            }
        }

        _waypointIndex = 0;
        _pathDirection = 1;
        _waitTimer = 0f;
        if (watchPoints.Count > 0) CurrentMode = MovementMode.Patrol;
    }

    /// <summary>Tạo 4 waypoint cho object NPC_AttackCube_Path. Không dùng NPCPatrolPath.</summary>
    public void GenerateRectangleWatchPoints(Vector3 center, float width, float length)
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child == null) continue;
            if (Application.isPlaying) Destroy(child.gameObject);
            else DestroyImmediate(child.gameObject);
        }

        watchPoints.Clear();
        float hx = width * 0.5f;
        float hz = length * 0.5f;
        Vector3[] corners =
        {
            center + new Vector3(-hx, 0f, -hz),
            center + new Vector3(hx, 0f, -hz),
            center + new Vector3(hx, 0f, hz),
            center + new Vector3(-hx, 0f, hz)
        };

        for (int i = 0; i < corners.Length; i++)
        {
            GameObject waypoint = new GameObject($"Waypoint_{i + 1}");
            waypoint.transform.SetParent(transform);
            waypoint.transform.position = corners[i];
            watchPoints.Add(waypoint.transform);
        }
    }

    public void CopyWatchPointsInto(List<Transform> dest)
    {
        if (dest == null) return;
        CollectChildWaypointsIfEmpty();
        for (int i = 0; i < watchPoints.Count; i++)
        {
            if (watchPoints[i] != null && !dest.Contains(watchPoints[i]))
                dest.Add(watchPoints[i]);
        }
    }

    /// <summary>
    /// Sau khi tấn công: tuần tra tiếp trên route mới (hoặc cùng route nhưng điểm/hướng khác).
    /// Không despawn và không chọn lại đúng waypoint đang đi.
    /// </summary>
    public void ContinuePatrolOnDifferentRoad(bool routeAlreadyChanged)
    {
        _hasCombatDestination = false;
        _hasEscortDestination = false;
        _hasCommandDestination = false;
        _despawnAtTime = -1f;
        _waitTimer = 0f;
        _speedMultiplier = 1f;
        CurrentMode = MovementMode.Patrol;
        _pathDirection = Random.value < 0.5f ? -1 : 1;

        int count = watchPoints.Count > 0 ? watchPoints.Count : _runtimePatrolPoints.Count;
        if (count <= 1) return;

        int current = watchPoints.Count > 0 ? _waypointIndex : _runtimePatrolIndex;
        int nextIndex;
        if (routeAlreadyChanged)
        {
            nextIndex = Random.Range(0, count);
        }
        else
        {
            nextIndex = Random.Range(0, count - 1);
            if (nextIndex >= current) nextIndex++;
        }

        if (watchPoints.Count > 0) _waypointIndex = nextIndex;
        else _runtimePatrolIndex = nextIndex;
    }

    public void SetEscortDestination(Vector3 destination)
    {
        _escortDestination = destination;
        _hasEscortDestination = true;
        _hasCombatDestination = false;
        CurrentMode = MovementMode.Escorting;
    }

    /// <summary>Hệ số nhân lên tốc độ tuần tra của chính NPC_Attack_Cube (1 = bình thường).</summary>
    public void SetSpeedMultiplier(float multiplier)
    {
        _speedMultiplier = Mathf.Max(0.01f, multiplier);
    }

    public bool HasReachedPoint(Vector3 point)
    {
        Vector3 offset = point - transform.position;
        offset.y = 0f;
        return offset.magnitude <= arrivalDistance * 1.75f;
    }

    /// <summary>
    /// NPC rời khu vực sau một lần chạm trán: không quay lại patrol và tự hủy sau khi đi ra.
    /// </summary>
    public void LeaveMapAndDespawn(Vector3 encounterPosition, float despawnAfterSeconds = 4f)
    {
        Vector3 direction = transform.position - encounterPosition;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) direction = transform.forward;
        direction.Normalize();

        _hasCombatDestination = false;
        _hasCommandDestination = false;
        _departureDestination = transform.position + direction * 20f;
        _despawnAtTime = Time.time + Mathf.Max(0.1f, despawnAfterSeconds);
        CurrentMode = MovementMode.Departing;
    }

    private void Awake()
    {
        _movementCollider = GetComponent<Collider>();
        // _isRouteMarker = true khi object này là đường đi (marker), không phải NPC thật.
        // Route marker mới xuyên tường; NPC_Attack_Cube thật phải bị cản bởi tường.
        _isRouteMarker = GetComponent<NPCCubeAttack>() == null;
        _phaseThroughWalls = _isRouteMarker;   // Route marker xuyên tường; NPC thật KHÔNG xuyên tường.
        if (_phaseThroughWalls)
        {
            if (_movementCollider != null)
                _movementCollider.isTrigger = true;
            Rigidbody body = GetComponent<Rigidbody>();
            if (body != null)
            {
                body.isKinematic = true;
                body.detectCollisions = false;
            }
        }
        CollectChildWaypointsIfEmpty();
    }

    private void Update()
    {
        if (_isRouteMarker) return;
        if (_despawnAtTime > 0f && Time.time >= _despawnAtTime)
        {
            Destroy(gameObject);
            return;
        }
        UpdateMovement(Time.deltaTime);
    }

    /// <summary>
    /// Gọi ngay sau khi NPC được Instantiate để gắn DCA chỉ huy và cho NPC tuần tra
    /// map khi chưa phát hiện Survivor hoặc Infected.
    /// </summary>
    public void InitializeAsSpawnedNPC(PlayerState dcaCommander)
    {
        if (dcaCommander != null)
        {
            _commander = dcaCommander;
            followCommanderAfterCommand = false;         // NPC spawn tuần tra, không bám theo DCA
            _hasCommandDestination = false;
            _hasCombatDestination = false;
            CreateMapPatrolRoute();
            CurrentMode = MovementMode.Patrol;
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    // PUBLIC API — DCA ra lệnh cho NPC
    // ─────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Cho DCA nhận quyền gửi lệnh đến NPC. Trả về false nếu người gọi không phải DCA.
    /// Có thể gọi từ UnityEvent của bảng điều khiển DCA mà không cần sửa các script khác.
    /// </summary>
    public bool AssignDCACommander(PlayerState dcaCommander)
    {
        if (!IsValidDCA(dcaCommander)) return false;
        _commander = dcaCommander;
        return true;
    }

    /// <summary>Ra lệnh NPC đi đến một tọa độ. Chỉ DCA đã được gán mới có quyền gọi.</summary>
    public bool TryCommandMove(PlayerState dcaCommander, Vector3 destination)
    {
        if (!IsValidDCA(dcaCommander)) return false;

        _commander = dcaCommander;
        _commandDestination = destination;
        _hasCommandDestination = true;
        _hasCombatDestination = false;
        CurrentMode = MovementMode.DCACommand;
        return true;
    }

    /// <summary>Yêu cầu NPC theo sau DCA đã được gán.</summary>
    public bool TryFollowDCA(PlayerState dcaCommander)
    {
        if (!AssignDCACommander(dcaCommander)) return false;
        _hasCommandDestination = false;
        if (!_hasCombatDestination) CurrentMode = MovementMode.FollowDCA;
        return true;
    }

    /// <summary>Hủy lệnh của DCA và quay lại tự tuần tra.</summary>
    public void ResumeAutonomousPatrol()
    {
        _hasCommandDestination = false;
        if (!_hasCombatDestination) CurrentMode = MovementMode.Patrol;
    }

    /// <summary>Được NPCCubeAttack dùng khi đã phát hiện mục tiêu.</summary>
    public void SetCombatDestination(Vector3 destination)
    {
        _combatDestination = destination;
        _hasCombatDestination = true;
        CurrentMode = MovementMode.CombatChase;
    }

    /// <summary>Được NPCCubeAttack gọi khi không còn mục tiêu nhìn thấy.</summary>
    public void ClearCombatDestination()
    {
        _hasCombatDestination = false;
        CurrentMode = _hasCommandDestination
            ? MovementMode.DCACommand
            : (_commander != null && followCommanderAfterCommand ? MovementMode.FollowDCA : MovementMode.Patrol);
    }

    private void UpdateMovement(float deltaTime)
    {
        switch (CurrentMode)
        {
            case MovementMode.CombatChase:
                if (_hasCombatDestination) MoveTowards(_combatDestination, deltaTime);
                break;
            case MovementMode.Escorting:
                if (_hasEscortDestination) MoveTowards(_escortDestination, deltaTime);
                break;
            case MovementMode.Departing:
                MoveTowards(_departureDestination, deltaTime);
                break;
            case MovementMode.DCACommand:
                if (!_hasCommandDestination || MoveTowards(_commandDestination, deltaTime))
                {
                    _hasCommandDestination = false;
                    CurrentMode = _commander != null && followCommanderAfterCommand
                        ? MovementMode.FollowDCA : MovementMode.Patrol;
                }
                break;
            case MovementMode.FollowDCA:
                if (_commander == null || !_commander.gameObject.activeInHierarchy)
                {
                    CurrentMode = MovementMode.Patrol;
                    break;
                }
                Vector3 offset = transform.position - _commander.transform.position;
                offset.y = 0f;
                Vector3 followPoint = _commander.transform.position;
                if (offset.sqrMagnitude > 0.001f)
                    followPoint += offset.normalized * commanderFollowDistance;
                MoveTowards(followPoint, deltaTime);
                break;
            default:
                UpdatePatrol(deltaTime);
                break;
        }
    }

    private void UpdatePatrol(float deltaTime)
    {
        CollectChildWaypointsIfEmpty();
        if (watchPoints.Count == 0 && _runtimePatrolPoints.Count > 0)
        {
            UpdateRuntimePatrol(deltaTime);
            return;
        }
        if (watchPoints.Count == 0 || _waypointIndex >= watchPoints.Count) return;

        Transform waypoint = watchPoints[_waypointIndex];
        if (waypoint == null)
        {
            watchPoints.RemoveAt(_waypointIndex);
            if (_waypointIndex >= watchPoints.Count) _waypointIndex = 0;
            return;
        }
        if (_waitTimer > 0f)
        {
            _waitTimer -= deltaTime;
            return;
        }
        if (MoveTowards(waypoint.position, deltaTime))
        {
            _waitTimer = waitAtPointSeconds;
            AdvanceWaypoint();
        }
    }

    private bool MoveTowards(Vector3 target, float deltaTime)
    {
        target.y = transform.position.y;
        CurrentDestination = target;
        Vector3 toTarget = target - transform.position;
        float distance = toTarget.magnitude;
        if (distance <= arrivalDistance) return true;

        Vector3 direction = toTarget / distance;
        float requestedStep = Mathf.Min(moveSpeed * _speedMultiplier * deltaTime, distance);
        if (_phaseThroughWalls)
        {
            transform.position += direction * requestedStep;
        }
        else
        {
            float allowedStep = GetUnobstructedStep(direction, requestedStep, out Vector3 wallNormal);
            if (allowedStep > 0.001f)
            {
                transform.position += direction * allowedStep;
            }
            else if (wallNormal != Vector3.zero)
            {
                Vector3 slideDir = Vector3.ProjectOnPlane(direction, wallNormal).normalized;
                slideDir.y = 0;
                if (slideDir.sqrMagnitude > 0.01f)
                {
                    float slideStep = GetUnobstructedStep(slideDir, requestedStep * 0.8f, out _);
                    if (slideStep > 0.001f)
                        transform.position += slideDir * slideStep;
                }
            }
        }
        if (rotationSpeed > 0f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * deltaTime);
        }
        return false;
    }

    private void UpdateRuntimePatrol(float deltaTime)
    {
        if (_runtimePatrolIndex >= _runtimePatrolPoints.Count) _runtimePatrolIndex = 0;
        if (_waitTimer > 0f)
        {
            _waitTimer -= deltaTime;
            return;
        }

        if (!MoveTowards(_runtimePatrolPoints[_runtimePatrolIndex], deltaTime)) return;
        _waitTimer = waitAtPointSeconds;
        _runtimePatrolIndex += _pathDirection;
        int count = _runtimePatrolPoints.Count;
        if (count <= 0) return;
        if (_runtimePatrolIndex >= count) _runtimePatrolIndex = 0;
        else if (_runtimePatrolIndex < 0) _runtimePatrolIndex = count - 1;
    }

    /// <summary>Tạo 8 mốc tuần tra nằm trong biên map để NPC DCA đi khắp khu vực.</summary>
    private void CreateMapPatrolRoute()
    {
        _runtimePatrolPoints.Clear();
        _runtimePatrolIndex = 0;

        Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        if (renderers.Length == 0) return;

        // Chỉ lấy renderer lớn (sàn/tòa nhà map), bỏ các renderer nhỏ của player, UI và NPC.
        bool foundMapBounds = false;
        Bounds mapBounds = default;
        foreach (Renderer renderer in renderers)
        {
            if (!renderer.gameObject.activeInHierarchy) continue;
            Bounds bounds = renderer.bounds;
            if (bounds.size.x * bounds.size.z < 100f) continue;

            if (!foundMapBounds)
            {
                mapBounds = bounds;
                foundMapBounds = true;
            }
            else mapBounds.Encapsulate(bounds);
        }
        if (!foundMapBounds) return;

        Vector3 center = mapBounds.center;
        center.y = transform.position.y;
        float halfX = Mathf.Max(4f, mapBounds.size.x * 0.35f);
        float halfZ = Mathf.Max(4f, mapBounds.size.z * 0.35f);
        Vector3[] route =
        {
            center + new Vector3(-halfX, 0f, -halfZ * 0.5f),
            center + new Vector3(-halfX * 0.5f, 0f, -halfZ),
            center + new Vector3(halfX * 0.5f, 0f, -halfZ),
            center + new Vector3(halfX, 0f, -halfZ * 0.5f),
            center + new Vector3(halfX, 0f, halfZ * 0.5f),
            center + new Vector3(halfX * 0.5f, 0f, halfZ),
            center + new Vector3(-halfX * 0.5f, 0f, halfZ),
            center + new Vector3(-halfX, 0f, halfZ * 0.5f)
        };
        _runtimePatrolPoints.AddRange(route);
    }

    /// <summary>
    /// Quét thể tích collider của NPC theo hướng di chuyển trước khi cập nhật vị trí.
    /// Bỏ qua sàn nhà, vật cản thấp bên dưới stepOffset và các MeshCollider không phải tường.
    /// </summary>
    private float GetUnobstructedStep(Vector3 direction, float requestedStep, out Vector3 hitWallNormal)
    {
        hitWallNormal = Vector3.zero;
        if (_movementCollider == null || requestedStep <= 0f) return requestedStep;

        // BoxCastNonAlloc requires a unit-length direction; skip the cast if the
        // vector is degenerate (e.g. ProjectOnPlane result that collapsed to zero).
        direction = direction.normalized;
        if (direction.sqrMagnitude < 0.9f) return requestedStep;

        Bounds bounds = _movementCollider.bounds;
        float clearance = Mathf.Clamp(stepOffset, 0.1f, bounds.size.y * 0.8f);
        float sweepHeight = Mathf.Max(0.2f, bounds.size.y - clearance);

        Vector3 sweepCenter = new Vector3(
            bounds.center.x,
            bounds.min.y + clearance + (sweepHeight * 0.5f),
            bounds.center.z
        );

        Vector3 sweepHalfExtents = new Vector3(
            bounds.extents.x * 0.75f,
            sweepHeight * 0.5f,
            bounds.extents.z * 0.75f
        );

        int hitCount = Physics.BoxCastNonAlloc(
            sweepCenter,
            sweepHalfExtents,
            direction,
            _collisionHits,
            transform.rotation,
            requestedStep + collisionSkinWidth,
            obstacleMask,
            QueryTriggerInteraction.Ignore);

        float allowedStep = requestedStep;
        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = _collisionHits[i];
            if (!IsWallObstacle(hit.collider, hit)) continue;
            float safeDist = Mathf.Max(0f, hit.distance - collisionSkinWidth);
            if (safeDist < allowedStep)
            {
                allowedStep = safeDist;
                hitWallNormal = hit.normal;
            }
        }

        // Multi-Raycast bổ trợ tầm ngực và hai bên hông
        Vector3 forward = direction.normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        float rayCheckDist = requestedStep + collisionSkinWidth + 0.1f;

        Vector3[] rayOrigins = new Vector3[]
        {
            transform.position + Vector3.up * 0.6f,
            transform.position + Vector3.up * 0.6f - right * 0.3f,
            transform.position + Vector3.up * 0.6f + right * 0.3f,
            transform.position + Vector3.up * 0.95f,
            transform.position + Vector3.up * (stepOffset + 0.05f)
        };

        for (int r = 0; r < rayOrigins.Length; r++)
        {
            if (Physics.Raycast(rayOrigins[r], forward, out RaycastHit rayHit, rayCheckDist, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                if (!IsWallObstacle(rayHit.collider, rayHit)) continue;
                float safeDist = Mathf.Max(0f, rayHit.distance - collisionSkinWidth);
                if (safeDist < allowedStep)
                {
                    allowedStep = safeDist;
                    hitWallNormal = rayHit.normal;
                }
            }
        }

        return allowedStep;
    }

    private bool IsWallObstacle(Collider hitCol, RaycastHit hit)
    {
        if (hitCol == null) return false;

        Transform other = hitCol.transform;
        if (other == transform || other.IsChildOf(transform) || transform.IsChildOf(other))
            return false;
        if (hitCol.isTrigger) return false;

        // Người chơi là mục tiêu, không phải tường; NPC vẫn phải đến trong attack range.
        if (hitCol.GetComponentInParent<PlayerState>() != null || hitCol.GetComponentInParent<PlayerController>() != null)
            return false;

        string colName = hitCol.name.ToLower();
        string rootName = hitCol.transform.root.name.ToLower();

        // 1. Sàn nhà, mặt đất, dốc nằm ngang -> TUYỆT ĐỐI BỎ QUA (không phải tường)
        if (colName.Contains("floor") || colName.Contains("ground") || colName.Contains("terrain") ||
            rootName.Contains("floor") || rootName.Contains("ground") || rootName.Contains("terrain"))
        {
            return false;
        }

        // Nếu pháp tuyến va chạm hướng lên trời (bề mặt sàn, dốc đi được)
        if (hit.normal != Vector3.zero && hit.normal.y > 0.55f)
        {
            return false;
        }

        // 2. Nhận diện từ khóa TƯỜNG / VÁCH NGĂN / BIÊN GIỚI HẠN
        bool isWallByName = colName.Contains("wall") || colName.Contains("bound") ||
                            colName.Contains("fence") || colName.Contains("barrier") ||
                            colName.Contains("partition") || colName.Contains("pillar") ||
                            colName.Contains("column") || rootName.Contains("wall") ||
                            rootName.Contains("bound");

        if (isWallByName)
        {
            return true;
        }

        // 3. Đối với MeshCollider: bỏ qua các MeshCollider không phải tường để không bị vướng
        if (hitCol is MeshCollider)
        {
            return false;
        }

        // 4. Đối với các loại Collider hình học khác (BoxCollider, CapsuleCollider): mặt phẳng dựng đứng là tường
        if (hit.normal != Vector3.zero && Mathf.Abs(hit.normal.y) < 0.45f)
        {
            return true;
        }

        return false;
    }

    private void AdvanceWaypoint()
    {
        if (watchPoints.Count <= 1) return;
        _waypointIndex += _pathDirection;
        if (loopPath)
        {
            if (_waypointIndex >= watchPoints.Count) _waypointIndex = 0;
            else if (_waypointIndex < 0) _waypointIndex = watchPoints.Count - 1;
            return;
        }

        if (_waypointIndex >= watchPoints.Count)
        {
            _waypointIndex = watchPoints.Count - 1;
            _pathDirection = -1;
        }
        else if (_waypointIndex < 0)
        {
            _waypointIndex = 0;
            _pathDirection = 1;
        }
    }

    private void CollectChildWaypointsIfEmpty()
    {
        watchPoints.RemoveAll(point => point == null);
        if (watchPoints.Count != 0) return;
        foreach (Transform child in transform) watchPoints.Add(child);
    }

    public static bool IsAttackCubePathObject(Transform route)
    {
        if (route == null) return false;
        if (route.GetComponent<NPCCubeAttack>() != null) return false;
        string objectName = route.name;
        if (objectName == "NPC_AttackCube_Path") return true;
        return objectName.StartsWith("NPC_AttackCube_Path (", System.StringComparison.Ordinal)
            || objectName.StartsWith("NPC_AttackCube_Path(", System.StringComparison.Ordinal);
    }

    private static bool IsValidDCA(PlayerState player) => player != null
        && player.gameObject.activeInHierarchy
        && player.IsNetworkReady
        && player.CurrentRole == PlayerRole.DCA;

    private void OnDrawGizmos()
    {
        if (!_isRouteMarker && !IsAttackCubePathObject(transform)) return;
        DrawPathGizmos(new Color(1f, 0.35f, 0.15f, 0.9f));
    }

    private void OnDrawGizmosSelected()
    {
        DrawPathGizmos(Color.cyan);
    }

    private void DrawPathGizmos(Color color)
    {
        CollectChildWaypointsIfEmpty();
        if (watchPoints == null || watchPoints.Count == 0) return;
        Gizmos.color = color;
        for (int i = 0; i < watchPoints.Count; i++)
        {
            if (watchPoints[i] == null) continue;
            Gizmos.DrawWireSphere(watchPoints[i].position, arrivalDistance);
            int next = i + 1;
            if (next < watchPoints.Count && watchPoints[next] != null)
                Gizmos.DrawLine(watchPoints[i].position, watchPoints[next].position);
            else if (next >= watchPoints.Count && loopPath && watchPoints.Count > 1 && watchPoints[0] != null)
                Gizmos.DrawLine(watchPoints[i].position, watchPoints[0].position);
        }
    }
}
