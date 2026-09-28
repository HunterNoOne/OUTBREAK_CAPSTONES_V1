using System.Collections.Generic;
using OUTBREAK.Core;
using OUTBREAK.Game;
using Outbreak.Game;
using Outbreak.Infected;
using TMPro;
using UnityEngine;

/// <summary>
/// AI chạm trán cho NPC_Attack_Cube. Khi thấy người chơi, NPC chọn ngẫu nhiên
/// một lần: làm choáng 10 giây (Hành động 1) hoặc trói 25 giây + teleport ngay vào
/// điểm giam (Hành động 2). Sau mỗi lần tấn công, NPC vào AttackCube_FindingRandomPath
/// (nếu có) để "lang thang" tạm thời, rồi chuyển sang NPC_AttackCube_Path ngẫu nhiên.
/// Sau 60 giây kể từ lần tấn công cuối, NPC được phép tấn công người chơi mới.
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
    [SerializeField, Min(0.1f)] private float stunDuration = 10f;
    [SerializeField, Min(0.1f)] private float captureDuration = 25f;
    [Tooltip("Thời gian chờ (giây) sau mỗi lần tấn công trước khi NPC được phép tấn công người chơi mới.")]
    [SerializeField, Min(1f)] private float postAttackCooldown = 65f;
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
    private EncounterAction _lockedAction;
    private bool _hasLockedEncounter;
    private float _nextTargetRefreshTime;
    private float _nextAttackTime;
    // Thời điểm NPC được phép tìm + tấn công người chơi mới (sau mỗi lần tấn công chờ postAttackCooldown giây)
    private float _attackCooldownEndTime;
    private readonly HashSet<int> _attackedPlayerIds = new HashSet<int>();
    private TextMeshPro _alreadyAttackedLabel;
    private bool _showAlreadyAttackedLabel;

    // Trạng thái "đang đi theo AttackCube_FindingRandomPath" sau khi tấn công
    private bool _isFindingPath;
    private AttackCube_FindingRandomPath _currentFindingPath;
    private int _findingWaypointIndex;
    // NPC_AttackCube_Path ngẫu nhiên đã được chọn trước khi vào FindingRandomPath
    private Transform _preSelectedAttackPath;
    [Tooltip("Khoảng cách (đơn vị Unity) để coi là 'đủ gần' NPC_AttackCube_Path đã chọn và thoát ra khỏi FindingRandomPath.")]
    [SerializeField, Min(0.5f)] private float exitFindingPathDistance = 8f;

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

        // Đang đi theo AttackCube_FindingRandomPath — ưu tiên cao nhất sau tấn công
        if (_isFindingPath)
        {
            UpdateFindingPath();
            return;
        }

        // Trong cooldown 60s sau tấn công: chỉ tuần tra, không tìm mục tiêu
        if (Time.time < _attackCooldownEndTime)
        {
            _movement.ClearCombatDestination();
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

    private void LateUpdate()
    {
        UpdateAlreadyAttackedLabel();
    }

    // ─────────────────────────────────────────────────────────────────────
    // FINDING PATH — đi theo AttackCube_FindingRandomPath sau tấn công
    // ─────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Bắt đầu pha "tìm đường": NPC chọn trước 1 NPC_AttackCube_Path ngẫu nhiên làm
    /// đích, sau đó vào AttackCube_FindingRandomPath gần nhất và đi theo thứ tự waypoint
    /// tăng dần cho đến khi tiến gần path đã chọn thì rời ra.
    /// </summary>
    private void EnterFindingRandomPath()
    {
        // ── Bước 1: Chọn sẵn NPC_AttackCube_Path ngẫu nhiên làm đích đến ──
        List<Transform> attackRoutes = CollectPatrolRoutes();
        _preSelectedAttackPath = PickRandomAttackCubePath(attackRoutes);

        AttackCube_FindingRandomPath best = FindNearestFindingPath();
        if (best == null)
        {
            // Không có FindingRandomPath trong scene → đổi thẳng sang path đã chọn
            if (_preSelectedAttackPath != null)
            {
                patrolPath = _preSelectedAttackPath;
                _movement.SetPatrolRoute(_preSelectedAttackPath);
                _movement.ContinuePatrolOnDifferentRoad(true);
            }
            else
            {
                SwitchToRandomAttackCubePath();
            }
            return;
        }

        // ── Bước 2: Vào FindingRandomPath, tìm waypoint gần nhất, đi tăng dần ──
        _currentFindingPath = best;
        _findingWaypointIndex = best.GetNearestWaypointIndex(transform.position);
        _isFindingPath = true;

        // Dừng combat, bắt đầu đi đến waypoint đầu tiên
        _movement.ClearCombatDestination();
        Vector3 firstWp = best.GetWaypointPosition(_findingWaypointIndex);
        _movement.SetCombatDestination(firstWp);

        Debug.Log($"[NPCCubeAttack] Vào AttackCube_FindingRandomPath '{best.name}', waypoint gần nhất #{_findingWaypointIndex}. Đích: '{(_preSelectedAttackPath != null ? _preSelectedAttackPath.name : "none")}'.", this);
    }

    private void UpdateFindingPath()
    {
        if (_currentFindingPath == null)
        {
            ExitFindingPath();
            return;
        }

        Vector3 targetWp = _currentFindingPath.GetWaypointPosition(_findingWaypointIndex);
        _movement.SetCombatDestination(targetWp);

        // Kiểm tra đến waypoint hiện tại chưa
        if (_movement.HasReachedPoint(targetWp))
        {
            // Advance sang waypoint tiếp theo theo thứ tự tăng dần
            _findingWaypointIndex = _currentFindingPath.GetNextWaypointIndex(_findingWaypointIndex);

            // Kiểm tra khoảng cách đến NPC_AttackCube_Path đã chọn trước
            if (_preSelectedAttackPath != null)
            {
                float distToTarget = HorizontalDistanceTo(_preSelectedAttackPath.position);
                if (distToTarget <= exitFindingPathDistance)
                {
                    // Đã đủ gần path đã chọn → rời FindingRandomPath và đi vào path đó
                    patrolPath = _preSelectedAttackPath;
                    Debug.Log($"[NPCCubeAttack] Đủ gần '{_preSelectedAttackPath.name}' ({distToTarget:F1}m), rời AttackCube_FindingRandomPath.", this);
                    ExitFindingPathWithTarget(_preSelectedAttackPath);
                    return;
                }
            }
            else
            {
                // Không có path nào được chọn trước → thoát ngay
                ExitFindingPath();
            }
        }
    }

    /// <summary>Kết thúc pha FindingPath: chuyển sang NPC_AttackCube_Path đã chọn trước.</summary>
    private void ExitFindingPath()
    {
        _isFindingPath = false;
        _currentFindingPath = null;

        if (_preSelectedAttackPath != null)
        {
            Transform target = _preSelectedAttackPath;
            _preSelectedAttackPath = null;
            patrolPath = target;
            _movement.SetPatrolRoute(target);
            _movement.ContinuePatrolOnDifferentRoad(true);
        }
        else
        {
            _preSelectedAttackPath = null;
            SwitchToRandomAttackCubePath();
        }
    }

    /// <summary>Kết thúc pha FindingPath với path cụ thể đã chọn trước đó.</summary>
    private void ExitFindingPathWithTarget(Transform target)
    {
        _isFindingPath = false;
        _currentFindingPath = null;
        _preSelectedAttackPath = null;

        if (target != null)
        {
            patrolPath = target;
            _movement.SetPatrolRoute(target);
            _movement.ContinuePatrolOnDifferentRoad(true);
        }
        else
        {
            SwitchToRandomAttackCubePath();
        }
    }

    private AttackCube_FindingRandomPath FindNearestFindingPath()
    {
        AttackCube_FindingRandomPath[] all = FindObjectsByType<AttackCube_FindingRandomPath>(FindObjectsSortMode.None);
        AttackCube_FindingRandomPath best = null;
        float bestSqr = float.MaxValue;
        foreach (AttackCube_FindingRandomPath fp in all)
        {
            if (fp == null || fp.WaypointCount == 0) continue;
            // Tìm khoảng cách đến waypoint gần nhất của path đó
            int nearIdx = fp.GetNearestWaypointIndex(transform.position);
            Vector3 nearPos = fp.GetWaypointPosition(nearIdx);
            float sqr = (nearPos - transform.position).sqrMagnitude;
            if (sqr < bestSqr) { bestSqr = sqr; best = fp; }
        }
        return best;
    }

    /// <summary>Chọn ngẫu nhiên 1 NPC_AttackCube_Path (không phải FindingRandomPath) từ danh sách routes.</summary>
    private Transform PickRandomAttackCubePath(List<Transform> routes)
    {
        if (routes == null || routes.Count == 0) return null;

        // Lọc chỉ lấy các NPC_AttackCube_Path (không phải FindingRandomPath)
        List<Transform> attackOnlyRoutes = new List<Transform>(routes.Count);
        foreach (Transform r in routes)
        {
            if (r == null) continue;
            if (r.GetComponent<AttackCube_FindingRandomPath>() != null) continue;
            attackOnlyRoutes.Add(r);
        }
        if (attackOnlyRoutes.Count == 0) return null;

        // Chọn ngẫu nhiên 1 trong số các path để NPC không đoán được hướng di chuyển
        return attackOnlyRoutes[Random.Range(0, attackOnlyRoutes.Count)];
    }

    // ─────────────────────────────────────────────────────────────────────
    // TARGET REFRESH
    // ─────────────────────────────────────────────────────────────────────

    private void RefreshLockedTarget()
    {
        _showAlreadyAttackedLabel = IsPreviouslyAttackedPlayerVisible();

        if (_hasLockedEncounter && IsStillValidHuntTarget(_target))
            return;

        _hasLockedEncounter = false;
        _target = null;

        PlayerState nextTarget = FindBestVisibleTarget();
        if (nextTarget == null) return;

        EncounterAction action = Random.value < 0.5f ? EncounterAction.Stun : EncounterAction.Bind;
        LockEncounter(nextTarget, action);
    }

    private void LockEncounter(PlayerState target, EncounterAction action)
    {
        _target = target;
        _lockedAction = action;
        _hasLockedEncounter = true;
    }

    private bool IsStillValidHuntTarget(PlayerState candidate)
    {
        if (candidate == null || !CanTarget(candidate) || AlreadyAttacked(candidate))
            return false;

        float keepRange = detectionRange * 1.6f;
        return HorizontalDistanceTo(candidate.transform.position) <= keepRange;
    }

    private PlayerState FindBestVisibleTarget()
    {
        PlayerState bestTarget = null;
        float closestSqrDistance = detectionRange * detectionRange;

        foreach (PlayerState candidate in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
        {
            if (!CanTarget(candidate) || AlreadyAttacked(candidate)) continue;
            Vector3 offset = candidate.transform.position - transform.position;
            offset.y = 0f;
            float sqrDistance = offset.sqrMagnitude;
            if (sqrDistance > closestSqrDistance || !HasLineOfSight(candidate, offset)) continue;
            bestTarget = candidate;
            closestSqrDistance = sqrDistance;
        }
        return bestTarget;
    }

    private bool AlreadyAttacked(PlayerState candidate)
    {
        return candidate != null && _attackedPlayerIds.Contains(candidate.GetInstanceID());
    }

    private bool IsPreviouslyAttackedPlayerVisible()
    {
        foreach (PlayerState candidate in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
        {
            if (!AlreadyAttacked(candidate) || candidate == null || !candidate.gameObject.activeInHierarchy)
                continue;

            Vector3 offset = candidate.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > detectionRange * detectionRange) continue;
            if (HasLineOfSight(candidate, offset)) return true;
        }
        return false;
    }

    private bool CanTarget(PlayerState candidate)
    {
        if (candidate == null || !candidate.gameObject.activeInHierarchy)
            return false;

        if (!candidate.IsNetworkReady || candidate.Object == null || !candidate.Object.IsValid)
            return false;

        if (candidate.IsIncapacitated)
            return false;

        PlayerController controller = candidate.GetComponent<PlayerController>();
        if (controller != null && controller.IsStunned)
            return false;

        InfectedController infectedController = candidate.GetComponent<InfectedController>();
        if (infectedController != null && infectedController.IsStunned)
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

    // ─────────────────────────────────────────────────────────────────────
    // ATTACK
    // ─────────────────────────────────────────────────────────────────────

    private void AttackTarget(PlayerState target)
    {
        _nextAttackTime = Time.time + attackCooldown;
        if (!HasServerAuthority()) return;

        PlayerController targetController = target.GetComponent<PlayerController>();
        InfectedController infectedController = target.GetComponent<InfectedController>();

        if (targetController == null && infectedController == null)
        {
            Debug.LogWarning($"[NPCCubeAttack] {target.name} không có PlayerController hoặc InfectedController!", this);
            return;
        }

        EncounterAction action = _hasLockedEncounter ? _lockedAction
            : (Random.value < 0.5f ? EncounterAction.Stun : EncounterAction.Bind);

        if (AlreadyAttacked(target))
        {
            _showAlreadyAttackedLabel = true;
            ClearHunt();
            AfterAttackRoutine();
            return;
        }

        _attackedPlayerIds.Add(target.GetInstanceID());

        // ── Hành động 1: Stun (không thay đổi) ──────────────────────────
        if (action == EncounterAction.Stun)
        {
            float npcStunSeconds = stunDuration;

            if (targetController != null)
            {
                targetController.ApplyNPCStun(npcStunSeconds);
                StunVFX.Show(targetController, npcStunSeconds);
            }
            if (infectedController != null)
            {
                infectedController.ApplyNPCStun(npcStunSeconds);
                StunVFX.Show(infectedController, npcStunSeconds);
            }

            Debug.Log($"[NPCCubeAttack] {target.name} bị NPC làm choáng {npcStunSeconds:F0}s.", this);
            ClearHunt();
            AfterAttackRoutine();
            return;
        }

        // ── Hành động 2: Bind + Teleport ngay vào Detention Point ────────
        float bindSeconds = captureDuration;
        Vector3 prisonPos = GetDetentionWorldPosition();

        if (targetController != null)
        {
            targetController.ApplyNPCDetention(bindSeconds);
            StunVFX.Show(targetController, bindSeconds);
        }

        // Với Infected: dùng combined RPC để đảm bảo detention + teleport xảy ra đồng thời
        // trên StateAuthority (client) — tránh race condition giữa hai RPC riêng biệt.
        if (infectedController != null)
        {
            infectedController.ApplyNPCDetentionAndTeleport(bindSeconds, prisonPos);
            StunVFX.Show(infectedController, bindSeconds);
        }

        Debug.Log($"[NPCCubeAttack] {target.name} bị NPC trói {bindSeconds:F0}s.", this);

        // Teleport NPC và Survivor (nếu có) về điểm giam
        if (HasServerAuthority())
        {
            // Dịch chuyển Survivor vào điểm giam (Infected đã xử lý qua ApplyNPCDetentionAndTeleport)
            if (targetController != null)
                targetController.TeleportByNPC(prisonPos);

            // Dịch chuyển NPC đến điểm giam trên host, sau đó broadcast tới tất cả client
            // (NPC là plain MonoBehaviour không có NetworkTransform nên cần relay qua NoiseManager)
            Vector3 npcPositionBeforeTeleport = transform.position;
            transform.position = prisonPos;
            if (Outbreak.Game.NoiseManager.Instance != null)
                Outbreak.Game.NoiseManager.Instance.BroadcastNPCTeleport(npcPositionBeforeTeleport, prisonPos);
        }

        Debug.Log($"[NPCCubeAttack] Dịch chuyển NPC + {target.name} ngay vào NPC_Detention_Point.", this);

        ClearHunt();
        AfterAttackRoutine();
    }

    /// <summary>
    /// Được gọi sau mỗi lần tấn công (cả Stun lẫn Bind).
    /// Khởi động cooldown 60s và bắt đầu pha đi theo AttackCube_FindingRandomPath.
    /// </summary>
    private void AfterAttackRoutine()
    {
        // Bắt đầu cooldown 60s — trong thời gian này NPC không thể tấn công người mới
        _attackCooldownEndTime = Time.time + postAttackCooldown;

        // Vào AttackCube_FindingRandomPath (nếu có) trước khi về NPC_AttackCube_Path
        EnterFindingRandomPath();
    }

    // ─────────────────────────────────────────────────────────────────────
    // PATH MANAGEMENT
    // ─────────────────────────────────────────────────────────────────────

    private void ClearHunt()
    {
        _target = null;
        _hasLockedEncounter = false;
    }

    /// <summary>Chuyển sang một NPC_AttackCube_Path ngẫu nhiên khác (path thông thường).</summary>
    private void SwitchToRandomAttackCubePath()
    {
        List<Transform> routes = CollectPatrolRoutes();
        Transform current = patrolPath;
        List<Transform> others = new List<Transform>(routes.Count);
        for (int i = 0; i < routes.Count; i++)
        {
            if (routes[i] == null) continue;
            if (routes[i] == current) continue;
            // Loại AttackCube_FindingRandomPath khỏi danh sách path thông thường
            if (routes[i].GetComponent<AttackCube_FindingRandomPath>() != null) continue;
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

    // ─────────────────────────────────────────────────────────────────────
    // DETENTION POINT
    // ─────────────────────────────────────────────────────────────────────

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

    // ─────────────────────────────────────────────────────────────────────
    // UTILITIES
    // ─────────────────────────────────────────────────────────────────────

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

    // ─────────────────────────────────────────────────────────────────────
    // "ĐÃ TẤN CÔNG" LABEL
    // ─────────────────────────────────────────────────────────────────────

    private void UpdateAlreadyAttackedLabel()
    {
        EnsureAlreadyAttackedLabel();
        bool visible = !_isFindingPath && _showAlreadyAttackedLabel;
        if (_alreadyAttackedLabel.gameObject.activeSelf != visible)
            _alreadyAttackedLabel.gameObject.SetActive(visible);
        if (!visible) return;

        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 toCamera = _alreadyAttackedLabel.transform.position - cam.transform.position;
            if (toCamera.sqrMagnitude > 0.0001f)
                _alreadyAttackedLabel.transform.rotation = Quaternion.LookRotation(toCamera);
        }
    }

    private void EnsureAlreadyAttackedLabel()
    {
        if (_alreadyAttackedLabel != null) return;

        GameObject labelObject = new GameObject("AlreadyAttackedLabel");
        labelObject.transform.SetParent(transform, false);
        labelObject.transform.localPosition = new Vector3(0f, 1.45f, 0f);

        _alreadyAttackedLabel = labelObject.AddComponent<TextMeshPro>();
        if (TMP_Settings.defaultFontAsset != null)
            _alreadyAttackedLabel.font = TMP_Settings.defaultFontAsset;
        _alreadyAttackedLabel.text = "đã tấn công người chơi này rồi, đang tìm người chơi khác";
        _alreadyAttackedLabel.fontSize = 2.6f;
        _alreadyAttackedLabel.alignment = TextAlignmentOptions.Center;
        _alreadyAttackedLabel.color = Color.white;
        _alreadyAttackedLabel.enableWordWrapping = true;
        _alreadyAttackedLabel.overflowMode = TextOverflowModes.Overflow;
        _alreadyAttackedLabel.rectTransform.sizeDelta = new Vector2(10f, 2.4f);
        _alreadyAttackedLabel.sortingOrder = 20;
        labelObject.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // Hiện cooldown còn lại trong Scene view khi đang chạy
#if UNITY_EDITOR
        if (Application.isPlaying && Time.time < _attackCooldownEndTime)
        {
            float remaining = _attackCooldownEndTime - Time.time;
            UnityEditor.Handles.Label(transform.position + Vector3.up * 2f,
                $"Cooldown: {remaining:F0}s");
        }
#endif
    }
}
