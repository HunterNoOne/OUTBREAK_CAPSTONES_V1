using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_AI_NAVIGATION || UNITY_ENGINE_AI
using UnityEngine.AI;
#endif

/// <summary>
/// NPCCubePatrol - AI Khối vuông tự động tuần tra vòng quanh bản đồ,
/// khi phát hiện người chơi sẽ giật mình, tự động né tránh và tìm góc khuất/vật chắn để lẩn trốn.
/// </summary>
[SelectionBase]
[RequireComponent(typeof(Collider))]
public class NPCCubePatrol : MonoBehaviour
{
    public enum NPCState
    {
        Patrol,     // Tuần tra tự động quanh bản đồ
        Alert,      // Nghi ngờ / Phát hiện thoáng qua
        Flee,       // Đang tháo chạy / né xa khỏi người chơi
        TakeCover,  // Đang di chuyển vào vị trí nấp sau vật cản
        Hidden      // Đã nấp an toàn sau vật cản, theo dõi người chơi
    }

    // ── Serialized Fields (Khớp chính xác với NPC_CubePatrol.prefab) ───────────────
    [Header("=== 1. PATROL SETTINGS ===")]
    [Tooltip("Transform cha chứa các điểm Waypoints hoặc đối tượng NPCPatrolPath")]
    [SerializeField] private Transform _patrolPath;

    [Tooltip("Danh sách các điểm tuần tra thủ công (nếu không dùng _patrolPath)")]
    [SerializeField] private List<Transform> waypoints = new List<Transform>();

    [Tooltip("Tự động tạo lộ trình đi vòng quanh bản đồ nếu không gán waypoints")]
    [SerializeField] private bool autoGenerateMapPerimeter = true;

    [Tooltip("Tâm bản đồ cho chế độ tự tạo lộ trình")]
    [SerializeField] private Vector3 mapCenter = Vector3.zero;

    [Tooltip("Kích thước bản đồ (chiều rộng X và Z) để đi vòng quanh viền")]
    [SerializeField] private Vector2 mapPerimeterSize = new Vector2(30f, 30f);

    [Tooltip("Tốc độ di chuyển khi tuần tra")]
    [SerializeField] private float moveSpeed = 3.5f;

    [Tooltip("Khoảng cách được coi là đã đến điểm mốc (mét)")]
    [SerializeField] private float arrivalThreshold = 0.5f;

    [Tooltip("Tốc độ xoay hướng (độ/giây)")]
    [SerializeField] private float rotationSpeed = 120f;

    [Tooltip("Thời gian dừng quan sát tại mỗi điểm tuần tra (giây)")]
    [SerializeField] private float waitTime = 0.5f;

    [Header("=== 2. BOBBING & ANIMATION ===")]
    [Tooltip("Bật hiệu ứng khối vuông nhấp nhô sống động khi di chuyển")]
    [SerializeField] private bool enableBob = true;

    [Tooltip("Biên độ nhấp nhô (mét)")]
    [SerializeField] private float bobHeight = 0.12f;

    [Tooltip("Tần số nhấp nhô")]
    [SerializeField] private float bobSpeed = 2.5f;

    [Header("=== 3. PLAYER DETECTION ===")]
    [Tooltip("Bán kính phát hiện người chơi tầm xa (mét)")]
    [SerializeField] private float detectionRadius = 14f;

    [Tooltip("Góc nhìn phía trước hình nón (độ)")]
    [SerializeField] private float fieldOfView = 130f;

    [Tooltip("Bán kính cảm biến tiệm cận (phát hiện cả khi người chơi ở sau lưng)")]
    [SerializeField] private float panicProximityRadius = 4.5f;

    [Tooltip("Layer vật cản che khuất tầm nhìn (Tường, đồ vật, Map...)")]
    [SerializeField] private LayerMask obstacleLayer = ~0;

    [Header("=== 4. EVASION & HIDING SETTINGS ===")]
    [Tooltip("Tốc độ khi hoảng sợ bỏ chạy / né tránh người chơi")]
    [SerializeField] private float fleeSpeed = 6.2f;

    [Tooltip("Khoảng cách tối thiểu an toàn để quay lại tuần tra (mét)")]
    [SerializeField] private float safeDistance = 16f;

    [Tooltip("Bán kính quét tìm kiếm vật cản để nấp (mét)")]
    [SerializeField] private float coverSearchRadius = 15f;

    [Tooltip("Thời gian chờ trong chỗ nấp trước khi kiểm tra tiếp tục tuần tra (giây)")]
    [SerializeField] private float hideWaitDuration = 3.0f;

