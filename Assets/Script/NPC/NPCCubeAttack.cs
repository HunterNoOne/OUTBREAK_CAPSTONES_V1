using System.Collections.Generic;
using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;

/// <summary>
/// AI chạm trán cho NPC_Attack_Cube. Khi thấy người chơi, NPC chọn ngẫu nhiên
/// một lần: làm choáng 10 giây hoặc trói 25 giây rồi hộ tống tới điểm giam.
/// Sau mỗi lần tấn công, NPC đổi sang path khác và không lặp lại cùng hành động
/// lên cùng một người chơi.
/// </summary>
[RequireComponent(typeof(NPCWatchingPath))]
public class NPCCubeAttack : MonoBehaviour
{
    private enum EncounterAction { Stun, Bind }

    [Header("Detection")]
    [SerializeField, Min(0.1f)] private float detectionRange = 12f;
    [SerializeField, Range(1f, 360f)] private float fieldOfView = 160f;
    [SerializeField, Min(0.01f)] private float targetRefreshSeconds = 0.2f;
    [Tooltip("Layer của tường/vật cản dùng để kiểm tra tầm nhìn. Bỏ layer Player khỏi mask này.")]
    [SerializeField] private LayerMask lineOfSightMask = ~0;

    [Header("Attack")]
    [SerializeField, Min(0.1f)] private float attackRange = 1.8f;
    [SerializeField, Min(0.05f)] private float attackCooldown = 1.1f;
#pragma warning disable CS0414
    [SerializeField, Min(0.1f)] private float stunDuration = 10f;
#pragma warning restore CS0414
    [SerializeField, Min(0.1f)] private float captureDuration = 25f;
    [SerializeField, Min(1f)] private float escortTimeoutSeconds = 40f;
    [Tooltip("Điểm nhốt người chơi khi NPC chọn hành động Bắt. Nếu trống, tìm GameObject tên NPC_Detention_Point.")]
    [SerializeField] private Transform detentionPoint;
    [Tooltip("Route NPC đang tuần tra. Nếu trống, tự tìm NPC_AttackCube_Path trong Scene.")]
    [SerializeField] private Transform patrolPath;
    [Tooltip("Các path tuần tra khác (nếu map có nhiều đường). Để trống thì tự tìm object tên AttackCube.")]
    [SerializeField] private Transform[] extraPatrolPaths;

    [Header("Allowed target roles")]
    [SerializeField] private bool attackSurvivor = true;
    [SerializeField] private bool attackInfected = true;
    [SerializeField] private bool attackDCA = true;

    private NPCWatchingPath _movement;
    private PlayerState _target;
    private PlayerController _escortController;
    private EncounterAction _lockedAction;
    private bool _hasLockedEncounter;
    private bool _isEscorting;
    private float _nextTargetRefreshTime;
    private float _nextAttackTime;
    private float _escortDeadline;
    private readonly HashSet<int> _stunnedPlayerIds = new HashSet<int>();
    private readonly HashSet<int> _boundPlayerIds = new HashSet<int>();

    public PlayerState CurrentTarget => _target;

    public void InitializeAsPlacedAttackNPC()
    {
        _movement ??= GetComponent<NPCWatchingPath>();
        attackSurvivor = true;
        attackInfected = true;
        attackDCA = true;
        AssignPatrolPath();
        if (patrolPath != null) _movement?.SetPatrolRoute(patrolPath);
        else _movement?.EnableMapPatrol();
    }

    /// <summary>Gọi từ menu Editor để lưu route cụ thể trực tiếp trên NPC_Attack_Cube.</summary>
    public void SetPatrolPath(Transform route)
    {
        patrolPath = route;
        _movement ??= GetComponent<NPCWatchingPath>();
        if (patrolPath != null) _movement?.SetPatrolRoute(patrolPath);
    }

    private void AssignPatrolPath()
    {
        if (patrolPath != null) return;
        List<Transform> routes = CollectPatrolRoutes();
        if (routes.Count > 0) patrolPath = routes[0];
    }

