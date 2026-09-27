using System.Collections.Generic;
using OUTBREAK.Core;
using OUTBREAK.Game;
using Outbreak.Infected;
using TMPro;
using UnityEngine;

/// <summary>
/// AI chạm trán cho NPC_Attack_Cube. Khi thấy người chơi, NPC chọn ngẫu nhiên
/// một lần: làm choáng 10 giây hoặc trói 25 giây rồi hộ tống tới điểm giam (x8 tốc độ).
/// NPC đã tấn công một người chơi thì không tấn công lại người đó; nếu gặp lại sẽ hiện chữ trên đầu.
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
    [SerializeField, Min(1f)] private float escortTimeoutSeconds = 40f;
    [SerializeField, Min(1f)] private float escortSpeedMultiplier = 8f;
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
    private readonly HashSet<int> _attackedPlayerIds = new HashSet<int>();
    private TextMeshPro _alreadyAttackedLabel;
    private bool _showAlreadyAttackedLabel;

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

    private void LateUpdate()
    {
        UpdateAlreadyAttackedLabel();
    }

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
        if (candidate == null || !candidate.gameObject.activeInHierarchy || candidate.IsIncapacitated)
            return false;
        
        // Kiểm tra xem PlayerState đã được spawned chưa (Fusion network requirement)
        if (candidate.Object == null || !candidate.Object.IsValid)
            return false;
        
        // Kiểm tra stunned cho cả PlayerController và InfectedController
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

    private void AttackTarget(PlayerState target)
    {
        _nextAttackTime = Time.time + attackCooldown;
        if (!HasServerAuthority()) return;

        // Hỗ trợ cả PlayerController và InfectedController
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
            SwitchToDifferentPath();
            return;
        }

        _attackedPlayerIds.Add(target.GetInstanceID());

        if (action == EncounterAction.Stun)
        {
            float npcStunSeconds = stunDuration;
            
            // Apply stun cho PlayerController hoặc InfectedController
            if (targetController != null)
            {
                targetController.ApplyNPCStun(npcStunSeconds);
                StunVFX.Show(targetController, npcStunSeconds);
            }
            else if (infectedController != null)
            {
                infectedController.ApplyNPCStun(npcStunSeconds);
                // StunVFX.Show() chỉ hỗ trợ PlayerController, bỏ qua VFX cho Infected
            }
            
            Debug.Log($"[NPCCubeAttack] {target.name} bị NPC làm choáng {npcStunSeconds:F0}s.", this);
            ClearHunt();
            SwitchToDifferentPath();
            return;
        }

        float bindSeconds = captureDuration;
        
        // Apply detention cho PlayerController hoặc InfectedController
        if (targetController != null)
        {
            targetController.ApplyNPCDetention(bindSeconds);
            StunVFX.Show(targetController, bindSeconds);
            _escortController = targetController;
        }
        else if (infectedController != null)
        {
            infectedController.ApplyNPCDetention(bindSeconds);
            // StunVFX.Show() chỉ hỗ trợ PlayerController, bỏ qua VFX cho Infected
            // Infected sử dụng InfectedController, không thể escort như PlayerController
            // Chỉ stun tại chỗ
            ClearHunt();
            SwitchToDifferentPath();
            Debug.Log($"[NPCCubeAttack] {target.name} (Infected) bị NPC trói {bindSeconds:F0}s tại chỗ.", this);
            return;
        }
        
        Debug.Log($"[NPCCubeAttack] {target.name} bị NPC trói {bindSeconds:F0}s.", this);

        Transform prison = FindDetentionPoint();
        if (prison == null)
        {
            ClearHunt();
            SwitchToDifferentPath();
            return;
        }

        _target = target;
        _isEscorting = true;
        _hasLockedEncounter = false;
        _escortDeadline = Time.time + escortTimeoutSeconds;
        _movement.SetSpeedMultiplier(escortSpeedMultiplier);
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
        _movement.SetSpeedMultiplier(1f);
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

    private void UpdateAlreadyAttackedLabel()
    {
        EnsureAlreadyAttackedLabel();
        bool visible = !_isEscorting && _showAlreadyAttackedLabel;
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
    }
}