    [Header("=== 5. FEEDBACK & VISUALS ===")]
    [Tooltip("Hiển thị chữ 3D trạng thái trên đầu khối vuông")]
    [SerializeField] private bool showOverheadStatus = true;

    [Tooltip("Màu khi Tuần tra yên bình")]
    [SerializeField] private Color patrolColor = new Color(0.0f, 0.9f, 0.7f, 1f); // Xanh ngọc

    [Tooltip("Màu khi Báo động / Nghi ngờ")]
    [SerializeField] private Color alertColor = new Color(1.0f, 0.85f, 0.0f, 1f); // Vàng

    [Tooltip("Màu khi Hoảng loạn né chạy")]
    [SerializeField] private Color fleeColor = new Color(1.0f, 0.25f, 0.1f, 1f); // Đỏ cam

    [Tooltip("Màu khi Nấp an toàn")]
    [SerializeField] private Color hiddenColor = new Color(0.5f, 0.25f, 0.9f, 1f); // Tím sẫm

    // ── Internal Runtime State ────────────────────────────────────────
    private NPCState _currentState = NPCState.Patrol;
    private List<Vector3> _patrolPoints = new List<Vector3>();
    private int _currentPatrolIndex = 0;
    private float _waitTimer = 0f;
    private float _hideTimer = 0f;
    private Transform _detectedPlayer;
    private Vector3 _targetCoverPoint;
    private bool _hasTargetCover = false;

    // Components
    private Renderer _cubeRenderer;
    private Rigidbody _rigidbody;
    private Collider _movementCollider;
    private readonly RaycastHit[] _movementHits = new RaycastHit[16];
    private const float CollisionSkinWidth = 0.05f;
#if UNITY_AI_NAVIGATION || UNITY_ENGINE_AI
    private NavMeshAgent _navAgent;
#endif
    private MaterialPropertyBlock _propBlock;
    private TextMesh _overheadTextMesh;
    private float _baseLocalY;
    private float _hopYOffset = 0f;
    private float _hopVelocity = 0f;

    // ── FPS Opt: Throttle DetectPlayers – không scan mỗi frame ──────────────────────────
    private float _nextDetectTime = 0f;
    private const float DetectInterval = 0.1f; // tối đa 10 lần/giây thay vì 60+
    private readonly List<Transform> _cachedPlayerTransforms = new List<Transform>(8);

    // Properties public cho UI/Editor đọc
    public NPCState CurrentState => _currentState;
    public Transform DetectedPlayer => _detectedPlayer;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _movementCollider = GetComponent<Collider>();
#if UNITY_AI_NAVIGATION || UNITY_ENGINE_AI
        _navAgent = GetComponent<NavMeshAgent>();
#endif
        if (_cubeRenderer == null)
            _cubeRenderer = GetComponentInChildren<Renderer>();

        _propBlock = new MaterialPropertyBlock();
        _baseLocalY = transform.position.y;

        // Nếu có Rigidbody, đảm bảo kinematic để tự điều khiển mượt mà
        if (_rigidbody != null)
        {
            _rigidbody.isKinematic = true;
            _rigidbody.useGravity = false;
        }

