using System.Collections.Generic;
using Fusion;
using OUTBREAK.Core;
using OUTBREAK.Game;
using Outbreak.Game;
using Outbreak.Infected;
using UnityEngine;

namespace OUTBREAK.NPC
{
    /// <summary>
    /// AI Điều Khiển NPC_Robot:
    /// 1. Tự động tuần tra lặp vòng trên NPC_Robot_Path.
    /// 2. Khi phát hiện người chơi Infected: Đuổi theo và trói trong 15 giây.
    /// 3. Bỏ qua hoàn toàn người chơi DCA và Survivor.
    /// 4. Sau khi trói xong: Hồi chiêu 20 giây, đồng thời tìm waypoint gần nhất của path cũ để quay lại tuần tra tiếp.
    /// 5. Nhận lệnh điều chuyển từ DCA Tablet: Đi vào NPC_Finding_Path để chuyển sang NPC_Robot_Path khác.
    /// </summary>
    [SelectionBase]
    [RequireComponent(typeof(Collider))]
    public class NPCRobot : NetworkBehaviour
    {
        public enum RobotState
        {
            Patrol,                 // Tuần tra bình thường trên currentPatrolPath
            ChaseInfected,          // Phát hiện Infected, đang truy đuổi để trói
            ReturnToOldPath,        // Sau khi trói, quay lại waypoint gần nhất của path cũ
            ReturnViaFindingPath,   // Sau khi trói bị đi quá xa: mượn waypoint gần nhất của NPC_Finding_Path để quay về lại NPC_Robot_Path cũ
            TransitFindingPath      // Nhận lệnh từ DCA Tablet, đang đi qua NPC_Finding_Path để sang path mới
        }

        [Header("Định Danh & Cấu Hình Cơ Bản")]
        [Tooltip("Tên định danh Robot hiển thị trên DCA Tablet (VD: Robot 1, Robot 2)")]
        [SerializeField] private string robotName = "NPC_Robot_1";

        [Tooltip("Lộ trình tuần tra hiện tại")]
        [SerializeField] private NPCRobotPath currentPatrolPath;

        [Tooltip("Tuyến trung gian kết nối các khu vực. Nếu để trống, tự tìm trong Scene")]
        [SerializeField] private NPCFindingPath findingPath;

        [Header("Thông Số Di Chuyển")]
        [SerializeField, Min(0.5f)] private float moveSpeed = 3.8f;
        [SerializeField, Min(0.5f)] private float chaseSpeed = 5.2f;
        [SerializeField, Min(0.1f)] private float arrivalThreshold = 0.5f;
        [SerializeField, Min(10f)] private float rotationSpeed = 360f;
        [SerializeField] private LayerMask obstacleMask = ~0;

        [Header("Tác Chiến & Trói Infected")]
        [SerializeField, Min(1f)] private float detectionRange = 14f;
        [SerializeField, Range(10f, 360f)] private float fieldOfView = 180f;
        [SerializeField, Min(0.5f)] private float attackDistance = 1.8f;
        [Tooltip("Thời gian trói người chơi Infected (giây)")]
        [SerializeField, Min(1f)] private float restrainDuration = 15f;
        [Tooltip("Thời gian hồi chiêu sau khi trói (giây) trước khi được phép trói tiếp")]
        [SerializeField, Min(1f)] private float postAttackCooldown = 20f;

        [Header("Điều Khiển Từ DCA Tablet")]
        [Tooltip("Khoảng cách tiếp cận path mới để coi là đã đến nơi và thoát khỏi Finding Path")]
        [SerializeField, Min(0.5f)] private float newPathArrivalDistance = 2.0f;

        // Trạng thái nội bộ
        private RobotState _currentState = RobotState.Patrol;
        private PlayerState _targetInfected;
        private float _attackCooldownTimer = 0f;
        private int _currentWaypointIndex = 0;
        private int _findingWaypointIndex = 0;
        private NPCRobotPath _targetNewPatrolPath;
        private bool _hasEnteredFindingPath = false;

