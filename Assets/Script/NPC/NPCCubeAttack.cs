using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;

/// <summary>
/// AI chạm trán cho NPC_Attack_Cube. Khi thấy người chơi, NPC chọn ngẫu nhiên
/// một lần: làm choáng 10 giây hoặc bắt đến điểm giam giữ 25 giây.
///
/// Script này được dùng cho cả NPC_CubePatrol lẫn NPC_Attack_Cube (do DCA spawn).
/// Gọi InitializeForDCASpawn() ngay sau Instantiate để đảm bảo NPC tấn công
/// Survivor/Infected và được đăng ký với DCA chỉ huy đúng cách. NPC do DCA
/// triệu hồi không bao giờ chọn bất kỳ DCA nào làm mục tiêu.
/// </summary>
[RequireComponent(typeof(NPCWatchingPath))]
public class NPCCubeAttack : MonoBehaviour
{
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
    [Tooltip("Điểm nhốt người chơi khi NPC chọn hành động Bắt. Nếu trống, tìm GameObject tên NPC_Detention_Point.")]
    [SerializeField] private Transform detentionPoint;
    [Tooltip("Route NPC đi tuần tra. Nếu trống, tự tìm NPC_AttackCube_Path trong Scene.")]
    [SerializeField] private Transform patrolPath;

    [Header("Allowed target roles")]
    [SerializeField] private bool attackSurvivor = true;
    [SerializeField] private bool attackInfected = true;
    [SerializeField] private bool attackDCA = true;

    private NPCWatchingPath _movement;
    private PlayerState _target;
    private float _nextTargetRefreshTime;
    private float _nextAttackTime;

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
        GameObject route = GameObject.Find("NPC_AttackCube_Path");
        if (route != null) patrolPath = route.transform;
    }

    /// <summary>
    /// Gọi ngay sau khi NPC được Instantiate bởi DCA spawner.
    /// đảm bảo NPC chỉ tấn công Survivor/Infected và thông báo cho NPCWatchingPath
    /// về chỉ huy DCA. Tất cả DCA đều được bảo vệ khỏi NPC này.
    /// </summary>
    public void InitializeForDCASpawn(PlayerState dcaCommander)
    {
        _movement ??= GetComponent<NPCWatchingPath>();

        // Giữ API cũ cho instance đã tạo từ phiên bản DCA spawner.
        attackSurvivor = true;
        attackInfected = true;
        attackDCA      = true;

        // Truyền thông tin chỉ huy cho movement layer
        if (_movement != null)
        {
            _movement.InitializeAsSpawnedNPC(dcaCommander);
        }
        else
        {
            Debug.LogError("[NPCCubeAttack] NPC_Attack_Cube thiếu NPCWatchingPath nên không thể khởi tạo NPC do DCA spawn.", this);
        }
    }

    private void Awake() => _movement = GetComponent<NPCWatchingPath>();

    private void Start()
    {
        // NPC được người dùng đặt từ OUTBREAK > NPC sẽ tự tuần tra ngay khi Play.
        // Instance theo luồng cũ DCA đã có Commander nên không bị ghi đè cấu hình.
        if (_movement != null && _movement.Commander == null)
            InitializeAsPlacedAttackNPC();
    }

    private void Update()
    {
        if (_movement == null) return;

        if (Time.time >= _nextTargetRefreshTime)
        {
            _nextTargetRefreshTime = Time.time + targetRefreshSeconds;
            _target = FindBestVisibleTarget();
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

    private PlayerState FindBestVisibleTarget()
    {
        PlayerState bestTarget = null;
        float closestSqrDistance = detectionRange * detectionRange;

        foreach (PlayerState candidate in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
        {
            if (!CanTarget(candidate)) continue;
            Vector3 offset = candidate.transform.position - transform.position;
            offset.y = 0f;
            float sqrDistance = offset.sqrMagnitude;
            if (sqrDistance > closestSqrDistance || !HasLineOfSight(candidate, offset)) continue;
            bestTarget = candidate;
            closestSqrDistance = sqrDistance;
        }
        return bestTarget;
    }

    private bool CanTarget(PlayerState candidate)
    {
        if (candidate == null || !candidate.gameObject.activeInHierarchy || candidate.Object == null || !candidate.Object.IsValid || candidate.IsIncapacitated)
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

        // PlayerState và PlayerController chỉ thay đổi network state tại Host/Server.
        if (!HasServerAuthority()) return;

        PlayerController targetController = target.GetComponent<PlayerController>();
        if (targetController == null) return;

        // 50/50 cho mỗi lần NPC tiếp cận một người chơi.
        if (Random.value < 0.5f)
        {
            // Hành động 1 luôn cố định 10 giây, kể cả khi prefab/Inspector cũ còn giá trị sai.
            const float npcStunSeconds = 10f;
            targetController.ApplyNPCStun(npcStunSeconds);
            StunVFX.Show(targetController, npcStunSeconds);
            Debug.Log($"[NPCCubeAttack] {target.name} bị NPC làm choáng {npcStunSeconds:F0}s.", this);
        }
        else
        {
            Transform prison = FindDetentionPoint();
            if (prison != null)
                targetController.TeleportByNPC(prison.position);

            targetController.ApplyNPCDetention(captureDuration);
            StunVFX.Show(targetController, captureDuration);
            Debug.Log($"[NPCCubeAttack] {target.name} bị NPC bắt giữ {captureDuration:F0}s.", this);
        }

        // Không đánh liên tiếp cùng mục tiêu; khi còn choáng CanTarget sẽ bỏ qua.
        _target = null;
        enabled = false;
        _movement.LeaveMapAndDespawn(target.transform.position);
    }

    private Transform FindDetentionPoint()
    {
        if (detentionPoint != null) return detentionPoint;
        GameObject point = GameObject.Find("NPC_Detention_Point");
        if (point != null) return point.transform;

        Debug.LogWarning("[NPCCubeAttack] Chưa có NPC_Detention_Point; hành động bắt vẫn khóa người chơi 25 giây tại chỗ.", this);
        return null;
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
