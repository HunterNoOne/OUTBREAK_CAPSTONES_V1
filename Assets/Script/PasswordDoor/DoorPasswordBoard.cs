using System.Collections;
using UnityEngine;
using Outbreak.Interaction;
using OUTBREAK.DCA;
using OUTBREAK.Game;
using Outbreak.Game;

namespace Outbreak.PasswordDoor
{
    /// <summary>
    /// Gắn lên Prefab DoorPasswordBoard (Cube hoặc Empty GameObject).
    /// Kéo prefab này làm con của bất kỳ LAB3_Door... (ví dụ: LAB3_Door_11_HUB.001).
    /// 
    /// - Cả 3 role (Survivor, DCA, Infected) đều có thể tiếp cận và bấm E để nhập mật khẩu.
    /// - Khi nhập đúng 4 chữ số theo mã Morse gợi ý, cửa tương ứng (Bio_AutoDoor_Open) sẽ mở ngay lập tức.
    /// - Chỉ mở đúng cửa gắn script này, không mở các cửa khác.
    /// </summary>
    public class DoorPasswordBoard : MonoBehaviour, IInteractable
    {
        [Header("Target Door References")]
        [Tooltip("BioAutoDoorController của cửa cần mở. Để trống sẽ tự động tìm trên GameObject cha.")]
        [SerializeField] private BioAutoDoorController targetDoorController;

        [Tooltip("Animator của cửa. Để trống sẽ tự động tìm trên cửa.")]
        [SerializeField] private Animator targetDoorAnimator;

        [Header("Interaction Settings")]
        [SerializeField] private string interactionPrompt = "Nhập Mật Khẩu Cửa";
#pragma warning disable CS0414
        [SerializeField] private float maxInteractDistance = 3.0f;
#pragma warning restore CS0414