    /// <summary>
    /// Gọi ngay sau khi NPC được Instantiate bởi DCA spawner.
    /// đảm bảo NPC chỉ tấn công Survivor/Infected và thông báo cho NPCWatchingPath
    /// về chỉ huy DCA. Tất cả DCA đều được bảo vệ khỏi NPC này.
    /// </summary>
    public void InitializeForDCASpawn(PlayerState dcaCommander)
    {
        _movement ??= GetComponent<NPCWatchingPath>();

        attackSurvivor = true;
        attackInfected = true;
        attackDCA = true;

        if (_movement != null)
            _movement.InitializeAsSpawnedNPC(dcaCommander);
        else
            Debug.LogError("[NPCCubeAttack] NPC_Attack_Cube thiếu NPCWatchingPath nên không thể khởi tạo NPC do DCA spawn.", this);
    }

    private void Awake() => _movement = GetComponent<NPCWatchingPath>();

    private void Start()
    {
        if (_movement != null && _movement.Commander == null)
            InitializeAsPlacedAttackNPC();
    }

    private void Update()
    {
        if (_movement == null) return;

        if (_isEscorting)
        {
            UpdateEscort();
            return;
        }

        if (Time.time >= _nextTargetRefreshTime)
        {
            _nextTargetRefreshTime = Time.time + targetRefreshSeconds;
            RefreshLockedTarget();
        }

        if (_target == null)
        {
            _movement.ClearCombatDestination();
            return;
        }

        _movement.SetCombatDestination(_target.transform.position);
        if (HorizontalDistanceTo(_target.transform.position) <= attackRange && Time.time >= _nextAttackTime)
            AttackTarget(_target);
    }

    private void RefreshLockedTarget()
    {
        if (_hasLockedEncounter && IsStillValidHuntTarget(_target, _lockedAction))
            return;

        _hasLockedEncounter = false;
        _target = null;

        bool preferBind = Random.value >= 0.5f;
        PlayerState stunTarget = FindBestVisibleTarget(EncounterAction.Stun);
        PlayerState bindTarget = FindBestVisibleTarget(EncounterAction.Bind);

        if (preferBind && bindTarget != null)
            LockEncounter(bindTarget, EncounterAction.Bind);
        else if (!preferBind && stunTarget != null)
            LockEncounter(stunTarget, EncounterAction.Stun);
        else if (bindTarget != null)
            LockEncounter(bindTarget, EncounterAction.Bind);
        else if (stunTarget != null)
            LockEncounter(stunTarget, EncounterAction.Stun);
    }

    private void LockEncounter(PlayerState target, EncounterAction action)
    {
        _target = target;
        _lockedAction = action;
        _hasLockedEncounter = true;
    }

    private bool IsStillValidHuntTarget(PlayerState candidate, EncounterAction action)
    {
        if (candidate == null || !CanTarget(candidate) || AlreadyUsedActionOn(candidate, action))
            return false;

        float keepRange = detectionRange * 1.6f;
        return HorizontalDistanceTo(candidate.transform.position) <= keepRange;
    }

