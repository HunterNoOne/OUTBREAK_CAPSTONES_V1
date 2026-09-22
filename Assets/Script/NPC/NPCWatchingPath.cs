using System.Collections.Generic;
using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Điều khiển đường đi cho NPC cube tấn công. Script này không tự tạo NPC hoặc
/// chỉnh sửa Scene: gắn nó lên khối NPC đã có và gán các waypoint nếu cần.
///
/// TÍNH NĂNG BỔ SUNG (DCA Spawner):
/// Bật cờ isDCASpawnerInstance trên một GameObject trong Scene (ví dụ: DCA UI canvas).
/// Khi người chơi DCA ấn phím spawnKey (mặc định G), một NPC_Attack_Cube sẽ được
/// tạo ra tại vị trí trước mặt DCA, tự động đăng ký DCA là chỉ huy và ngay lập
/// tức bắt đầu di chuyển + tấn công mọi người chơi trong tầm.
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

    [Header("Collision avoidance")]
    [Tooltip("Layer vật cản NPC không được đi xuyên qua. Để Everything nếu tường dùng layer Default.")]
    [SerializeField] private LayerMask obstacleMask = ~0;
    [Tooltip("Khoảng hở nhỏ giữ NPC đứng trước bề mặt vật cản.")]
    [SerializeField, Min(0f)] private float collisionSkinWidth = 0.05f;

    [Header("DCA command")]
    [Tooltip("Khi bật, NPC sẽ đi theo DCA đã được chỉ định sau khi hết lệnh di chuyển.")]
    [SerializeField] private bool followCommanderAfterCommand;
    [SerializeField, Min(0.1f)] private float commanderFollowDistance = 2f;

    // ── DCA NPC Spawner ────────────────────────────────────────────────────
    [Header("DCA NPC Spawner")]
    [Tooltip("Bật lên nếu GameObject này là bộ phận lắng nghe lệnh tạo NPC của DCA. \n" +
             "Đặt trên 1 GameObject trong Scene (ví dụ: DCA Dashboard Canvas). \n" +
             "Khi DCA ấn phím spawnKey, một NPC_Attack_Cube sẽ được tạo trước mặt DCA.")]
    [SerializeField] private bool isDCASpawnerInstance = false;

    [Tooltip("Prefab NPC tấn công. Gán trực tiếp Assets/Prefab/NPC/NPC_Attack_Cube.prefab tại đây cho bản build.")]
    [SerializeField] private GameObject npcAttackCubePrefab;

    [Tooltip("Phím DCA ấn để tạo NPC tấn công mới (chỉ hoạt động khi isDCASpawnerInstance = true).\n" +
             "Dùng UnityEngine.InputSystem.Key (ví dụ: Key.G).")]
    [SerializeField] private Key spawnKey = Key.G;

    [Tooltip("Khoảng cách spawn NPC phía trước DCA (m). Mặc định 15m để NPC không nằm trong tầm phát hiện 12m của DCA ngay khi vừa spawn.")]
    [SerializeField, Min(0.5f)] private float spawnForwardOffset = 15f;

    [Tooltip("Cooldown (giây) giữa hai lần spawn liên tiếp, chống spam.")]
    [SerializeField, Min(0f)] private float spawnCooldown = 3f;

    [Tooltip("Số lượng NPC tối đa do DCA này tạo ra cùng lúc (0 = không giới hạn).")]
    [SerializeField, Min(0)] private int maxSpawnedNPCs = 5;

    private float _nextSpawnTime;
    private readonly List<GameObject> _spawnedNPCs = new List<GameObject>();
    private static NPCWatchingPath _activeDCASpawner;

    // Giữ đường dẫn này chỉ cho Play Mode trong Editor. Build không thể nạp asset theo
    // đường dẫn Assets/..., nên khi build phải dùng trường npcAttackCubePrefab ở trên.
    private const string EditorAttackCubePrefabPath = "Assets/Prefab/NPC/NPC_Attack_Cube.prefab";

    private int _waypointIndex;
    private float _waitTimer;
    private Vector3 _commandDestination;
    private Vector3 _combatDestination;
    private bool _hasCommandDestination;
    private bool _hasCombatDestination;
    private PlayerState _commander;
    private Collider _movementCollider;
    private readonly RaycastHit[] _collisionHits = new RaycastHit[16];

    public MovementMode CurrentMode { get; private set; } = MovementMode.Patrol;
    public PlayerState Commander => _commander;
    public Vector3 CurrentDestination { get; private set; }

    private void Awake()
    {
        _movementCollider = GetComponent<Collider>();
        CollectChildWaypointsIfEmpty();

        // NPC_Attack_Cube cũng có NPCWatchingPath. Chỉ một object được phép nghe G;
        // nếu không, mỗi NPC vừa spawn sẽ trở thành một spawner mới ở lần bấm tiếp theo.
        if (!isDCASpawnerInstance) return;
        if (_activeDCASpawner == null)
        {
            _activeDCASpawner = this;
        }
        else if (_activeDCASpawner != this)
        {
            isDCASpawnerInstance = false;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSpawnerState() => _activeDCASpawner = null;

    private void Update()
    {
        UpdateMovement(Time.deltaTime);
        if (isDCASpawnerInstance) UpdateDCASpawner();
    }

    /// <summary>
    /// Tự động tạo một spawner-GameObject ẩn khi bất kỳ scene nào load xong.
    /// Không cần đặt gì trong scene thủ công.
    /// </summary>
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureGlobalDCASpawner()
    {
        if (_activeDCASpawner != null) return;

        // Tránh tạo trùng khi scene reload
        foreach (NPCWatchingPath existing in FindObjectsByType<NPCWatchingPath>(FindObjectsSortMode.None))
        {
            if (!existing.isDCASpawnerInstance) continue;
            _activeDCASpawner = existing;
            return;
        }

        GameObject go = new GameObject("[DCA_NPC_Spawner]");
        DontDestroyOnLoad(go);
        NPCWatchingPath spawner = go.AddComponent<NPCWatchingPath>();
        spawner.isDCASpawnerInstance = true;
        _activeDCASpawner = spawner;
        Debug.Log("[NPCWatchingPath] Global DCA spawner được tạo tự động. Bấm G để spawn NPC_Attack_Cube.");
    }

    // ─────────────────────────────────────────────────────────────────────
    // DCA SPAWNER — chạy mỗi frame trên GameObject có isDCASpawnerInstance = true
    // ─────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Cập nhật logic spawner: lắng nghe phím của DCA cục bộ và tạo NPC khi đủ điều kiện.
    /// Tự động được gọi trong Update() khi isDCASpawnerInstance = true.
    /// </summary>
    private void UpdateDCASpawner()
    {
        if (_activeDCASpawner != this) return;
        if (Keyboard.current == null || !Keyboard.current[spawnKey].wasPressedThisFrame) return;

        // Kiểm tra cooldown trước để tránh phải tìm kiếm không cần thiết
        if (Time.time < _nextSpawnTime)
        {
            Debug.Log($"[NPCWatchingPath] Spawn cooldown: còn {_nextSpawnTime - Time.time:F1}s.");
            return;
        }

        // Dọn dẹp các NPC đã bị hủy
        _spawnedNPCs.RemoveAll(npc => npc == null);

        // Kiểm tra giới hạn số lượng
        if (maxSpawnedNPCs > 0 && _spawnedNPCs.Count >= maxSpawnedNPCs)
        {
            Debug.Log($"[NPCWatchingPath] Đã đạt giới hạn {maxSpawnedNPCs} NPC. Không thể spawn thêm.");
            return;
        }

        // Chỉ DCA cục bộ mới được gọi NPC. Không dùng fallback Camera cho role khác.
        if (!TryFindLocalDCAPlayer(out PlayerState localDCA))
        {
            Debug.Log("[NPCWatchingPath] Bỏ qua phím G: người chơi cục bộ không phải DCA hoặc DCA chưa spawn xong.");
            return;
        }

        GameObject prefab = LoadAttackCubePrefab();
        if (prefab == null)
        {
            Debug.LogError("[NPCWatchingPath] Chưa có NPC_Attack_Cube prefab. " +
                           "Gán Assets/Prefab/NPC/NPC_Attack_Cube.prefab vào trường 'Npc Attack Cube Prefab' của DCA spawner.");
            return;
        }

        // Spawn đúng phía trước DCA cục bộ. TryFindLocalDCAPlayer đã đảm bảo localDCA khác null.
        Vector3 fwd = localDCA.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
        else fwd.Normalize();
        Vector3 spawnPos = localDCA.transform.position + fwd * spawnForwardOffset;
        spawnPos.y = localDCA.transform.position.y;

        // Instantiate
        GameObject npcInstance = Instantiate(prefab, spawnPos, Quaternion.identity);
        _spawnedNPCs.Add(npcInstance);
        _nextSpawnTime = Time.time + spawnCooldown;

        // Khởi tạo hành vi của NPC mới. NPCCubeAttack cũng sẽ gắn commander vào NPCWatchingPath.
        NPCWatchingPath npcPath = npcInstance.GetComponent<NPCWatchingPath>();
        NPCCubeAttack npcAttack = npcInstance.GetComponent<NPCCubeAttack>();
        if (npcAttack != null)
        {
            npcAttack.InitializeForDCASpawn(localDCA);
        }
        else if (npcPath != null)
        {
            // Giữ NPC hoạt động được ngay cả khi prefab chưa gắn combat script.
            npcPath.InitializeAsSpawnedNPC(localDCA);
            Debug.LogWarning("[NPCWatchingPath] NPC_Attack_Cube thiếu component NPCCubeAttack.");
        }
        else
        {
            Debug.LogWarning("[NPCWatchingPath] NPC_Attack_Cube thiếu cả NPCWatchingPath lẫn NPCCubeAttack.");
        }

        Debug.Log($"[NPCWatchingPath] ✅ NPC_Attack_Cube spawn tại {spawnPos}" +
                  $" (chỉ huy: {localDCA.name}).");
    }

    /// <summary>
    /// Tìm PlayerState của người chơi cục bộ đang có role DCA.
    /// Hoạt động cả trong Editor (Play mode) lẫn khi có Fusion runner.
    /// </summary>
    private static bool TryFindLocalDCAPlayer(out PlayerState localDCA)
    {
        localDCA = null;

        // Thử tìm qua NetworkManager nếu đang chạy online
        NetWorkManager net = NetWorkManager.Instance;
        if (net != null && net.runner != null && net.runner.IsRunning)
        {
            PlayerRole localRole = PlayerRoleRegistry.GetRole(net.runner.LocalPlayer);
            if (localRole != PlayerRole.DCA) return false;

            foreach (PlayerState ps in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
            {
                if (ps.Object != null && ps.Object.HasInputAuthority && ps.CurrentRole == PlayerRole.DCA)
                {
                    localDCA = ps;
                    return true;
                }
            }
            return false;
        }

        // Fallback: Editor play mode — lấy PlayerState DCA đầu tiên tìm thấy
        foreach (PlayerState ps in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
        {
            if (ps.CurrentRole != PlayerRole.DCA) continue;
            localDCA = ps;
            return true;
        }
        return false;
    }

    private GameObject LoadAttackCubePrefab()
    {
        if (npcAttackCubePrefab != null) return npcAttackCubePrefab;

#if UNITY_EDITOR
        // Play Mode cần spawn ngay từ vị trí asset mà người dùng yêu cầu,
        // không cần di chuyển/copy prefab sang Resources.
        return AssetDatabase.LoadAssetAtPath<GameObject>(EditorAttackCubePrefabPath);
#else
        return null;
#endif
    }

    /// <summary>
    /// Gọi ngay sau khi NPC được Instantiate để gắn DCA chỉ huy và cho NPC tự động
    /// theo sau DCA (hoặc đứng yên nếu không tìm thấy mục tiêu chiến đấu nào).
    /// </summary>
    public void InitializeAsSpawnedNPC(PlayerState dcaCommander)
    {
        if (dcaCommander != null)
        {
            _commander = dcaCommander;
            followCommanderAfterCommand = true;          // Sau lệnh sẽ theo DCA
            _hasCommandDestination = false;
            _hasCombatDestination = false;
            CurrentMode = MovementMode.FollowDCA;        // Ngay lập tức đi theo DCA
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