        [Header("Audio (Tùy chọn)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip sfxSuccess;
        [SerializeField] private AudioClip sfxWrong;

        // Mã Morse chuẩn cho các chữ số từ 0 - 9
        public static readonly string[] MorseDigits = new string[10]
        {
            "- - - - -", // 0
            "• - - - -", // 1
            "• • - - -", // 2
            "• • • - -", // 3
            "• • • • -", // 4
            "• • • • •", // 5
            "- • • • •", // 6
            "- - • • •", // 7
            "- - - • •", // 8
            "- - - - •"  // 9
        };

        private string _targetPassword = "";
        private string[] _morseCodes = new string[4];
        private bool _isUnlocked = false;
        private bool _isPowered = false;

        private RoomPowerZone _cachedZone;
        private bool _zoneSearched = false;

        public RoomPowerZone Zone
        {
            get
            {
                if (!_zoneSearched || _cachedZone == null)
                {
                    _cachedZone = GetComponentInParent<RoomPowerZone>();

                    if (_cachedZone == null && RoomPowerZone.AllRooms != null)
                    {
                        foreach (var z in RoomPowerZone.AllRooms)
                        {
                            if (z == null) continue;
                            if (z.PasswordBoard == this) { _cachedZone = z; break; }
                            if (targetDoorController != null && z.RoomDoors != null && z.RoomDoors.Contains(targetDoorController)) { _cachedZone = z; break; }
                            if (targetDoorController != null && z.RoomDoor == targetDoorController) { _cachedZone = z; break; }
                        }
                    }

                    if (_cachedZone == null)
                    {
                        foreach (var z in FindObjectsByType<RoomPowerZone>(FindObjectsSortMode.None))
                        {
                            if (z == null) continue;
                            if (z.PasswordBoard == this) { _cachedZone = z; break; }
                            if (targetDoorController != null && z.RoomDoors != null && z.RoomDoors.Contains(targetDoorController)) { _cachedZone = z; break; }
                            if (targetDoorController != null && z.RoomDoor == targetDoorController) { _cachedZone = z; break; }
                        }
                    }

                    if (_cachedZone != null) _zoneSearched = true;
                }
                return _cachedZone;
            }
        }

        public BioAutoDoorController TargetDoorController => targetDoorController;
        public string TargetPassword => _targetPassword;
        public string[] MorseCodes => _morseCodes;
        public bool IsUnlocked => _isUnlocked || (targetDoorController != null && targetDoorController.IsMorseUnlocked);
        public float MaxInteractDistance => maxInteractDistance;

        public bool IsLockedOut => targetDoorController != null && targetDoorController.IsLockedOut;
        public float RemainingLockoutTime => targetDoorController != null ? targetDoorController.RemainingLockoutTime : 0f;
        public int WrongAttempts => targetDoorController != null ? targetDoorController.WrongAttempts : 0;

        public bool IsPowered
        {
            get
            {
                // 1. Nếu bảng thuộc về 1 RoomPowerZone cụ thể trong Scene: Tuân thủ 100% điện của phòng đó (bắt buộc nối dây E-Box)
                if (Zone != null)
                {
                    return Zone.IsRoomPowered;
                }

                // 2. Nếu có targetDoorController được quản lý điện
                if (targetDoorController != null)
                {
                    return targetDoorController.IsPowered;
                }

                // 3. Fallback theo biến _isPowered
                return _isPowered;
            }
        }

        public void SetPowered(bool powered)
        {
            _isPowered = powered;
        }

        /// <summary>
        /// Cửa có đang đóng do DCA đóng hoặc do khóa từ đầu trận.
        /// </summary>
        public bool IsDoorCurrentlyClosed
        {
            get
            {
                if (IsUnlocked) return false;
                if (targetDoorController != null)
                    return targetDoorController.IsClosed;
                return true;
            }
        }

        // ── IInteractable Implementation ──────────────────────────────────────────
        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;

        public string GetInteractionPrompt(PlayerController player)
        {
            if (!IsPowered)
            {
                if (Zone != null && Zone.HasEBoxes && !Zone.IsRoomPowered)
                    return "Bảng mật khẩu chưa có điện (Cần nối dây điện ở hộp E-Box của phòng)";
                return "Bảng mật khẩu chưa có điện (Cần sửa máy điều áp / biến áp)";
            }
            if (IsUnlocked) return "Cửa đã mở khóa ✓";

            if (IsLockedOut)
            {
                return $"[Khóa {RemainingLockoutTime:F0}s] {interactionPrompt}";
            }

            return $"[E] {interactionPrompt}";
        }

        public bool CanInteract(PlayerController player)
        {
            if (player == null) return false;
            if (IsWaitingForPhase) return false;
            if (!IsPowered) return false;
            if (IsUnlocked) return false;

            // Đảm bảo cửa chưa mở khóa thì luôn ở trạng thái đóng khóa
            if (targetDoorController != null && !targetDoorController.IsClosed && !IsUnlocked)
            {
                targetDoorController.LockDoorClosed();
            }

            // Chỉ tương tác mở bảng mã khi cửa đang bị đóng
            if (!IsDoorCurrentlyClosed) return false;

            // Chỉ chặn Infected hoặc role không hợp lệ khi đã vào mạng
            var state = player.GetComponent<PlayerState>();
            if (state != null)
            {
                if (state.IsInfected) return false;
                if (state.IsNetworkReady && !state.IsSurvivor && !state.IsDCA) return false;
            }

            // Đo khoảng cách gần (bù trừ độ cao từ sàn tới bảng điều khiển trên tường)
            Vector3 diff = transform.position - player.transform.position;
            diff.y = Mathf.Max(0f, Mathf.Abs(diff.y) - 1.5f);
            if (diff.magnitude > maxInteractDistance) return false;

            return true;
        }

        /// <summary>
        /// Cửa là nhiệm vụ của 1 giai đoạn (VD: Kho Mật) nhưng chưa tới giai đoạn đó.
        /// Mở sớm thì task không bao giờ được tính → trận bị kẹt, nên chặn nhập mã.
        /// </summary>
        private bool IsWaitingForPhase
        {
            get
            {
                return TryGetComponent(out Outbreak.Game.GameTaskObject task) && !task.IsTaskActive;
            }
        }

        public void OnInteract(PlayerController player)
        {
            if (!CanInteract(player)) return;
            OpenPasswordCanvas(player);
        }

        public void SubmitPassword(string inputCode)
        {
            if (!IsPowered)
            {
                Debug.LogWarning("[DoorPasswordBoard] Cửa chưa có điện (E-Box chưa được nối dây), không thể xác thực mật mã!");
                BioAutoDoorController.TriggerMorseSubmitResult(false, WrongAttempts, 0f);
                return;
            }

            if (targetDoorController == null)
            {
                FindTargetDoor();
            }

            if (targetDoorController != null)
            {
                targetDoorController.SubmitMorsePassword(inputCode);
            }
            else
            {
                // Fallback nếu không có targetDoorController (offline / unit test)
                bool correct = (inputCode == _targetPassword);
                if (correct)
                {
                    UnlockDoor();
                    BioAutoDoorController.TriggerMorseSubmitResult(true, 0, 0f);
                }
                else
                {
                    if (audioSource != null && sfxWrong != null)
                        audioSource.PlayOneShot(sfxWrong);
                    BioAutoDoorController.TriggerMorseSubmitResult(false, 1, 0f);
                }
            }
        }

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }

        public void SetTargetDoor(BioAutoDoorController door)
        {
            targetDoorController = door;
        }

        // ── Unity Lifecycle ───────────────────────────────────────────────────────

        private void OnEnable()
        {
            BioAutoDoorController.OnMorseCodeChanged += HandleMorseCodeChanged;
            BioAutoDoorController.OnMorseDoorUnlocked += HandleMorseDoorUnlocked;
        }

        private void OnDisable()
        {
            BioAutoDoorController.OnMorseCodeChanged -= HandleMorseCodeChanged;
            BioAutoDoorController.OnMorseDoorUnlocked -= HandleMorseDoorUnlocked;
        }

        private void HandleMorseCodeChanged(BioAutoDoorController door, int code)
        {
            if (door != null && (targetDoorController == null || door == targetDoorController))
            {
                if (targetDoorController == null)
                {
                    targetDoorController = door;
                    door.SetPasswordBoard(this);
                }

                if (code >= 0)
                {
                    _targetPassword = code.ToString("D4");
                    _morseCodes = new string[4];
                    for (int i = 0; i < 4; i++)
                    {
                        int digit = _targetPassword[i] - '0';
                        _morseCodes[i] = (digit >= 0 && digit <= 9) ? MorseDigits[digit] : MorseDigits[0];
                    }
                    Debug.Log($"[DoorPasswordBoard] Đã đồng bộ mã Morse mới từ {door.DoorDisplayName}: {_targetPassword}");
                    return;
                }

                UpdatePasswordFromDoor();
            }
        }

        private void HandleMorseDoorUnlocked(BioAutoDoorController door)
        {
            if (targetDoorController == null || door == targetDoorController)
            {
                _isUnlocked = true;
            }
        }

        private void Awake()
        {
            FindTargetDoor();

            // Tự động tìm Animator nếu chưa gán
            if (targetDoorAnimator == null)
            {
                if (targetDoorController != null)
                    targetDoorAnimator = targetDoorController.GetComponent<Animator>();
                if (targetDoorAnimator == null)
                    targetDoorAnimator = GetComponentInParent<Animator>();
                if (targetDoorAnimator == null)
                    targetDoorAnimator = GetComponentInChildren<Animator>();
            }

            // Đảm bảo có Collider để PlayerInteractionDetector quét được
            var col = GetComponent<Collider>();
            if (col == null)
                col = GetComponentInChildren<Collider>();

            if (col == null)
            {
                var mf = GetComponentInChildren<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = true;
                    mc.isTrigger = true;
                }
                else
                {
                    var box = gameObject.AddComponent<BoxCollider>();
                    box.size = new Vector3(1f, 1f, 1f);
                    box.isTrigger = true;
                }
            }

            UpdatePasswordFromDoor();

            // Đảm bảo có GameTaskObject để hệ thống TaskManager & Navigation Guide theo dõi và hướng dẫn
            var task = GetComponent<GameTaskObject>();
            if (task == null)
            {
                task = gameObject.AddComponent<GameTaskObject>();
                task.displayName = "Mở Cửa Kho Mật (Giải Mã Morse)";
                task.isMandatory = true;
                task.category = TaskCategory.MainObjective;
                task.assignedAct = MatchAct.Act2_Labs;
            }
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.RegisterTask(task);
            }
        }

