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
    public enum MovementMode { Patrol, DCACommand, FollowDCA, CombatChase, Departing }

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
    [SerializeField, Min(0f)] private float collisionSkinWidth = 0.05f;

    [Header("DCA command")]
    [Tooltip("Khi bật, NPC sẽ đi theo DCA đã được chỉ định sau khi hết lệnh di chuyển.")]
    [SerializeField] private bool followCommanderAfterCommand;
    [SerializeField, Min(0.1f)] private float commanderFollowDistance = 2f;

    private int _waypointIndex;
    private float _waitTimer;
    private readonly List<Vector3> _runtimePatrolPoints = new List<Vector3>();
    private int _runtimePatrolIndex;
    private Vector3 _commandDestination;
    private Vector3 _combatDestination;
    private Vector3 _departureDestination;
    private float _despawnAtTime = -1f;
    private bool _hasCommandDestination;
    private bool _hasCombatDestination;
    private PlayerState _commander;
    private Collider _movementCollider;
    private readonly RaycastHit[] _collisionHits = new RaycastHit[16];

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
            foreach (Transform point in routeRoot)
                if (point != null) watchPoints.Add(point);
        }

        _waypointIndex = 0;
        _waitTimer = 0f;
        if (watchPoints.Count > 0) CurrentMode = MovementMode.Patrol;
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
        CollectChildWaypointsIfEmpty();

    }

    private void Update()
    {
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
        float requestedStep = Mathf.Min(moveSpeed * deltaTime, distance);
        float allowedStep = GetUnobstructedStep(direction, requestedStep);
        transform.position += direction * allowedStep;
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
        _runtimePatrolIndex = (_runtimePatrolIndex + 1) % _runtimePatrolPoints.Count;
    }

    // \u2500\u2500 FPS Opt: cache map bounds \u0111\u1ec3 kh\u00f4ng scan to\u00e0n b\u1ed9 Renderer m\u1ed7i l\u1ea7n NPC init \u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500
    private static bool _mapBoundsCached = false;
    private static Bounds _cachedMapBounds;

    /// <summary>T\u1ea1o 8 m\u1ed1c tu\u1ea7n tra n\u1eb1m trong bi\u00ean map \u0111\u1ec3 NPC DCA \u0111i kh\u1eafp khu v\u1ef1c.</summary>
    private void CreateMapPatrolRoute()
    {
        _runtimePatrolPoints.Clear();
        _runtimePatrolIndex = 0;

        // ── FPS Opt: chỉ scan Renderer 1 lần cho toàn bộ game session ──────────────────────────
        if (!_mapBoundsCached)
        {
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

                if (!foundMapBounds) { mapBounds = bounds; foundMapBounds = true; }
                else mapBounds.Encapsulate(bounds);
            }
            if (!foundMapBounds) return;

            _cachedMapBounds = mapBounds;
            _mapBoundsCached = true;
        }

        // Dùng bounds đã cache
        Vector3 center = _cachedMapBounds.center;
        center.y = transform.position.y;
        float halfX = Mathf.Max(4f, _cachedMapBounds.size.x * 0.35f);
        float halfZ = Mathf.Max(4f, _cachedMapBounds.size.z * 0.35f);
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
    /// Script từng gán trực tiếp transform.position nên physics không thể ngăn NPC xuyên tường.
    /// </summary>
    private float GetUnobstructedStep(Vector3 direction, float requestedStep)
    {
        if (_movementCollider == null || requestedStep <= 0f) return requestedStep;

        Bounds bounds = _movementCollider.bounds;
        Vector3 halfExtents = bounds.extents;
        int hitCount = Physics.BoxCastNonAlloc(
            bounds.center,
            halfExtents,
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
            if (!IsBlockingCollider(hit.collider)) continue;
            allowedStep = Mathf.Min(allowedStep, Mathf.Max(0f, hit.distance - collisionSkinWidth));
        }
        return allowedStep;
    }

    private bool IsBlockingCollider(Collider collider)
    {
        if (collider == null) return false;

        Transform other = collider.transform;
        if (other == transform || other.IsChildOf(transform) || transform.IsChildOf(other))
            return false;

        // Người chơi là mục tiêu, không phải tường; NPC vẫn phải đến trong attack range.
        return collider.GetComponentInParent<PlayerState>() == null;
    }

    private void AdvanceWaypoint()
    {
        if (watchPoints.Count <= 1) return;
        _waypointIndex++;
        if (_waypointIndex >= watchPoints.Count)
            _waypointIndex = loopPath ? 0 : watchPoints.Count - 1;
    }

    private void CollectChildWaypointsIfEmpty()
    {
        watchPoints.RemoveAll(point => point == null);
        if (watchPoints.Count != 0) return;
        foreach (Transform child in transform) watchPoints.Add(child);
    }

    private static bool IsValidDCA(PlayerState player) => player != null
        && player.gameObject.activeInHierarchy
        && player.CurrentRole == PlayerRole.DCA;

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        if (watchPoints == null) return;
        for (int i = 0; i < watchPoints.Count; i++)
        {
            if (watchPoints[i] == null) continue;
            Gizmos.DrawWireSphere(watchPoints[i].position, arrivalDistance);
            if (i > 0 && watchPoints[i - 1] != null)
                Gizmos.DrawLine(watchPoints[i - 1].position, watchPoints[i].position);
        }
    }
}
