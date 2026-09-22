using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;

/// <summary>
/// AI chiến đấu cho NPC cube. NPC quét PlayerState, đuổi mục tiêu nhìn thấy và
/// tấn công Survivor, Infected hoặc DCA theo các tùy chọn trong Inspector.
///
/// Script này được dùng cho cả NPC_CubePatrol lẫn NPC_Attack_Cube (do DCA spawn).
/// Gọi InitializeForDCASpawn() ngay sau Instantiate để đảm bảo NPC tấn công
/// các role đối địch và được đăng ký với DCA chỉ huy đúng cách. NPC sẽ không
/// chọn chính DCA đã triệu hồi nó làm mục tiêu.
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
    [SerializeField, Min(0f)] private float damagePerHit = 8f;
    [SerializeField] private DiseaseType diseaseOnHit = DiseaseType.Weakness;
    [SerializeField, Min(0.05f)] private float attackCooldown = 1.1f;
    [SerializeField, Min(0f)] private float knockbackForce = 6f;
    [SerializeField, Min(0f)] private float stunDuration = 0.35f;

    [Header("Allowed target roles")]
    [SerializeField] private bool attackSurvivor = true;
    [SerializeField] private bool attackInfected = true;
    [SerializeField] private bool attackDCA = true;

    private NPCWatchingPath _movement;
    private PlayerState _target;
    private float _nextTargetRefreshTime;
    private float _nextAttackTime;

    public PlayerState CurrentTarget => _target;

    /// <summary>
    /// Gọi ngay sau khi NPC được Instantiate bởi DCA spawner.
    /// đảm bảo NPC tấn công các role được bật trong Inspector và thông báo cho
    /// NPCWatchingPath về chỉ huy DCA. DCA chỉ huy luôn được bảo vệ khỏi NPC này.
    /// </summary>
    public void InitializeForDCASpawn(PlayerState dcaCommander)
    {
        _movement ??= GetComponent<NPCWatchingPath>();

        // Bật các role có thể là mục tiêu; riêng DCA chỉ huy được CanTarget loại trừ.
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
        if (candidate == null || !candidate.gameObject.activeInHierarchy || candidate.IsIncapacitated)
            return false;

        // NPC do DCA spawn phải xem DCA đó là chỉ huy, không phải mục tiêu.
        // Điều này vẫn bảo vệ DCA sau khi NPC đã di chuyển lại gần để FollowDCA.
        if (_movement != null && candidate == _movement.Commander)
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

        if (target.CurrentRole != PlayerRole.Infected && damagePerHit > 0f)
            target.ApplyDamageAndDisease(damagePerHit, diseaseOnHit);

        PlayerController targetController = target.GetComponent<PlayerController>();
        if (targetController != null && knockbackForce > 0f)
        {
            Vector3 direction = target.transform.position - transform.position;
            direction.y = 0.25f;
            direction.Normalize();
            targetController.ApplyKnockback(direction * knockbackForce, stunDuration);
        }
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