        private void Start()
        {
            if (targetDoorController == null)
            {
                FindTargetDoor();
            }

            UpdatePasswordFromDoor();

            // Nếu cửa được bảo vệ bằng mật khẩu và chưa được mở khóa, đảm bảo cửa ở trạng thái đóng khóa lúc bắt đầu
            if (targetDoorController != null && !IsUnlocked)
            {
                targetDoorController.SetPasswordBoard(this);
                targetDoorController.LockDoorClosed();
            }
        }

        public void FindTargetDoor()
        {
            // Tự động tìm BioAutoDoorController trên cha nếu chưa gán
            if (targetDoorController == null)
            {
                targetDoorController = GetComponentInParent<BioAutoDoorController>();
                if (targetDoorController == null)
                    targetDoorController = GetComponentInChildren<BioAutoDoorController>();
            }

            // Nếu không nằm trong cùng hierarchy, quét tìm cửa mật mã hoặc cửa gần nhất trong bán kính 10m
            if (targetDoorController == null)
            {
                BioAutoDoorController closestDoor = null;
                float closestDist = 10f;
                foreach (var door in FindObjectsByType<BioAutoDoorController>(FindObjectsSortMode.None))
                {
                    if (door == null) continue;
                    if (door.PasswordBoard == this)
                    {
                        targetDoorController = door;
                        break;
                    }

                    float d = Vector3.Distance(transform.position, door.transform.position);
                    if (d < closestDist)
                    {
                        if (door.IsPasswordProtected || closestDoor == null)
                        {
                            closestDist = d;
                            closestDoor = door;
                        }
                    }
                }

                if (targetDoorController == null)
                {
                    targetDoorController = closestDoor;
                }
            }

            if (targetDoorController != null && targetDoorController.PasswordBoard == null)
            {
                targetDoorController.SetPasswordBoard(this);
            }
        }