        // Tạo chữ trạng thái 3D nếu cần
        if (showOverheadStatus)
        {
            CreateOverheadText();
        }
    }

    private void Start()
    {
        InitializePatrolRoute();
        SetState(NPCState.Patrol);
    }

    // ── FPS Opt: xóa cache khi NPC được bật lại để tìm player mới ──
    private void OnEnable()  => _cachedPlayerTransforms.Clear();

    /// <summary>Gọi khi player mới join/leave để NPC quét lại danh sách.</summary>
    public void InvalidatePlayerCache() => _cachedPlayerTransforms.Clear();

    private void Update()
    {
        float dt = Time.deltaTime;

        // ── FPS Opt: chỉ quét tìm player tối đa 10 lần/giây, không phải mỗi frame ──
        if (Time.time >= _nextDetectTime)
        {
            _nextDetectTime = Time.time + DetectInterval;
            DetectPlayers();
        }

        // 2. Cập nhật máy trạng thái (FSM)
        UpdateStateMachine(dt);

        // 3. Cập nhật hoạt ảnh nhấp nhô & nhảy giật mình
        UpdateVisualBobbing(dt);

        // 4. Cập nhật UI chữ 3D trên đầu hướng về Camera
        UpdateOverheadBillboard();
    }

    // ─────────────────────────────────────────────────────────────────
    // 1. LỘ TRÌNH TUẦN TRA QUANH BẢN ĐỒ
    // ─────────────────────────────────────────────────────────────────
    private void InitializePatrolRoute()
    {
        _patrolPoints.Clear();

        // Prefab không thể lưu reference đến GameObject chỉ tồn tại trong Scene.
        // Tự liên kết route chuẩn khi NPC được đặt thủ công hoặc scene vừa load.
        ResolveScenePatrolPath();

        // Cách 1: Lấy từ _patrolPath nếu là script NPCPatrolPath hoặc object cha chứa con
        if (_patrolPath != null)
        {
            NPCPatrolPath pathComp = _patrolPath.GetComponent<NPCPatrolPath>();
            if (pathComp != null && pathComp.WaypointCount > 0)
            {
                _patrolPoints.AddRange(pathComp.GetWaypoints());
            }
            else if (_patrolPath.childCount > 0)
            {
                foreach (Transform child in _patrolPath)
                {
                    if (child != null) _patrolPoints.Add(child.position);
                }
            }
            else
            {
                _patrolPoints.Add(_patrolPath.position);
            }
        }

        // Cách 2: Lấy từ danh sách waypoints thủ công
        if (_patrolPoints.Count == 0 && waypoints != null && waypoints.Count > 0)
        {
            foreach (Transform t in waypoints)
            {
                if (t != null) _patrolPoints.Add(t.position);
            }
        }

        // Cách 3: Tự động tính toán đường đi vòng quanh chu vi bản đồ (Auto Perimeter)
        if (_patrolPoints.Count == 0 && autoGenerateMapPerimeter)
        {
            GeneratePerimeterWaypoints();
        }

        // Fallback: nếu vẫn trống, tạo 4 điểm quanh vị trí hiện tại
        if (_patrolPoints.Count == 0)
        {
            Vector3 center = transform.position;
            float size = 10f;
            _patrolPoints.Add(center + new Vector3(-size, 0, -size));
            _patrolPoints.Add(center + new Vector3( size, 0, -size));
            _patrolPoints.Add(center + new Vector3( size, 0,  size));
            _patrolPoints.Add(center + new Vector3(-size, 0,  size));
        }

        _currentPatrolIndex = 0;
    }

    private void ResolveScenePatrolPath()
    {
        if (_patrolPath != null) return;

        // Ưu tiên route mà menu OUTBREAK tạo ra.
        GameObject namedRoute = GameObject.Find("NPC_PatrolPath_Route");
        if (namedRoute != null)
        {
            _patrolPath = namedRoute.transform;
            return;
        }

        // Nếu người dùng đổi tên route, lấy NPCPatrolPath đầu tiên trong Scene.
        NPCPatrolPath[] routes = FindObjectsByType<NPCPatrolPath>(FindObjectsSortMode.None);
        if (routes.Length > 0)
            _patrolPath = routes[0].transform;
    }

    /// <summary>
    /// Tự động dò tìm kích thước bản đồ trong Scene và tạo 8 điểm mốc viền bao quanh map
    /// </summary>
    private void GeneratePerimeterWaypoints()
    {
        Vector3 center = mapCenter;
        Vector2 size = mapPerimeterSize;

        // Cố gắng tìm Object đại diện Map trong Scene để lấy Bounds chính xác
        GameObject mapRoot = GameObject.FindWithTag("Respawn");
        if (mapRoot == null)
        {
            var allTransforms = FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (var t in allTransforms)
            {
                if (t.name.StartsWith("[MAP_") || t.name.Contains("MapRoot") || t.name.Contains("Facility"))
                {
                    mapRoot = t.gameObject;
                    break;
                }
            }
        }

        if (mapRoot != null)
        {
            Renderer[] renderers = mapRoot.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds combinedBounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    combinedBounds.Encapsulate(renderers[i].bounds);
                }
                center = combinedBounds.center;
                center.y = transform.position.y;
                // Lùi vào trong 10% để không bị áp sát tường ngoài
                size = new Vector2(combinedBounds.size.x * 0.75f, combinedBounds.size.z * 0.75f);
            }
        }

        float hx = Mathf.Max(8f, size.x * 0.5f);
        float hz = Mathf.Max(8f, size.y * 0.5f);
        float y = transform.position.y;

        // Tạo lộ trình hình bát giác bo quanh viền map
        Vector3[] perimeter = new Vector3[]
        {
            center + new Vector3(-hx,        0, -hz * 0.5f),
            center + new Vector3(-hx * 0.5f, 0, -hz),
            center + new Vector3( hx * 0.5f, 0, -hz),
            center + new Vector3( hx,        0, -hz * 0.5f),
            center + new Vector3( hx,        0,  hz * 0.5f),
            center + new Vector3( hx * 0.5f, 0,  hz),
            center + new Vector3(-hx * 0.5f, 0,  hz),
            center + new Vector3(-hx,        0,  hz * 0.5f)
        };

        for (int i = 0; i < perimeter.Length; i++)
        {
            perimeter[i].y = y;
            _patrolPoints.Add(perimeter[i]);
        }
    }

    // ─────────────────────────────────────────────────────────────────
    // 2. PHÁT HIỆN NGƯỜI CHƠI (PLAYER DETECTION)
    // ─────────────────────────────────────────────────────────────────
    private void DetectPlayers()
    {
        Transform bestPlayer = null;
        float closestDist = float.MaxValue;

        // ── FPS Opt: Refresh cached player list (rẻ hơn FindObjectsByType mỗi lần) ──
        _cachedPlayerTransforms.RemoveAll(t => t == null);
        if (_cachedPlayerTransforms.Count == 0)
        {
            // Chỉ scan lại khi list rỗng (player mới join hoặc chưa có ai)
            var found = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var p in found)
                if (p != null && p.gameObject.activeInHierarchy)
                    _cachedPlayerTransforms.Add(p.transform);

            if (_cachedPlayerTransforms.Count == 0)
            {
                // Fallback: tag
                GameObject[] tagged = GameObject.FindGameObjectsWithTag("Player");
                foreach (var go in tagged)
                    if (go != gameObject) _cachedPlayerTransforms.Add(go.transform);
            }
        }

        // 1. Tìm player gần nhất từ cached list
        foreach (var pt in _cachedPlayerTransforms)
        {
            if (pt == null) continue;
            float dist = Vector3.Distance(transform.position, pt.position);
            if (dist < closestDist)
            {
                closestDist = dist;
                bestPlayer = pt;
            }
        }

        // 2. Fallback: MainCamera
        if (bestPlayer == null && Camera.main != null)
        {
            float dist = Vector3.Distance(transform.position, Camera.main.transform.position);
            if (dist <= detectionRadius)
            {
                bestPlayer = Camera.main.transform;
                closestDist = dist;
            }
        }

        if (bestPlayer == null)
        {
            _detectedPlayer = null;
            return;
        }

        // Kiểm tra xem người chơi này có thực sự "thấy được" hay không
        bool canSeePlayer = false;

        // Trường hợp A: Quá gần (Panic Proximity)
        if (closestDist <= panicProximityRadius)
        {
            canSeePlayer = true;
        }
        // Trường hợp B: Trong tầm nhìn xa và trong góc hình nón FOV
        else if (closestDist <= detectionRadius)
        {
            Vector3 dirToPlayer = (bestPlayer.position - transform.position).normalized;
            dirToPlayer.y = 0;
            float angle = Vector3.Angle(transform.forward, dirToPlayer);

            if (angle <= fieldOfView * 0.5f)
            {
                Vector3 eyeOrigin = transform.position + Vector3.up * 0.5f;
                Vector3 playerTarget = bestPlayer.position + Vector3.up * 0.8f;
                Vector3 rayDir = (playerTarget - eyeOrigin).normalized;
                float rayDist = Vector3.Distance(eyeOrigin, playerTarget);

                if (Physics.Raycast(eyeOrigin, rayDir, out RaycastHit hit, rayDist, obstacleLayer))
                {
                    if (hit.transform == bestPlayer || hit.transform.IsChildOf(bestPlayer))
                        canSeePlayer = true;
                }
                else
                {
                    canSeePlayer = true;
                }
            }
        }

        if (canSeePlayer)
        {
            _detectedPlayer = bestPlayer;
            if (_currentState == NPCState.Patrol || _currentState == NPCState.Alert)
            {
                TriggerPanicHop();
                SetState(NPCState.Flee);
            }
            else if (_currentState == NPCState.Hidden && closestDist <= panicProximityRadius)
            {
                TriggerPanicHop();
                SetState(NPCState.Flee);
            }
        }
        else
        {
            _detectedPlayer = null;
            if (_currentState != NPCState.Patrol)
                ReturnToPatrolRoute();
        }
    }

    // ─────────────────────────────────────────────────────────────────
    // 3. MÁY TRẠNG THÁI (FINITE STATE MACHINE)
    // ─────────────────────────────────────────────────────────────────
    private void UpdateStateMachine(float dt)
    {
        switch (_currentState)
        {
            case NPCState.Patrol:
                UpdatePatrolState(dt);
                break;

            case NPCState.Alert:
                UpdateAlertState(dt);
                break;

            case NPCState.Flee:
                UpdateFleeState(dt);
                break;

            case NPCState.TakeCover:
                UpdateTakeCoverState(dt);
                break;

            case NPCState.Hidden:
                UpdateHiddenState(dt);
                break;
        }
    }

    private void SetState(NPCState newState)
    {
        if (_currentState == newState) return;
        _currentState = newState;

        switch (newState)
        {
            case NPCState.Patrol:
                ApplyMaterialColor(patrolColor);
                SetOverheadText("[TUẦN TRA] 🚶", patrolColor);
                SetSpeed(moveSpeed);
                break;

            case NPCState.Alert:
                ApplyMaterialColor(alertColor);
                SetOverheadText("[BÁO ĐỘNG!] ❓", alertColor);
                SetSpeed(moveSpeed * 1.2f);
                break;

            case NPCState.Flee:
                ApplyMaterialColor(fleeColor);
                SetOverheadText("[NÉ TRỐN!] ⚠️", fleeColor);
                SetSpeed(fleeSpeed);
                break;

            case NPCState.TakeCover:
                ApplyMaterialColor(fleeColor);
                SetOverheadText("[TÌM CHỖ NẤP] 🛡️", alertColor);
                SetSpeed(fleeSpeed * 1.1f);
                break;

            case NPCState.Hidden:
                ApplyMaterialColor(hiddenColor);
                SetOverheadText("[ĐÃ TRỐN AN TOÀN] 🤫", hiddenColor);
                SetSpeed(0f);
                _hideTimer = hideWaitDuration;
                break;
        }
    }

    // ── Hành vi Tuần tra ──
    private void UpdatePatrolState(float dt)
    {
        if (_patrolPoints.Count == 0) return;

        Vector3 targetPoint = _patrolPoints[_currentPatrolIndex];
        targetPoint.y = transform.position.y;

        float dist = Vector3.Distance(transform.position, targetPoint);

        if (dist <= arrivalThreshold)
        {
            _waitTimer += dt;
            if (_waitTimer >= waitTime)
            {
                _waitTimer = 0f;
                _currentPatrolIndex = (_currentPatrolIndex + 1) % _patrolPoints.Count;
            }
        }
        else
        {
            MoveTowardsTarget(targetPoint, moveSpeed, dt);
        }
    }

    // ── Hành vi Cảnh giác ──
    private void UpdateAlertState(float dt)
    {
        if (_detectedPlayer != null)
        {
            // Quay mặt hướng về người chơi
            Vector3 lookDir = (_detectedPlayer.position - transform.position).normalized;
            lookDir.y = 0;
            if (lookDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(lookDir);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotationSpeed * 1.5f * dt);
            }
        }
    }

    // ── Hành vi Né dạt / Tháo chạy (Flee) ──
    private void UpdateFleeState(float dt)
    {
        if (_detectedPlayer == null)
        {
            ReturnToPatrolRoute();
            return;
        }

        Vector3 dangerPos = _detectedPlayer != null ? _detectedPlayer.position : (transform.position - transform.forward * 4f);
        float distToPlayer = Vector3.Distance(transform.position, dangerPos);

        // Hướng chạy ngược lại hoàn toàn với người chơi
        Vector3 fleeDir = (transform.position - dangerPos).normalized;
        fleeDir.y = 0;

        // Tránh va chạm với tường khi đang chạy trốn (Obstacle Avoidance Whisker Raycasts)
        fleeDir = ComputeObstacleAvoidanceDirection(fleeDir);

        Vector3 moveDest = transform.position + fleeDir * 5.0f;
        moveDest.y = transform.position.y;

        MoveTowardsTarget(moveDest, fleeSpeed, dt);

        // Nếu đã dạt đủ xa khỏi người chơi (> safeDistance), tìm chỗ nấp gần đó
        if (distToPlayer >= safeDistance * 0.7f)
        {
            if (TryFindCoverPoint(dangerPos, out Vector3 coverPos))
            {
                _targetCoverPoint = coverPos;
                _hasTargetCover = true;
                SetState(NPCState.TakeCover);
            }
            else if (distToPlayer >= safeDistance)
            {
                // Rất xa và không còn thấy -> Trở về tuần tra
                SetState(NPCState.Patrol);
            }
        }
    }

    // ── Hành vi Di chuyển vào vị trí nấp (Take Cover) ──
    private void UpdateTakeCoverState(float dt)
    {
        if (!_hasTargetCover)
        {
            SetState(NPCState.Flee);
            return;
        }

        Vector3 target = _targetCoverPoint;
        target.y = transform.position.y;

        float dist = Vector3.Distance(transform.position, target);

        if (dist <= 0.8f)
        {
            SetState(NPCState.Hidden);
        }
        else
        {
            MoveTowardsTarget(target, fleeSpeed * 1.1f, dt);
        }
    }

    // ── Hành vi Ẩn nấp (Hidden) ──
    private void UpdateHiddenState(float dt)
    {
        _hideTimer -= dt;

        // Nếu người chơi vẫn ở gần và có nguy cơ phát hiện -> Chờ tiếp
        if (_detectedPlayer != null)
        {
            _hideTimer = hideWaitDuration;
        }

        if (_hideTimer <= 0f)
        {
            // An toàn rồi -> Tiếp tục tuần tra
            SetState(NPCState.Patrol);
        }
    }

    // ─────────────────────────────────────────────────────────────────
    // 4. THUẬT TOÁN TÌM CHỖ NẤP SAU VẬT CẢN (SMART COVER FINDER)
    // ─────────────────────────────────────────────────────────────────
    /// <summary>
    /// Tìm vị trí nấp sau một vật cản (tường, thùng, chướng ngại vật) sao cho
    /// người chơi không thể nhìn thấy NPC (Line of Sight bị che khuất).
    /// </summary>
    private bool TryFindCoverPoint(Vector3 playerPos, out Vector3 bestCoverPos)
    {
        bestCoverPos = Vector3.zero;
        Collider[] nearbyCols = Physics.OverlapSphere(transform.position, coverSearchRadius, obstacleLayer);

        float bestScore = float.MinValue;
        bool found = false;

        foreach (var col in nearbyCols)
        {
            // Bỏ qua chính bản thân NPC và người chơi
            if (col.gameObject == gameObject) continue;
            if (col.transform.IsChildOf(transform)) continue;
            if (col.isTrigger) continue;

            // Tính điểm nấp: nằm ở phía đối diện của vật cản so với người chơi
            Vector3 colCenter = col.bounds.center;
            Vector3 dirFromPlayer = (colCenter - playerPos).normalized;
            dirFromPlayer.y = 0;

            // Điểm nấp nằm sau vật cản cách mép ngoài khoảng 1.2 mét
            float colExtents = Mathf.Max(col.bounds.extents.x, col.bounds.extents.z);
            Vector3 candidateCover = colCenter + dirFromPlayer * (colExtents + 1.2f);
            candidateCover.y = transform.position.y;

            // Kiểm tra điểm nấp này có thực sự bị vật cản che khuất tầm nhìn của người chơi không
            Vector3 checkOrigin = playerPos + Vector3.up * 0.8f;
            Vector3 checkTarget = candidateCover + Vector3.up * 0.5f;
            Vector3 rayDir = (checkTarget - checkOrigin).normalized;
            float rayDist = Vector3.Distance(checkOrigin, checkTarget);

            if (Physics.Raycast(checkOrigin, rayDir, out RaycastHit hit, rayDist, obstacleLayer))
            {
                // Nếu tia nhìn của Player chạm vào vật cản trước khi tới điểm nấp -> ĐÂY LÀ ĐIỂM NẤP HOÀN HẢO!
                float distFromNPC = Vector3.Distance(transform.position, candidateCover);
                float distFromPlayer = Vector3.Distance(playerPos, candidateCover);

                // Ưu tiên điểm nấp gần NPC nhất và xa Player nhất
                float score = distFromPlayer * 1.5f - distFromNPC;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestCoverPos = candidateCover;
                    found = true;
                }
            }
        }

        return found;
    }

    /// <summary>
    /// Thuật toán cảm biến râu tia (Whisker Raycast) né tường và góc hẹp khi di chuyển
    /// </summary>
    private Vector3 ComputeObstacleAvoidanceDirection(Vector3 desiredDir)
    {
        float rayDist = 2.5f;
        Vector3 origin = transform.position + Vector3.up * 0.5f;

        // Nếu phía trước có vật cản
        if (Physics.Raycast(origin, desiredDir, out RaycastHit hit, rayDist, obstacleLayer))
        {
            // Thử rẽ trái 45 độ hoặc rẽ phải 45 độ
            Vector3 leftDir = Quaternion.Euler(0, -45f, 0) * desiredDir;
            Vector3 rightDir = Quaternion.Euler(0, 45f, 0) * desiredDir;

            bool leftBlocked = Physics.Raycast(origin, leftDir, rayDist * 0.8f, obstacleLayer);
            bool rightBlocked = Physics.Raycast(origin, rightDir, rayDist * 0.8f, obstacleLayer);

            if (!leftBlocked && rightBlocked) return leftDir;
            if (!rightBlocked && leftBlocked) return rightDir;
            if (!leftBlocked && !rightBlocked)
            {
                // Chọn bên lệch xa người chơi hơn
                return leftDir;
            }

            // Nếu cả 2 đều vướng, rẽ ngoặt 90 độ
            return Quaternion.Euler(0, 90f, 0) * desiredDir;
        }

        return desiredDir;
    }

    // ─────────────────────────────────────────────────────────────────
    // 5. ĐIỀU KHIỂN CHUYỂN ĐỘNG (MOVEMENT & STEERING)
    // ─────────────────────────────────────────────────────────────────
    private void MoveTowardsTarget(Vector3 targetPos, float speed, float dt)
    {
        targetPos.y = transform.position.y;

#if UNITY_AI_NAVIGATION || UNITY_ENGINE_AI
        // Cách A: Nếu có NavMeshAgent và đang hoạt động trên NavMesh
        if (_navAgent != null && _navAgent.isOnNavMesh && _navAgent.isActiveAndEnabled)
        {
            _navAgent.speed = speed;
            _navAgent.SetDestination(targetPos);
            return;
        }
#endif

        // Cách B: Tự động điều khiển vật lý / Transform mượt mà (chạy được ở bất kỳ Scene nào mà không cần NavMesh)
        Vector3 dir = (targetPos - transform.position).normalized;
        if (dir.sqrMagnitude > 0.001f)
        {
            // Xoay mặt
            Quaternion targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotationSpeed * dt);

            float requestedStep = Mathf.Min(speed * dt, Vector3.Distance(transform.position, targetPos));
            float allowedStep = GetUnobstructedStep(dir, requestedStep);
            transform.position += dir * allowedStep;
        }
    }

    /// <summary>
    /// Chọn waypoint gần nhất của NPC_PatrolPath_Route rồi tiếp tục vòng lặp vô hạn.
    /// </summary>
    private void ReturnToPatrolRoute()
    {
        _hasTargetCover = false;
        _waitTimer = 0f;

        if (_patrolPoints.Count > 0)
        {
            float closestSqrDistance = float.MaxValue;
            int closestIndex = 0;
            for (int i = 0; i < _patrolPoints.Count; i++)
            {
                Vector3 offset = _patrolPoints[i] - transform.position;
                offset.y = 0f;
                float sqrDistance = offset.sqrMagnitude;
                if (sqrDistance >= closestSqrDistance) continue;
                closestSqrDistance = sqrDistance;
                closestIndex = i;
            }
            _currentPatrolIndex = closestIndex;
        }

        SetState(NPCState.Patrol);
    }

    /// <summary>Ngăn fallback transform movement đi xuyên qua collider của tường/map.</summary>
    private float GetUnobstructedStep(Vector3 direction, float requestedStep)
    {
        if (_movementCollider == null || requestedStep <= 0f) return requestedStep;

        Bounds bounds = _movementCollider.bounds;
        int hitCount = Physics.BoxCastNonAlloc(bounds.center, bounds.extents, direction, _movementHits,
            transform.rotation, requestedStep + CollisionSkinWidth, obstacleLayer, QueryTriggerInteraction.Ignore);

        float allowedStep = requestedStep;
        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = _movementHits[i].collider;
            if (hitCollider == null || hitCollider.transform == transform || hitCollider.transform.IsChildOf(transform))
                continue;
            // Player không phải vật cản đối với NPC tuần tra/né tránh.
            if (hitCollider.GetComponentInParent<PlayerController>() != null) continue;
            allowedStep = Mathf.Min(allowedStep, Mathf.Max(0f, _movementHits[i].distance - CollisionSkinWidth));
        }
        return allowedStep;
    }

    private void SetSpeed(float speed)
    {
#if UNITY_AI_NAVIGATION || UNITY_ENGINE_AI
        if (_navAgent != null && _navAgent.isOnNavMesh)
        {
            _navAgent.speed = speed;
        }
#endif
    }

    // ─────────────────────────────────────────────────────────────────
    // 6. HIỆU ỨNG HÌNH ẢNH, NHẢY GIẬT MÌNH & ĐỔI MÀU TRẠNG THÁI
    // ─────────────────────────────────────────────────────────────────
    private void TriggerPanicHop()
    {
        _hopVelocity = 4.5f; // Lực nhảy giật mình lên trời
    }

    private void UpdateVisualBobbing(float dt)
    {
        // 1. Nhảy giật mình khi hoảng sợ (Panic Hop)
        if (_hopVelocity > 0f || _hopYOffset > 0f)
        {
            _hopYOffset += _hopVelocity * dt;
            _hopVelocity -= 18f * dt; // Trọng lực nhảy
            if (_hopYOffset <= 0f)
            {
                _hopYOffset = 0f;
                _hopVelocity = 0f;
            }
        }

        // 2. Nhấp nhô khi di chuyển (Bobbing)
        float currentBob = 0f;
        if (enableBob && _currentState != NPCState.Hidden)
        {
            float speedFactor = (_currentState == NPCState.Flee || _currentState == NPCState.TakeCover) ? 1.6f : 1.0f;
            currentBob = Mathf.Sin(Time.time * bobSpeed * speedFactor) * bobHeight;
        }

        // Áp dụng độ cao lên model hiển thị
        if (_cubeRenderer != null)
        {
            Vector3 localPos = _cubeRenderer.transform.localPosition;
            localPos.y = currentBob + _hopYOffset;
            _cubeRenderer.transform.localPosition = localPos;
        }
    }

    private void ApplyMaterialColor(Color color)
    {
        if (_cubeRenderer == null) return;

        if (_propBlock == null) _propBlock = new MaterialPropertyBlock();
        _cubeRenderer.GetPropertyBlock(_propBlock);

        // Hỗ trợ cả HDRP/URP (_BaseColor) và Standard (_Color)
        _propBlock.SetColor("_BaseColor", color);
        _propBlock.SetColor("_Color", color);
        _propBlock.SetColor("_EmissionColor", color * 0.4f);

        _cubeRenderer.SetPropertyBlock(_propBlock);
    }

    private void CreateOverheadText()
    {
        GameObject textObj = new GameObject("Overhead_StatusText");
        textObj.transform.SetParent(transform);
        textObj.transform.localPosition = new Vector3(0, 1.4f, 0);

        _overheadTextMesh = textObj.AddComponent<TextMesh>();
        _overheadTextMesh.text = "[TUẦN TRA]";
        _overheadTextMesh.fontSize = 24;
        _overheadTextMesh.characterSize = 0.08f;
        _overheadTextMesh.alignment = TextAlignment.Center;
        _overheadTextMesh.anchor = TextAnchor.MiddleCenter;
        _overheadTextMesh.color = patrolColor;
    }

    private void SetOverheadText(string text, Color color)
    {
        if (_overheadTextMesh != null)
        {
            _overheadTextMesh.text = text;
            _overheadTextMesh.color = color;
        }
    }

    private void UpdateOverheadBillboard()
    {
        if (_overheadTextMesh != null && Camera.main != null)
        {
            _overheadTextMesh.transform.rotation = Quaternion.LookRotation(_overheadTextMesh.transform.position - Camera.main.transform.position);
        }
    }

    // ─────────────────────────────────────────────────────────────────
    // 7. GIZMOS TRONG SCENE VIEW
    // ─────────────────────────────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        // Vòng quét phát hiện người chơi
        Gizmos.color = new Color(1f, 0.9f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        // Vòng cảm biến tiệm cận hoảng sợ
        Gizmos.color = new Color(1f, 0.2f, 0f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, panicProximityRadius);

        // Nón tầm nhìn FOV
        Vector3 forward = transform.forward;
        Vector3 leftRay = Quaternion.Euler(0, -fieldOfView * 0.5f, 0) * forward;
        Vector3 rightRay = Quaternion.Euler(0, fieldOfView * 0.5f, 0) * forward;

        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, leftRay * detectionRadius);
        Gizmos.DrawRay(transform.position, rightRay * detectionRadius);

        // Điểm nấp hiện tại (nếu có)
        if (_hasTargetCover)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawSphere(_targetCoverPoint, 0.5f);
            Gizmos.DrawLine(transform.position, _targetCoverPoint);
        }
    }
}
