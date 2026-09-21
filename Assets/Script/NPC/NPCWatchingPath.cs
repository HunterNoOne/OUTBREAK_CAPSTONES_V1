using System.Collections.Generic;
using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;

/// <summary>
/// Điều khiển đường đi cho NPC cube tấn công. Script này không tự tạo NPC hoặc
/// chỉnh sửa Scene: gắn nó lên khối NPC đã có và gán các waypoint nếu cần.
/// </summary>
[SelectionBase]
public class NPCWatchingPath : MonoBehaviour
{
    public enum MovementMode { Patrol, DCACommand, FollowDCA, CombatChase }

    [Header("Autonomous patrol")]
    [Tooltip("Các điểm NPC tự đi qua. Nếu để trống, các Transform con trực tiếp sẽ được dùng làm waypoint.")]
    [SerializeField] private List<Transform> watchPoints = new List<Transform>();
    [SerializeField, Min(0.1f)] private float moveSpeed = 3.5f;
    [SerializeField, Min(0.05f)] private float arrivalDistance = 0.45f;
    [SerializeField, Min(0f)] private float waitAtPointSeconds = 0.75f;
    [SerializeField] private bool loopPath = true;
    [SerializeField, Min(0f)] private float rotationSpeed = 360f;

    [Header("DCA command")]
    [Tooltip("Khi bật, NPC sẽ đi theo DCA đã được chỉ định sau khi hết lệnh di chuyển.")]
    [SerializeField] private bool followCommanderAfterCommand;
    [SerializeField, Min(0.1f)] private float commanderFollowDistance = 2f;

    private int _waypointIndex;
    private float _waitTimer;
    private Vector3 _commandDestination;
    private Vector3 _combatDestination;
    private bool _hasCommandDestination;
    private bool _hasCombatDestination;
    private PlayerState _commander;

    public MovementMode CurrentMode { get; private set; } = MovementMode.Patrol;
    public PlayerState Commander => _commander;
    public Vector3 CurrentDestination { get; private set; }

    private void Awake() => CollectChildWaypointsIfEmpty();

    private void Update() => UpdateMovement(Time.deltaTime);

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
        transform.position += direction * Mathf.Min(moveSpeed * deltaTime, distance);
        if (rotationSpeed > 0f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * deltaTime);
        }
        return false;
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