        /// <summary>
        /// Đồng bộ mật mã mới nhất từ BioAutoDoorController (đồng bộ qua mạng Fusion)
        /// hoặc tự tạo mật mã ngẫu nhiên mới nếu không gắn trên controller.
        /// Đảm bảo mỗi trận mới 100% đổi sang mật mã khác nhau.
        /// </summary>
        public void UpdatePasswordFromDoor()
        {
            if (targetDoorController == null)
            {
                FindTargetDoor();
            }

            if (targetDoorController != null)
            {
                int code = targetDoorController.PasswordCode;
                if (code < 0)
                {
                    code = targetDoorController.EnsurePasswordGenerated();
                }

                if (code >= 0)
                {
                    _targetPassword = code.ToString("D4");
                }
            }
            else if (string.IsNullOrEmpty(_targetPassword))
            {
                int d0 = Random.Range(0, 10);
                int d1 = Random.Range(0, 10);
                int d2 = Random.Range(0, 10);
                int d3 = Random.Range(0, 10);

                while (d0 == d1 && d1 == d2 && d2 == d3)
                {
                    d3 = Random.Range(0, 10);
                }

                _targetPassword = $"{d0}{d1}{d2}{d3}";
            }

            _morseCodes = new string[4];
            for (int i = 0; i < 4; i++)
            {
                int digit = _targetPassword[i] - '0';
                _morseCodes[i] = (digit >= 0 && digit <= 9) ? MorseDigits[digit] : MorseDigits[0];
            }
        }

        // ── Trigger Zone Backup (Đảm bảo 100% bấm E là mở UI) ─────────────────────