        public string RobotName => string.IsNullOrEmpty(robotName) ? gameObject.name : robotName;
        public NPCRobotPath CurrentPatrolPath => currentPatrolPath;
        public RobotState CurrentState => _currentState;
        public float CooldownRemaining => Mathf.Max(0f, _attackCooldownTimer);

        public override void Spawned()
        {
            base.Spawned();
            InitRobot();
        }

        private void Start()
        {
            InitRobot();
        }

        private void InitRobot()
        {
            if (currentPatrolPath == null)
            {
                NPCRobotPath closestPath = null;
                float closestDist = float.MaxValue;
                var allPaths = FindObjectsByType<NPCRobotPath>(FindObjectsSortMode.None);
                foreach (var p in allPaths)
                {
                    if (p == null || p.WaypointCount == 0) continue;
                    int wpIdx = p.GetClosestWaypointIndex(transform.position);
                    float d = Vector3.Distance(transform.position, p.GetWaypointPosition(wpIdx));
                    if (d < closestDist)
                    {
                        closestDist = d;
                        closestPath = p;
                    }
                }
                currentPatrolPath = closestPath;
            }

            if (findingPath == null)
            {
                findingPath = FindAnyObjectByType<NPCFindingPath>();
            }

            if (currentPatrolPath != null)
            {
                _currentWaypointIndex = currentPatrolPath.GetClosestWaypointIndex(transform.position);
            }
        }

        public override void FixedUpdateNetwork()
        {
            // Chỉ Server/Host xử lý logic AI và di chuyển (State Authority)
            if (!HasServerAuthority()) return;

            UpdateAILogic(Runner.DeltaTime);
        }

        private void Update()
        {
            // Fallback khi chạy Offline / Editor test không có Fusion Runner
            if (Object == null || !Object.IsValid || Runner == null)
            {
                UpdateAILogic(Time.deltaTime);
            }
        }

        private bool HasServerAuthority()
        {
            if (Object != null && Object.IsValid && Runner != null)
            {
                return Runner.IsServer || HasStateAuthority;
            }
            return true;
        }

