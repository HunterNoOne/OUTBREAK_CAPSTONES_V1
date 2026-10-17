using System.Collections;
using UnityEngine;
using Outbreak.Interaction;
using OUTBREAK.DCA;
using OUTBREAK.Game;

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

        [Header("Morse Transmitter Reference")]
        [Tooltip("Bảng đèn Morse liên kết với cửa này. Để trống sẽ tự động tìm.")]
        [SerializeField] private MorseLightTransmitter morseTransmitter;

        [Header("Interaction Settings")]
        [SerializeField] private string interactionPrompt = "Nhập Mật Khẩu Cửa";
        [SerializeField] private float maxInteractDistance = 3.0f;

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
        private bool _isPowered = true;
        private int _localWrongAttempts = 0;
        private float _localLockoutTimer = 0f;

        public BioAutoDoorController TargetDoorController => targetDoorController;
        public MorseLightTransmitter MorseTransmitter => morseTransmitter;
        public string TargetPassword => _targetPassword;
        public string[] MorseCodes => _morseCodes;
        public bool IsUnlocked => _isUnlocked || (targetDoorController != null && targetDoorController.IsMorseUnlocked);
        public float MaxInteractDistance => maxInteractDistance;

        public bool IsLockedOut => (targetDoorController != null && targetDoorController.IsLockedOut) || (_localLockoutTimer > 0f);
        public float RemainingLockoutTime
        {
            get
            {
                if (targetDoorController != null && targetDoorController.RemainingLockoutTime > 0f)
                    return targetDoorController.RemainingLockoutTime;
                return _localLockoutTimer;
            }
        }
        public int WrongAttempts => (targetDoorController != null && targetDoorController.WrongAttempts > 0) ? targetDoorController.WrongAttempts : _localWrongAttempts;

        public bool IsPowered
        {
            get
            {
                if (_isPowered) return true;
                if (targetDoorController != null && targetDoorController.IsPowered) return true;
                return false;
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
            if (!IsPowered) return "Bảng mật khẩu chưa có điện (Cần sửa máy điều áp / biến áp)";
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
            if (IsLockedOut)
            {
                Debug.LogWarning($"[DoorPasswordBoard] Bàn phím đang bị khóa {RemainingLockoutTime:F1}s!");
                if (PasswordDoorUI.Instance != null)
                {
                    PasswordDoorUI.Instance.HandleSubmitResult(false, WrongAttempts, RemainingLockoutTime);
                }
                return;
            }

            FindMorseTransmitter();

            int inputInt = -1;
            int.TryParse(inputCode, out inputInt);

            // Kiểm tra mật mã:
            // Chấp nhận ĐÚNG nếu inputCode khớp với bất kỳ nguồn nào sau:
            // 1) Mã mà bảng đèn Morse đang phát thực tế (morseTransmitter.CurrentPassword)
            // 2) HOẶC mã được lưu trong controller của cửa (targetDoorController.PasswordCode)
            // 3) HOẶC mã _targetPassword đã cache
            bool isMatch = false;

            if (morseTransmitter != null && morseTransmitter.CurrentPassword >= 0 && inputInt == morseTransmitter.CurrentPassword)
            {
                isMatch = true;
            }
            else if (targetDoorController != null && targetDoorController.PasswordCode >= 0 && inputInt == targetDoorController.PasswordCode)
            {
                isMatch = true;
            }
            else if (!string.IsNullOrEmpty(_targetPassword) && inputCode == _targetPassword)
            {
                isMatch = true;
            }

            if (isMatch)
            {
                _localWrongAttempts = 0;
                _localLockoutTimer = 0f;
                Debug.Log($"[DoorPasswordBoard] Mật khẩu {inputCode} CHÍNH XÁC! Đang mở cửa...");

                UnlockDoor();

                if (PasswordDoorUI.Instance != null)
                {
                    PasswordDoorUI.Instance.HandleSubmitResult(true, 0, 0f);
                }
            }
            else
            {
                _localWrongAttempts++;
                Debug.LogWarning($"[DoorPasswordBoard] Mật khẩu {inputCode} SAI (Lần {_localWrongAttempts}/3)! Đèn Morse: {(morseTransmitter != null ? morseTransmitter.CurrentPassword.ToString("D4") : "null")}, Cửa: {(targetDoorController != null ? targetDoorController.PasswordCode.ToString("D4") : "null")}");

                if (audioSource != null && sfxWrong != null)
                    audioSource.PlayOneShot(sfxWrong);

                if (targetDoorController != null)
                {
                    targetDoorController.PlayAlarmAudio();
                }

                float lockout = 0f;
                if (_localWrongAttempts >= 3)
                {
                    lockout = 15f;
                    _localLockoutTimer = lockout;
                    _localWrongAttempts = 0;

                    if (targetDoorController != null)
                    {
                        targetDoorController.GenerateNewPasswordCode();
                    }
                }

                if (PasswordDoorUI.Instance != null)
                {
                    PasswordDoorUI.Instance.HandleSubmitResult(false, _localWrongAttempts, lockout);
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
        }

        private void Start()
        {
            if (targetDoorController == null)
            {
                FindTargetDoor();
            }

            // Nếu cửa được bảo vệ bằng mật khẩu và chưa được mở khóa, đảm bảo cửa ở trạng thái đóng khóa lúc bắt đầu
            if (targetDoorController != null && !IsUnlocked)
            {
                targetDoorController.SetPasswordBoard(this);
                targetDoorController.LockDoorClosed();
            }
        }

        private void Update()
        {
            if (_localLockoutTimer > 0f)
            {
                _localLockoutTimer -= Time.deltaTime;
                if (_localLockoutTimer < 0f) _localLockoutTimer = 0f;
            }
        }

        public void FindMorseTransmitter()
        {
            if (morseTransmitter != null) return;

            var transmitters = FindObjectsByType<MorseLightTransmitter>(FindObjectsSortMode.None);
            if (transmitters != null && transmitters.Length > 0)
            {
                morseTransmitter = transmitters[0];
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

            // Nếu không nằm trong cùng hierarchy, quét tìm cửa gần nhất trong bán kính 10m
            if (targetDoorController == null)
            {
                float closestDist = 10f;
                foreach (var door in FindObjectsByType<BioAutoDoorController>(FindObjectsSortMode.None))
                {
                    float d = Vector3.Distance(transform.position, door.transform.position);
                    if (d < closestDist)
                    {
                        closestDist = d;
                        targetDoorController = door;
                    }
                }
            }

            if (targetDoorController != null && targetDoorController.PasswordBoard == null)
            {
                targetDoorController.SetPasswordBoard(this);
            }

            FindMorseTransmitter();
        }

        /// <summary>
        /// Đồng bộ mật mã mới nhất từ Bảng đèn Morse hoặc BioAutoDoorController.
        /// Đảm bảo mật khẩu trên Keypad luôn khớp chính xác với những gì DCA nhìn thấy trên đèn.
        /// </summary>
        public void UpdatePasswordFromDoor()
        {
            FindMorseTransmitter();

            // 1. Nguồn ưu tiên cao nhất: Bảng đèn Morse đang phát thực tế
            if (morseTransmitter != null && morseTransmitter.CurrentPassword >= 0)
            {
                _targetPassword = morseTransmitter.CurrentPassword.ToString("D4");
            }
            // 2. Nguồn ưu tiên 2: Cửa có mật mã hợp lệ
            else if (targetDoorController != null && targetDoorController.PasswordCode >= 0)
            {
                _targetPassword = targetDoorController.PasswordCode.ToString("D4");
            }
            // 3. Fallback: Nếu chưa có thì khởi tạo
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
                _morseCodes[i] = MorseDigits[digit];
            }
        }

        // ── Trigger Zone Backup (Đảm bảo 100% bấm E là mở UI) ─────────────────────

        private void OnTriggerStay(Collider other)
        {
            if (!IsPowered || _isUnlocked) return;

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
            _isUnlocked = true;

            // Mở đúng cửa này thông qua BioAutoDoorController (Đồng bộ qua Fusion RPC)
            if (targetDoorController != null)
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
                task.ReportComplete();

            Debug.Log($"[DoorPasswordBoard] Mật khẩu chính xác! ĐÃ MỞ CỬA: {(targetDoorController != null ? targetDoorController.name : gameObject.name)}");
        }
    }
}