        private void OnTriggerStay(Collider other)
        {
            if (!IsPowered || _isUnlocked) return;
            if (PasswordDoorUI.Instance != null && PasswordDoorUI.Instance.IsOpen) return;

            // Kiểm tra xem đối tượng có phải là người chơi không
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;

            // Chỉ cho phép Survivor hoặc DCA trong khoảng cách gần
            if (!CanInteract(player)) return;

            // Chỉ xử lý phím E trên máy của người chơi đó (Local Player)
            if (player.Object != null && player.Object.IsValid && !player.HasInputAuthority)
                return;

            bool ePressed = false;
            try
            {
                if (UnityEngine.InputSystem.Keyboard.current != null)
                    ePressed = UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame;
            }
            catch { }

            if (!ePressed)
            {
                try { ePressed = Input.GetKeyDown(KeyCode.E); } catch { }
            }

            if (ePressed)
            {
                OpenPasswordCanvas(player);
            }
        }

        // ── Mở Canvas ─────────────────────────────────────────────────────────────

        public void OpenPasswordCanvas(PlayerController player)
        {
            if (!CanInteract(player)) return;
            if (PasswordDoorUI.Instance != null && PasswordDoorUI.Instance.IsOpen) return;

            // Luôn cập nhật mã mới nhất từ cửa trước khi mở canvas
            UpdatePasswordFromDoor();

            if (PasswordDoorUI.Instance == null)
            {
                PasswordDoorUI.Instance = Object.FindFirstObjectByType<PasswordDoorUI>(FindObjectsInactive.Include);
            }

            if (PasswordDoorUI.Instance != null)
            {
                PasswordDoorUI.Instance.Open(player, this);
            }
            else
            {
                Debug.LogError("[DoorPasswordBoard] Không tìm thấy PasswordDoorCanvas trong Scene! Hãy thêm PasswordDoorCanvas vào Scene.");
            }
        }

        // ── Mở Cửa Khi Giải Mã Đúng ──────────────────────────────────────────────

        public void UnlockDoor()
        {
            if (_isUnlocked || (targetDoorController != null && targetDoorController.IsMorseUnlocked))
                return;

            if (!IsPowered)
            {
                Debug.LogWarning("[DoorPasswordBoard] Cửa chưa có điện (E-Box chưa được nối dây), không thể mở cửa!");
                return;
            }

            _isUnlocked = true;

            // Mở ĐỒNG LOẠT TẤT CẢ CỬA thuộc phòng này nếu có RoomPowerZone
            if (Zone != null)
            {
                Zone.UnlockAndOpenAllRoomDoors();
            }
            // Fallback nếu chỉ liên kết với 1 cửa đơn lẻ ngoài phòng
            else if (targetDoorController != null)
            {
                targetDoorController.ForceUnlockAndOpen();
            }
            // Fallback nếu cửa chỉ dùng Animator đơn thuần
            else if (targetDoorAnimator != null)
            {
                targetDoorAnimator.enabled = true;
                targetDoorAnimator.SetTrigger("Open");
                targetDoorAnimator.Play("Bio_AutoDoor_Open");
            }

            if (audioSource != null && sfxSuccess != null)
            {
                audioSource.PlayOneShot(sfxSuccess);
            }

            // Nếu cửa này là 1 nhiệm vụ (VD: "Mở Kho Mật" ở Giai đoạn 2) → báo hoàn thành.
            if (TryGetComponent(out Outbreak.Game.GameTaskObject task))
            {
                task.ReportComplete();
                if (TaskManager.Instance != null)
                {
                    TaskManager.Instance.CompleteTask(task);
                }
            }

            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.ReportFinalDocsCollected();
                TaskManager.Instance.ReportColdStorageAnalyzed();
            }

            Debug.Log($"[DoorPasswordBoard] Mật khẩu chính xác! ĐÃ MỞ CỬA: {(targetDoorController != null ? targetDoorController.name : gameObject.name)}");
        }
    }
}