        private void UpdateAILogic(float deltaTime)
        {
            // Cập nhật cooldown sau tấn công
            if (_attackCooldownTimer > 0f)
            {
                _attackCooldownTimer -= deltaTime;
            }

            switch (_currentState)
            {
                case RobotState.Patrol:
                    HandlePatrolState(deltaTime);
                    break;

                case RobotState.ChaseInfected:
                    HandleChaseState(deltaTime);
                    break;

                case RobotState.ReturnToOldPath:
                    HandleReturnToOldPathState(deltaTime);
                    break;

                case RobotState.ReturnViaFindingPath:
                    HandleReturnViaFindingPathState(deltaTime);
                    break;

                case RobotState.TransitFindingPath:
                    HandleTransitFindingPathState(deltaTime);
                    break;
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // 1. TRẠNG THÁI TUẦN TRA (PATROL)
        // ─────────────────────────────────────────────────────────────────────
        private void HandlePatrolState(float deltaTime)
        {
            // Kiểm tra quét tìm người chơi Infected trong tầm nhìn
            if (_attackCooldownTimer <= 0f)
            {
                PlayerState visibleInfected = ScanForInfectedTarget();
                if (visibleInfected != null)
                {
                    _targetInfected = visibleInfected;
                    _currentState = RobotState.ChaseInfected;
                    Debug.Log($"<color=orange>[NPC_Robot] {RobotName} phát hiện Infected ({visibleInfected.name})! Bắt đầu truy đuổi.</color>", this);
                    return;
                }
            }

            // Nếu không có lộ trình tuần tra, đứng yên
            if (currentPatrolPath == null || currentPatrolPath.WaypointCount == 0) return;

            Vector3 targetPos = currentPatrolPath.GetWaypointPosition(_currentWaypointIndex);
            float dist = MoveTowards(targetPos, moveSpeed, deltaTime);

            if (dist <= arrivalThreshold)
            {
                _currentWaypointIndex = currentPatrolPath.GetNextIndex(_currentWaypointIndex);
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // 2. TRẠNG THÁI TRUY ĐUỔI & TRÓI INFECTED (CHASE & RESTRAIN)
        // ─────────────────────────────────────────────────────────────────────
        private void HandleChaseState(float deltaTime)
        {
            // Nếu mục tiêu bị mất hoặc không còn hợp lệ, quay về path cũ
            if (_targetInfected == null || !IsValidInfectedTarget(_targetInfected))
            {
                AbandonChaseAndReturn();
                return;
            }

            Vector3 targetPos = _targetInfected.transform.position;
            float dist = MoveTowards(targetPos, chaseSpeed, deltaTime);

            // Đạt cự ly trói (attackDistance)
            if (dist <= attackDistance)
            {
                ExecuteRestrain(_targetInfected);
            }
        }

        private void ExecuteRestrain(PlayerState target)
        {
            InfectedController infectedCtrl = target.GetComponent<InfectedController>();
            if (infectedCtrl != null)
            {
                // Trói người chơi infected trong 15 giây
                infectedCtrl.ApplyNPCDetention(restrainDuration);
                StunVFX.Show(infectedCtrl, restrainDuration);
            }

            Debug.Log($"<color=cyan>[NPC_Robot] {RobotName} ĐÃ TRÓI INFECTED ({target.name}) TRONG {restrainDuration:F0} GIÂY!</color>", this);

            // Kích hoạt thời gian hồi chiêu 20 giây
            _attackCooldownTimer = postAttackCooldown;
            _targetInfected = null;

            // Xác định lộ trình quay về: tìm waypoint gần nhất của NPC_Finding_Path hoặc NPC_Robot_Path
            DetermineReturnRoute();
        }

        private void AbandonChaseAndReturn()
        {
            _targetInfected = null;
            DetermineReturnRoute();
        }

        /// <summary>
        /// Tìm waypoint gần nhất giữa NPC_Finding_Path và NPC_Robot_Path cũ để quay về sau khi tấn công.
        /// </summary>
        private void DetermineReturnRoute()
        {
            if (currentPatrolPath == null || currentPatrolPath.WaypointCount == 0)
            {
                _currentState = RobotState.Patrol;
                return;
            }

            Vector3 myPos = transform.position;
            int closestRobotPathIdx = currentPatrolPath.GetClosestWaypointIndex(myPos);
            Vector3 closestRobotPathPos = currentPatrolPath.GetWaypointPosition(closestRobotPathIdx);
            float distToRobotPath = Vector3.Distance(myPos, closestRobotPathPos);

            // Quét tìm waypoint gần nhất của các NPCFindingPath trong Scene (nếu đi quá xa khỏi path cũ)
            NPCFindingPath bestFindingPath = null;
            int bestFindingWpIdx = 0;
            float closestFindingDist = float.MaxValue;

            NPCFindingPath[] allFinding = FindObjectsByType<NPCFindingPath>(FindObjectsSortMode.None);
            foreach (var fp in allFinding)
            {
                if (fp == null || fp.WaypointCount == 0) continue;
                int wpIdx = fp.GetClosestWaypointIndex(myPos);
                Vector3 wpPos = fp.GetWaypointPosition(wpIdx);
                float d = Vector3.Distance(myPos, wpPos);
                if (d < closestFindingDist)
                {
                    closestFindingDist = d;
                    bestFindingPath = fp;
                    bestFindingWpIdx = wpIdx;
                }
            }

            // Nếu waypoint của Finding Path gần hơn waypoint của Robot Path cũ (do rượt đuổi đi quá xa)
            if (bestFindingPath != null && closestFindingDist < distToRobotPath)
            {
                findingPath = bestFindingPath;
                _findingWaypointIndex = bestFindingWpIdx;
                _currentWaypointIndex = closestRobotPathIdx;
                _hasEnteredFindingPath = false;
                _currentState = RobotState.ReturnViaFindingPath;
                Debug.Log($"[NPC_Robot] {RobotName} sau khi trói Infected bị đi quá xa ({distToRobotPath:F1}m tới path cũ). Tìm thấy waypoint #{_findingWaypointIndex} của {findingPath.FindingPathName} gần hơn ({closestFindingDist:F1}m). Vào Finding Path để quay về lại {currentPatrolPath.PathName}.", this);
            }
            else
            {
                _currentWaypointIndex = closestRobotPathIdx;
                _currentState = RobotState.ReturnToOldPath;
                Debug.Log($"[NPC_Robot] {RobotName} bắt đầu hồi chiêu {postAttackCooldown:F0}s và quay về trực tiếp waypoint #{_currentWaypointIndex} của path cũ ({currentPatrolPath.PathName}) cự ly {distToRobotPath:F1}m.", this);
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // 3. TRẠNG THÁI QUAY LẠI PATH CŨ (RETURN TO OLD PATH)
        // ─────────────────────────────────────────────────────────────────────
        private void HandleReturnToOldPathState(float deltaTime)
        {
            if (currentPatrolPath == null || currentPatrolPath.WaypointCount == 0)
            {
                _currentState = RobotState.Patrol;
                return;
            }

            Vector3 targetPos = currentPatrolPath.GetWaypointPosition(_currentWaypointIndex);
            float dist = MoveTowards(targetPos, moveSpeed, deltaTime);

            if (dist <= arrivalThreshold)
            {
                // Đã về đến waypoint của path cũ -> quay lại tuần tra bình thường
                _currentState = RobotState.Patrol;
                _currentWaypointIndex = currentPatrolPath.GetNextIndex(_currentWaypointIndex);
                Debug.Log($"[NPC_Robot] {RobotName} đã trở lại {currentPatrolPath.PathName}. Tiếp tục tuần tra.", this);
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // 3B. TRẠNG THÁI MƯỢN FINDING PATH ĐỂ QUAY VỀ LẠI PATH CŨ KHI ĐI QUÁ XA
        // ─────────────────────────────────────────────────────────────────────
        private void HandleReturnViaFindingPathState(float deltaTime)
        {
            if (currentPatrolPath == null || currentPatrolPath.WaypointCount == 0)
            {
                _currentState = RobotState.Patrol;
                return;
            }

            int closestRobotPathIdx = currentPatrolPath.GetClosestWaypointIndex(transform.position);
            Vector3 closestRobotPathPos = currentPatrolPath.GetWaypointPosition(closestRobotPathIdx);
            float distToRobotPath = Vector3.Distance(transform.position, closestRobotPathPos);

            // BƯỚC 1: ĐI VÀO WAYPOINT GẦN NHẤT CỦA NPC_Finding_Path
            if (!_hasEnteredFindingPath)
            {
                Vector3 entryWpPos = findingPath.GetWaypointPosition(_findingWaypointIndex);
                float distToEntry = MoveTowards(entryWpPos, moveSpeed, deltaTime);

                if (distToEntry <= arrivalThreshold)
                {
                    _hasEnteredFindingPath = true;
                    Debug.Log($"[NPC_Robot] {RobotName} ĐÃ VÀO {findingPath.FindingPathName} tại waypoint #{_findingWaypointIndex} để quay về lại {currentPatrolPath.PathName}.", this);
                }
                return;
            }

            // BƯỚC 2: ĐÃ VÀO FINDING PATH -> KIỂM TRA NẾU ĐÃ TIẾP CẬN LỘ TRÌNH CŨ -> RỜI NPC_Finding_Path!
            if (distToRobotPath <= newPathArrivalDistance)
            {
                _currentWaypointIndex = closestRobotPathIdx;
                _currentState = RobotState.ReturnToOldPath;
                _hasEnteredFindingPath = false;
                Debug.Log($"<color=green>[NPC_Robot] {RobotName} đã tiếp cận {currentPatrolPath.PathName} ({distToRobotPath:F1}m). RỜI {findingPath.FindingPathName} và quay về lại lộ trình tuần tra cũ.</color>", this);
                return;
            }

            // Đi theo các waypoint của Finding Path để dẫn về phía Robot Path cũ
            if (findingPath != null && findingPath.WaypointCount > 0)
            {
                Vector3 targetFindingWp = findingPath.GetWaypointPosition(_findingWaypointIndex);
                float distToWp = MoveTowards(targetFindingWp, moveSpeed, deltaTime);

                if (distToWp <= arrivalThreshold)
                {
                    int count = findingPath.WaypointCount;
                    int nextPlus = findingPath.Loop ? (_findingWaypointIndex + 1) % count : _findingWaypointIndex + 1;
                    int nextMinus = findingPath.Loop ? (_findingWaypointIndex - 1 + count) % count : _findingWaypointIndex - 1;

                    float distPlus = (nextPlus < count || findingPath.Loop) ? Vector3.Distance(findingPath.GetWaypointPosition(nextPlus), closestRobotPathPos) : float.MaxValue;
                    float distMinus = (nextMinus >= 0 || findingPath.Loop) ? Vector3.Distance(findingPath.GetWaypointPosition(nextMinus), closestRobotPathPos) : float.MaxValue;

                    if (distPlus < distMinus && (nextPlus < count || findingPath.Loop))
                    {
                        _findingWaypointIndex = nextPlus;
                    }
                    else if (nextMinus >= 0 || findingPath.Loop)
                    {
                        _findingWaypointIndex = nextMinus;
                    }
                    else
                    {
                        // Đã đi hết các điểm của Finding Path -> Rời Finding Path đi thẳng về waypoint path cũ
                        _currentWaypointIndex = closestRobotPathIdx;
                        _currentState = RobotState.ReturnToOldPath;
                        _hasEnteredFindingPath = false;
                        Debug.Log($"[NPC_Robot] {RobotName} đã đi hết các điểm của {findingPath.FindingPathName}. RỜI Finding Path và tiến về {currentPatrolPath.PathName}.", this);
                    }
                }
            }
            else
            {
                _currentWaypointIndex = closestRobotPathIdx;
                _currentState = RobotState.ReturnToOldPath;
                _hasEnteredFindingPath = false;
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // 4. TRẠNG THÁI ĐI QUA FINDING PATH SANG PATH MỚI DO DCA ĐIỀU CHUYỂN
        // ─────────────────────────────────────────────────────────────────────
        private void HandleTransitFindingPathState(float deltaTime)
        {
            if (_targetNewPatrolPath == null)
            {
                _currentState = RobotState.Patrol;
                return;
            }

            // Đi theo các điểm của NPCFindingPath (hỗ trợ Loop)
            if (findingPath != null && findingPath.WaypointCount > 0)
            {
                // BƯỚC 1: TÌM VÀ ĐI VÀO WAYPOINT GẦN NHẤT CỦA NPC_Finding_Path
                if (!_hasEnteredFindingPath)
                {
                    Vector3 entryFindingPos = findingPath.GetWaypointPosition(_findingWaypointIndex);
                    float distToEntry = MoveTowards(entryFindingPos, moveSpeed, deltaTime);

                    if (distToEntry <= arrivalThreshold)
                    {
                        _hasEnteredFindingPath = true;
                        Debug.Log($"<color=cyan>[NPC_Robot] {RobotName} ĐÃ ĐI VÀO NPC_Finding_Path '{findingPath.FindingPathName}' tại waypoint #{_findingWaypointIndex}. Bắt đầu đi theo thứ tự để tìm '{_targetNewPatrolPath.PathName}'...</color>", this);
                    }
                    return; // Trong lúc đang đi vào waypoint của Finding Path, TUYỆT ĐỐI KHÔNG chuyển thẳng sang Robot Path mới!
                }

                // BƯỚC 2: ĐÃ VÀO FINDING PATH -> ĐI THEO THỨ TỰ CHO ĐẾN KHI TÌM THẤY PATH MỚI
                int closestTargetIndex = _targetNewPatrolPath.GetClosestWaypointIndex(transform.position);
                Vector3 closestTargetPos = _targetNewPatrolPath.GetWaypointPosition(closestTargetIndex);
                float distToNewPath = Vector3.Distance(transform.position, closestTargetPos);

                // KIỂM TRA ĐIỀU KIỆN RỜI NPC_Finding_Path VÀ ĐI VÀO NPC_Robot_Path MỚI ĐÃ BỐ TRÍ
                if (distToNewPath <= newPathArrivalDistance)
                {
                    Debug.Log($"<color=green>[NPC_Robot] {RobotName} đã tìm thấy {_targetNewPatrolPath.PathName} ({distToNewPath:F1}m). RỜI {findingPath.FindingPathName} và đi vào {_targetNewPatrolPath.PathName}!</color>", this);
                    ArriveAtNewPatrolPath();
                    return;
                }

                // Di chuyển theo thứ tự các waypoint trên NPC_Finding_Path
                Vector3 currentFindingWpPos = findingPath.GetWaypointPosition(_findingWaypointIndex);
                float distToWp = MoveTowards(currentFindingWpPos, moveSpeed, deltaTime);

                if (distToWp <= arrivalThreshold)
                {
                    int count = findingPath.WaypointCount;
                    int nextPlus = findingPath.Loop ? (_findingWaypointIndex + 1) % count : _findingWaypointIndex + 1;
                    int nextMinus = findingPath.Loop ? (_findingWaypointIndex - 1 + count) % count : _findingWaypointIndex - 1;

                    float distPlus = (nextPlus < count || findingPath.Loop) ? Vector3.Distance(findingPath.GetWaypointPosition(nextPlus), closestTargetPos) : float.MaxValue;
                    float distMinus = (nextMinus >= 0 || findingPath.Loop) ? Vector3.Distance(findingPath.GetWaypointPosition(nextMinus), closestTargetPos) : float.MaxValue;

                    // Lựa chọn waypoint tiếp theo theo thứ tự dẫn về phía path mới tốt nhất
                    if (distPlus < distMinus && (nextPlus < count || findingPath.Loop))
                    {
                        _findingWaypointIndex = nextPlus;
                    }
                    else if (nextMinus >= 0 || findingPath.Loop)
                    {
                        _findingWaypointIndex = nextMinus;
                    }
                    else
                    {
                        // Đã đi hết các điểm của Finding Path không Loop -> rời Finding Path đi thẳng về path mới
                        ArriveAtNewPatrolPath();
                        return;
                    }
                }
            }
            else
            {
                // Fallback nếu Scene không có FindingPath: Đi thẳng đến điểm gần nhất của path mới
                int closestTargetIndex = _targetNewPatrolPath.GetClosestWaypointIndex(transform.position);
                Vector3 closestTargetPos = _targetNewPatrolPath.GetWaypointPosition(closestTargetIndex);
                float dist = MoveTowards(closestTargetPos, moveSpeed, deltaTime);

                if (dist <= arrivalThreshold)
                {
                    ArriveAtNewPatrolPath();
                }
            }
        }

        private void ArriveAtNewPatrolPath()
        {
            currentPatrolPath = _targetNewPatrolPath;
            _targetNewPatrolPath = null;
            _hasEnteredFindingPath = false;
            _currentWaypointIndex = currentPatrolPath.GetClosestWaypointIndex(transform.position);
            _currentState = RobotState.Patrol;

            Debug.Log($"<color=green>[NPC_Robot] {RobotName} ĐÃ ĐẾN VÀ BẮT ĐẦU TUẦN TRA TẠI: {currentPatrolPath.PathName}!</color>", this);
        }

        // ─────────────────────────────────────────────────────────────────────
        // LỆNH ĐIỀU CHUYỂN TỪ DCA TABLET (RPC)
        // ─────────────────────────────────────────────────────────────────────
        /// <summary>
        /// Gọi từ Client (DCA Tablet) để yêu cầu chuyển Robot sang một NPC_Robot_Path khác.
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_RequestChangePath(string targetPathName)
        {
            RequestChangePathInternal(targetPathName);
        }

        /// <summary>
        /// Phương thức điều chuyển trực tiếp (hỗ trợ cả Local/Server/Offline).
        /// </summary>
        public bool RequestChangePath(NPCRobotPath targetPath)
        {
            if (targetPath == null) return false;
            return RequestChangePath(targetPath.PathName);
        }

        public bool RequestChangePath(string targetPathName)
        {
            if (Object != null && Object.IsValid && !HasServerAuthority())
            {
                RPC_RequestChangePath(targetPathName);
                return true;
            }

            return RequestChangePathInternal(targetPathName);
        }

        private bool RequestChangePathInternal(string targetPathName)
        {
            if (string.IsNullOrEmpty(targetPathName)) return false;

            // Tìm đối tượng NPCRobotPath theo tên
            NPCRobotPath[] allPaths = FindObjectsByType<NPCRobotPath>(FindObjectsSortMode.None);
            NPCRobotPath chosenPath = null;

            foreach (var p in allPaths)
            {
                if (p != null && (p.gameObject.name.Equals(targetPathName, System.StringComparison.OrdinalIgnoreCase) || p.PathName.Equals(targetPathName, System.StringComparison.OrdinalIgnoreCase)))
                {
                    chosenPath = p;
                    break;
                }
            }

            if (chosenPath == null)
            {
                Debug.LogWarning($"[NPC_Robot] Không tìm thấy NPC_Robot_Path với tên '{targetPathName}'!", this);
                return false;
            }

            // QUY TẮC BẮT BUỘC: Không cho phép chọn chính path mà Robot đang đứng
            if (chosenPath == currentPatrolPath || string.Equals(chosenPath.gameObject.name, currentPatrolPath?.gameObject.name, System.StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning($"[NPC_Robot] Robot đang tuần tra trên '{currentPatrolPath?.PathName}', không thể chọn lại chính path này!", this);
                return false;
            }

            _targetNewPatrolPath = chosenPath;

            // Tìm NPCFindingPath gần nhất trong Scene
            NPCFindingPath bestFindingPath = null;
            int bestFindingWpIdx = 0;
            float closestFindingDist = float.MaxValue;

            NPCFindingPath[] allFinding = FindObjectsByType<NPCFindingPath>(FindObjectsSortMode.None);
            foreach (var fp in allFinding)
            {
                if (fp == null || fp.WaypointCount == 0) continue;
                int wpIdx = fp.GetClosestWaypointIndex(transform.position);
                Vector3 wpPos = fp.GetWaypointPosition(wpIdx);
                float d = Vector3.Distance(transform.position, wpPos);
                if (d < closestFindingDist)
                {
                    closestFindingDist = d;
                    bestFindingPath = fp;
                    bestFindingWpIdx = wpIdx;
                }
            }

            if (bestFindingPath != null)
            {
                findingPath = bestFindingPath;
                _findingWaypointIndex = bestFindingWpIdx;
            }
            else if (findingPath == null)
            {
                findingPath = FindAnyObjectByType<NPCFindingPath>();
                if (findingPath != null && findingPath.WaypointCount > 0)
                {
                    _findingWaypointIndex = findingPath.GetClosestWaypointIndex(transform.position);
                }
            }

            _hasEnteredFindingPath = false;
            _currentState = RobotState.TransitFindingPath;
            Debug.Log($"<color=yellow>[NPC_Robot] {RobotName} nhận lệnh điều chuyển từ DCA sang: '{chosenPath.PathName}'. Đi tìm waypoint gần nhất #{_findingWaypointIndex} của {findingPath?.FindingPathName ?? "NPC_Finding_Path"} để đi vào...</color>", this);
            return true;
        }

        // ─────────────────────────────────────────────────────────────────────
        // KIỂM TRA MỤC TIÊU & TẦM NHÌN (VISION & TARGET FILTER)
        // ─────────────────────────────────────────────────────────────────────
        private PlayerState ScanForInfectedTarget()
        {
            PlayerState[] allPlayers = FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
            PlayerState bestTarget = null;
            float closestSqr = detectionRange * detectionRange;

            foreach (var candidate in allPlayers)
            {
                if (!IsValidInfectedTarget(candidate)) continue;

                Vector3 offset = candidate.transform.position - transform.position;
                offset.y = 0f;
                float sqrDist = offset.sqrMagnitude;

                if (sqrDist > closestSqr) continue;
                if (!HasLineOfSight(candidate, offset)) continue;

                bestTarget = candidate;
                closestSqr = sqrDist;
            }

            return bestTarget;
        }

        private bool IsValidInfectedTarget(PlayerState candidate)
        {
            if (candidate == null || !candidate.gameObject.activeInHierarchy) return false;

            // BỎ QUA HOÀN TOÀN DCA VÀ SURVIVOR (CHỈ TẤN CÔNG INFECTED)
            if (candidate.CurrentRole != PlayerRole.Infected) return false;

            // Nếu người chơi đã bị gục ngã (Incapacitated) thì bỏ qua
            if (candidate.IsIncapacitated) return false;

            // Nếu Infected đang trong trạng thái bị Stun / Detained thì không trói chồng
            InfectedController infectedCtrl = candidate.GetComponent<InfectedController>();
            if (infectedCtrl != null && infectedCtrl.IsStunned) return false;

            return true;
        }

        private bool HasLineOfSight(PlayerState target, Vector3 flatOffset)
        {
            float dist = flatOffset.magnitude;
            if (dist <= 0.05f) return true;

            // Kiểm tra góc nhìn Field Of View
            if (Vector3.Angle(transform.forward, flatOffset / dist) > fieldOfView * 0.5f) return false;

            // Raycast kiểm tra vật cản
            Vector3 eyes = transform.position + Vector3.up * 1.0f;
            Vector3 targetBody = target.transform.position + Vector3.up * 1.0f;
            Vector3 rayDir = targetBody - eyes;

            if (Physics.Raycast(eyes, rayDir.normalized, out RaycastHit hit, rayDir.magnitude, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                return hit.transform == target.transform || hit.transform.IsChildOf(target.transform);
            }
            return true;
        }

        // ─────────────────────────────────────────────────────────────────────
        // DI CHUYỂN & XOAY HƯỚNG
        // ─────────────────────────────────────────────────────────────────────
        private float MoveTowards(Vector3 destination, float speed, float deltaTime)
        {
            Vector3 diff = destination - transform.position;
            diff.y = 0f;
            float dist = diff.magnitude;

            if (dist > 0.02f)
            {
                Quaternion targetRot = Quaternion.LookRotation(diff);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotationSpeed * deltaTime);

                Vector3 step = diff.normalized * (speed * deltaTime);
                if (step.magnitude > dist) step = diff;

                transform.position += step;
            }

            return dist;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRange);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackDistance);
        }
    }
}