    private PlayerState FindBestVisibleTarget(EncounterAction action)
    {
        PlayerState bestTarget = null;
        float closestSqrDistance = detectionRange * detectionRange;

        foreach (PlayerState candidate in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
        {
            if (!CanTarget(candidate) || AlreadyUsedActionOn(candidate, action)) continue;
            Vector3 offset = candidate.transform.position - transform.position;
            offset.y = 0f;
            float sqrDistance = offset.sqrMagnitude;
            if (sqrDistance > closestSqrDistance || !HasLineOfSight(candidate, offset)) continue;
            bestTarget = candidate;
            closestSqrDistance = sqrDistance;
        }
        return bestTarget;
    }

    private bool AlreadyUsedActionOn(PlayerState candidate, EncounterAction action)
    {
        if (candidate == null) return true;
        int id = candidate.GetInstanceID();
        return action == EncounterAction.Bind
            ? _boundPlayerIds.Contains(id)
            : _stunnedPlayerIds.Contains(id);
    }

    private bool CanTarget(PlayerState candidate)
    {
        if (candidate == null || !candidate.gameObject.activeInHierarchy || candidate.IsIncapacitated)
            return false;
        PlayerController controller = candidate.GetComponent<PlayerController>();
        if (controller != null && controller.IsStunned)
            return false;

        return candidate.CurrentRole switch
        {
            PlayerRole.Survivor => attackSurvivor,
            PlayerRole.Infected => attackInfected,
            PlayerRole.DCA => attackDCA,
            _ => false
        };
    }

    private bool HasLineOfSight(PlayerState candidate, Vector3 flatOffset)
    {
        float distance = flatOffset.magnitude;
        if (distance <= 0.01f) return true;
        if (Vector3.Angle(transform.forward, flatOffset / distance) > fieldOfView * 0.5f) return false;

        Vector3 eyes = transform.position + Vector3.up * 0.5f;
        Vector3 targetPoint = candidate.transform.position + Vector3.up * 0.8f;
        Vector3 ray = targetPoint - eyes;
        if (!Physics.Raycast(eyes, ray.normalized, out RaycastHit hit, ray.magnitude, lineOfSightMask,
                QueryTriggerInteraction.Ignore)) return true;
        return hit.transform == candidate.transform || hit.transform.IsChildOf(candidate.transform);
    }

    private void AttackTarget(PlayerState target)
    {
        _nextAttackTime = Time.time + attackCooldown;
        if (!HasServerAuthority()) return;

        PlayerController targetController = target.GetComponent<PlayerController>();
        if (targetController == null) return;

        EncounterAction action = _hasLockedEncounter ? _lockedAction
            : (Random.value < 0.5f ? EncounterAction.Stun : EncounterAction.Bind);
        if (AlreadyUsedActionOn(target, action))
            action = action == EncounterAction.Stun ? EncounterAction.Bind : EncounterAction.Stun;
        if (AlreadyUsedActionOn(target, action))
        {
            ClearHunt();
            SwitchToDifferentPath();
            return;
        }

        if (action == EncounterAction.Stun)
        {
            const float npcStunSeconds = 10f;
            _stunnedPlayerIds.Add(target.GetInstanceID());
            targetController.ApplyNPCStun(npcStunSeconds);
            StunVFX.Show(targetController, npcStunSeconds);
            Debug.Log($"[NPCCubeAttack] {target.name} bị NPC làm choáng {npcStunSeconds:F0}s.", this);
            ClearHunt();
            SwitchToDifferentPath();
            return;
        }

        const float bindSeconds = 25f;
        _boundPlayerIds.Add(target.GetInstanceID());
        targetController.ApplyNPCDetention(bindSeconds);
        StunVFX.Show(targetController, bindSeconds);
        Debug.Log($"[NPCCubeAttack] {target.name} bị NPC trói {bindSeconds:F0}s.", this);

        Transform prison = FindDetentionPoint();
        if (prison == null)
        {
            ClearHunt();
            SwitchToDifferentPath();
            return;
        }

        _escortController = targetController;
        _target = target;
        _isEscorting = true;
        _hasLockedEncounter = false;
        _escortDeadline = Time.time + escortTimeoutSeconds;
        _movement.SetEscortDestination(GetDetentionWorldPosition());
    }

    private void UpdateEscort()
    {
        if (_escortController == null || _target == null || !_target.gameObject.activeInHierarchy)
        {
            FinishEscort(false);
            return;
        }

        Vector3 prisonPosition = GetDetentionWorldPosition();
        _movement.SetEscortDestination(prisonPosition);

        Vector3 carryPosition = transform.position - transform.forward * 1.25f;
        carryPosition.y = _escortController.transform.position.y;
        if (HasServerAuthority())
            _escortController.TeleportByNPC(carryPosition);

        bool timedOut = Time.time >= _escortDeadline;
        if (!timedOut && !_movement.HasReachedPoint(prisonPosition))
            return;

        if (HasServerAuthority())
            _escortController.TeleportByNPC(prisonPosition);

        FinishEscort(true);
    }

    private void FinishEscort(bool placedAtDetention)
    {
        _isEscorting = false;
        _escortController = null;
        ClearHunt();
        SwitchToDifferentPath();
        if (placedAtDetention)
            Debug.Log("[NPCCubeAttack] Đã đưa người bị trói vào NPC_Detention_Point rồi đổi path.", this);
    }

    private void ClearHunt()
    {
        _target = null;
        _hasLockedEncounter = false;
        _escortController = null;
        _isEscorting = false;
    }

    private void SwitchToDifferentPath()
    {
        List<Transform> routes = CollectPatrolRoutes();
        Transform current = patrolPath;
        List<Transform> others = new List<Transform>(routes.Count);
        for (int i = 0; i < routes.Count; i++)
        {
            if (routes[i] != null && routes[i] != current)
                others.Add(routes[i]);
        }

        if (others.Count > 0)
        {
            Transform next = others[Random.Range(0, others.Count)];
            patrolPath = next;
            _movement.SetPatrolRoute(next);
            _movement.ContinuePatrolOnDifferentRoad(true);
            return;
        }

        _movement.ContinuePatrolOnDifferentRoad(false);
    }

    private List<Transform> CollectPatrolRoutes()
    {
        List<Transform> routes = new List<Transform>();
        AddRoute(routes, patrolPath);

        if (extraPatrolPaths != null)
        {
            for (int i = 0; i < extraPatrolPaths.Length; i++)
                AddRoute(routes, extraPatrolPaths[i]);
        }

        NPCWatchingPath[] watchers = FindObjectsByType<NPCWatchingPath>(FindObjectsSortMode.None);
        for (int i = 0; i < watchers.Length; i++)
        {
            if (watchers[i] == null) continue;
            if (watchers[i].GetComponent<NPCCubeAttack>() != null) continue;
            if (NPCWatchingPath.IsAttackCubePathObject(watchers[i].transform))
                AddRoute(routes, watchers[i].transform);
        }

        for (int i = 0; i < 32; i++)
        {
            string objectName = i == 0 ? "NPC_AttackCube_Path" : $"NPC_AttackCube_Path ({i})";
            GameObject found = GameObject.Find(objectName);
            if (found != null && NPCWatchingPath.IsAttackCubePathObject(found.transform))
                AddRoute(routes, found.transform);
        }

        return routes;
    }

    private static void AddRoute(List<Transform> routes, Transform route)
    {
        if (route == null || routes.Contains(route)) return;
        if (route.GetComponent<NPCCubeAttack>() != null) return;
        routes.Add(route);
    }

    private Transform FindDetentionPoint()
    {
        if (detentionPoint != null) return detentionPoint;
        NPCDetentionPoint typed = FindAnyObjectByType<NPCDetentionPoint>();
        if (typed != null) return typed.transform;
        GameObject point = GameObject.Find("NPC_Detention_Point");
        if (point != null) return point.transform;

        Debug.LogWarning("[NPCCubeAttack] Chưa có NPC_Detention_Point; hành động trói vẫn khóa người chơi 25 giây tại chỗ.", this);
        return null;
    }

    private Vector3 GetDetentionWorldPosition()
    {
        Transform prison = FindDetentionPoint();
        if (prison == null) return transform.position;
        NPCDetentionPoint typed = prison.GetComponent<NPCDetentionPoint>();
        return typed != null ? typed.Position : prison.position;
    }

    private static bool HasServerAuthority()
    {
        NetWorkManager networkManager = NetWorkManager.Instance;
        return networkManager == null || networkManager.runner == null
            || !networkManager.runner.IsRunning || networkManager.runner.IsServer;
    }

    private float HorizontalDistanceTo(Vector3 point)
    {
        Vector3 offset = point - transform.position;
        offset.y = 0f;
        return offset.magnitude;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
