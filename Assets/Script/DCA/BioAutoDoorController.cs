using System.Collections;
using UnityEngine;
using Fusion;
using OUTBREAK.Core;
using Outbreak.PasswordDoor;
using Outbreak.Game;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Điều khiển Bio_AutoDoor – cửa 1 tấm trượt theo trục Y (localPosition.y).
    /// Chuyển động do Animator đảm nhiệm (clip Closed: Y 2.78→0, clip Open: Y 0→2.78).
    ///
    /// BẢO VỆ XZ: Script cache localPosition.x và localPosition.z lúc Awake,
    /// restore sau mỗi frame để Animation Clip không bao giờ dịch chuyển cửa theo X/Z,
    /// dù clip có bị record nhầm hay không.
    ///
    /// Mỗi Bio_AutoDoor instance giữ nguyên vị trí XZ đã bố trí sẵn trong Scene.
    /// </summary>
    public class BioAutoDoorController : NetworkBehaviour
    {
        // ─── Inspector ────────────────────────────────────────────────────────────

        [Header("Door Info")]
        [Tooltip("Tên hiển thị trên nút bấm DCA Dashboard")]
        [SerializeField] private string doorDisplayName = "Bio Door";

        [Header("Animator Setup (BẮT BUỘC)")]
        [Tooltip("Animator gắn trên Bio_AutoDoor – đính kèm Bio_AutoDoor Controller")]
        [SerializeField] private Animator doorAnimator;

        [Tooltip("Tên Trigger 'Close' trong Animator Controller")]
        [SerializeField] private string triggerClose = "Close";

        [Tooltip("Tên Trigger 'Open' trong Animator Controller")]
        [SerializeField] private string triggerOpen = "Open";

        [Tooltip("Tên State 'Closed' trong Animator Controller (dùng để freeze sau khi đóng)")]
        [SerializeField] private string stateNameClosed = "Bio_AutoDoor_Closed";

        [Tooltip("Tên State 'Open' trong Animator Controller (dùng để freeze sau khi mở)")]
        [SerializeField] private string stateNameOpen = "Bio_AutoDoor_Open";

        [Header("Timing")]
        [Tooltip("Giây cửa đóng trước khi tự mở lại")]
        [SerializeField] private float lockdownDuration = 45f;

        [Tooltip("Cooldown chống spam sau khi mở lại")]
        [SerializeField] private float actionCooldown = 15f;

        [Tooltip("Cửa khóa sẵn từ đầu trận, chỉ mở khi nhập đúng mật khẩu (VD: Cửa Kho Mật).")]
        [SerializeField] private bool startLockedForPassword = false;

        [Header("Audio (Tùy chọn)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip sfxClose;
        [SerializeField] private AudioClip sfxOpen;
        [SerializeField] private AudioClip sfxAlarm;
        [SerializeField] private float infectedAlertDuration = 5f;

        [Header("Password Protection (Tùy chọn)")]
        [Tooltip("Bảng nhập mật khẩu gắn trên cửa này (nếu có). Cửa có mật khẩu sẽ luôn đóng khóa và không tự mở khi có điện.")]
        [SerializeField] private DoorPasswordBoard passwordBoard;

        public DoorPasswordBoard PasswordBoard
        {
            get => passwordBoard;
            set => passwordBoard = value;
        }

        public void SetPasswordBoard(DoorPasswordBoard board)
        {
            passwordBoard = board;
        }

        public bool IsPasswordProtected
        {
            get
            {
                if (passwordBoard != null) return true;
                passwordBoard = GetComponentInChildren<DoorPasswordBoard>(true);
                if (passwordBoard != null) return true;
                passwordBoard = GetComponentInParent<DoorPasswordBoard>(true);
                if (passwordBoard != null) return true;

                // Tự động tìm DoorPasswordBoard trong Scene có targetDoorController là cửa này hoặc trong bán kính 10m
                float closestDist = 10f;
                foreach (var pb in FindObjectsByType<DoorPasswordBoard>(FindObjectsSortMode.None))
                {
                    if (pb.TargetDoorController == this)
                    {
                        passwordBoard = pb;
                        return true;
                    }
                    float d = Vector3.Distance(transform.position, pb.transform.position);
                    if (d < closestDist)
                    {
                        closestDist = d;
                        passwordBoard = pb;
                    }
                }
                return passwordBoard != null;
            }
        }

        public bool IsPasswordUnlocked => (passwordBoard != null && passwordBoard.IsUnlocked) || IsMorseUnlocked;

        // ─── Cache vị trí XZ gốc của từng cửa ───────────────────────────────────
        // Lưu lại X và Z lúc Awake; restore mỗi LateUpdate để Animator
        // không bao giờ được dịch cửa ra khỏi vị trí đã bố trí trong Scene.
        private float _originX;
        private float _originZ;
        private bool  _originCached;

        // ─── Networked State ──────────────────────────────────────────────────────

        /// <summary>true = cửa đang đóng/khóa</summary>
        [Networked] public NetworkBool NetworkedIsClosed { get; set; }

        /// <summary>true = cửa được cấp điện bình thường; false = mất điện</summary>
        [Networked] public NetworkBool NetworkedIsPowered { get; set; } = true;

        /// <summary>Giây còn lại cho đến khi tự mở</summary>
        [Networked] public float NetworkedRemainingTimer { get; set; }

        /// <summary>Giây cooldown sau khi mở lại</summary>
        [Networked] public float NetworkedCooldownTimer { get; set; }

        /// <summary>Mã 4 chữ số Morse ngẫu nhiên cho cửa trong trận này (đồng bộ qua mạng Fusion)</summary>
        [Networked] public int NetworkedPasswordCode { get; set; } = -1;

        /// <summary>Số lần nhập sai mật mã liên tiếp (sai 3 lần sẽ khóa 15s và đổi mã mới)</summary>
        [Networked] public int NetworkedWrongAttempts { get; set; }

        /// <summary>Bộ đếm thời gian bị khóa bàn phím khi nhập sai 3 lần (15 giây)</summary>
        [Networked] public float NetworkedLockoutTimer { get; set; }

        /// <summary>Đã được giải mã thành công chưa</summary>
        [Networked] public NetworkBool NetworkedIsMorseUnlocked { get; set; }

        // ─── Events cho MG4 Morse ───────────────────────────────────────────────
        public static event System.Action<Vector3, float> OnMorseAlarmTriggered;
        public static event System.Action<BioAutoDoorController> OnMorseDoorUnlocked;
        public static event System.Action<int> OnMorseCodeChanged;
        public static event System.Action<bool, int, float> OnMorseSubmitResult;

        // ─── Local State (Editor / Offline Test) ─────────────────────────────────

        private bool   _localIsClosed;
        private bool   _localIsPowered = true;
        private float  _localRemainingTimer;
        private float  _localCooldownTimer;
        private int    _localPasswordCode = -1;
        private int    _localWrongAttempts = 0;
        private float  _localLockoutTimer = 0f;
        private bool   _localIsMorseUnlocked = false;

        public bool IsPowered
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsPowered : _localIsPowered;
            set
            {
                if (Object != null && Object.IsValid && HasStateAuthority)
                    NetworkedIsPowered = value;
                else
                    _localIsPowered = value;
            }
        }

        public void SetPowerState(bool powered)
        {
            IsPowered = powered;
            if (!powered)
            {
                // Khi mất điện, cửa đóng sập khẩn cấp để bảo vệ khu vực
                if (!IsClosed)
                {
                    if (Object != null && Object.IsValid)
                    {
                        if (HasStateAuthority)
                        {
                            NetworkedIsClosed = true;
                            RPC_SyncCloseSound();
                            ApplyAnimatorState(true);
                        }
                        else
                        {
                            RPC_RequestClose();
                        }
                    }
                    else
                    {
                        _localIsClosed = true;
                        PlaySFX(true);
                        ApplyAnimatorState(true);
                    }
                }
            }
            else
            {
                // Khi có điện trở lại:
                // Nếu là cửa mật khẩu chưa giải mã thì TUYỆT ĐỐI KHÔNG tự mở cửa!
                if (IsPasswordProtected && !IsPasswordUnlocked)
                {
                    Debug.Log($"[BioAutoDoor:{doorDisplayName}] Có điện trở lại: Cửa có bảng mật mã nên giữ nguyên trạng thái khóa đóng chờ người chơi giải mã.");
                    return;
                }

                // Tự động mở lại cửa nếu cửa đang đóng do mất điện (không bị khóa bởi DCA countdown hay mật khẩu)
                if (IsClosed && RemainingLockdownTime <= 0f)
                {
                    RequestOpenDoor();
                }
            }
        }

        // ─── Animation Guard – chỉ gọi SetTrigger khi trạng thái THAY ĐỔI ────────
        // Dùng nullable để lần đầu luôn apply (khi Spawned / Awake).
        private bool? _lastAppliedClosed = null;

        // Coroutine đang chờ freeze sau khi clip Closed chạy xong
        private Coroutine _freezeCoroutine;

        // ─── Properties ──────────────────────────────────────────────────────────

        public string DoorDisplayName      => doorDisplayName;

        /// <summary>Mật mã 4 chữ số của cửa (lấy từ Networked state hoặc local)</summary>
        public int PasswordCode
        {
            get
            {
                if (Object != null && Object.IsValid)
                    return NetworkedPasswordCode;
                return _localPasswordCode;
            }
        }

        public int WrongAttempts
            => (Object != null && Object.IsValid) ? NetworkedWrongAttempts : _localWrongAttempts;

        public float RemainingLockoutTime
            => (Object != null && Object.IsValid) ? NetworkedLockoutTimer : _localLockoutTimer;

        public bool IsLockedOut => RemainingLockoutTime > 0f;

        public bool IsMorseUnlocked
            => (Object != null && Object.IsValid) ? (bool)NetworkedIsMorseUnlocked : _localIsMorseUnlocked;

        /// <summary>
        /// Cửa có đang đóng không?
        /// Guard kép: true khi NetworkedIsClosed=true HOẶC còn timer > 0
        /// (tránh Networked state thoáng false trong prediction/rollback).
        /// </summary>
        public bool IsClosed
        {
            get
            {
                if (Object != null && Object.IsValid)
                    return NetworkedIsClosed || NetworkedRemainingTimer > 0f;
                return _localIsClosed;
            }
        }

        /// <summary>Giây còn lại trước khi tự mở</summary>
        public float RemainingLockdownTime
            => (Object != null && Object.IsValid) ? NetworkedRemainingTimer : _localRemainingTimer;

        /// <summary>Giây cooldown còn lại</summary>
        public float RemainingCooldown
            => (Object != null && Object.IsValid) ? NetworkedCooldownTimer : _localCooldownTimer;

        /// <summary>Có thể đóng cửa không (không đóng + không cooldown)</summary>
        public bool CanLockdown => !IsClosed && RemainingCooldown <= 0f;

        // ─── Unity Lifecycle ──────────────────────────────────────────────────────

        private void Awake()
        {
            // Tự lấy Animator nếu chưa gán
            if (doorAnimator == null)
                doorAnimator = GetComponent<Animator>();
            if (doorAnimator == null)
                doorAnimator = GetComponentInChildren<Animator>();

            // Tắt Root Motion – đảm bảo Animator không dịch chuyển theo animation root
            if (doorAnimator != null)
                doorAnimator.applyRootMotion = false;

            // Cache X và Z gốc của cửa này (mỗi instance có giá trị riêng)
            _originX      = transform.localPosition.x;
            _originZ      = transform.localPosition.z;
            _originCached = true;

            // Tự động tìm DoorPasswordBoard nếu có
            if (passwordBoard == null)
            {
                passwordBoard = GetComponentInChildren<DoorPasswordBoard>(true) ?? GetComponentInParent<DoorPasswordBoard>(true);
            }

            // Nếu cửa có bảng mật mã chưa mở khóa, mặc định khóa đóng
            if (IsPasswordProtected && !IsPasswordUnlocked)
            {
                _localIsClosed = true;
                _localRemainingTimer = float.MaxValue;
            }

            // Tạo mật mã ngẫu nhiên mới cho trận đấu
            GenerateNewPasswordCode();
        }

        /// <summary>
        /// LateUpdate chạy SAU khi Animator đã cập nhật localPosition.
        /// Restore X và Z về giá trị gốc → chỉ Y do Animator kiểm soát.
        /// </summary>
        private void LateUpdate()
        {
            if (!_originCached) return;

            Vector3 pos = transform.localPosition;
            // Chỉ restore nếu X hoặc Z bị lệch (tránh ghi mỗi frame không cần thiết)
            if (pos.x != _originX || pos.z != _originZ)
            {
                transform.localPosition = new Vector3(_originX, pos.y, _originZ);
            }
        }

        // ─── Fusion Callbacks ─────────────────────────────────────────────────────

        public override void Spawned()
        {
            // Host / StateAuthority tạo mã ngẫu nhiên mới và đồng bộ cho tất cả Client trong trận
            if (HasStateAuthority)
            {
                if (IsPasswordProtected && !IsPasswordUnlocked)
                {
                    NetworkedIsClosed = true;
                    NetworkedRemainingTimer = float.MaxValue;
                }
                GenerateNewPasswordCode();

                if (startLockedForPassword)
                {
                    NetworkedIsClosed       = true;
                    NetworkedRemainingTimer = float.MaxValue;
                    ApplyAnimatorState(true);
                }
            }

            // Đồng bộ trạng thái ngay khi vừa spawn vào mạng.
            bool spawnedClosed = (bool)NetworkedIsClosed || (IsPasswordProtected && !IsPasswordUnlocked);
            ApplyAnimatorState(spawnedClosed);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            if (NetworkedLockoutTimer > 0f)
            {
                NetworkedLockoutTimer -= Runner.DeltaTime;
                if (NetworkedLockoutTimer < 0f) NetworkedLockoutTimer = 0f;
            }

            if (NetworkedIsClosed)
            {
                // Chỉ đếm ngược nếu timer có hạn (> 0 và < 100000s)
                if (NetworkedRemainingTimer > 0f && NetworkedRemainingTimer < 100000f)
                {
                    NetworkedRemainingTimer -= Runner.DeltaTime;
                    if (NetworkedRemainingTimer <= 0f)
                    {
                        if (IsPasswordProtected && !IsPasswordUnlocked)
                        {
                            NetworkedRemainingTimer = float.MaxValue;
                            return;
                        }

                        // Hết 45s → tự mở lại
                        NetworkedIsClosed       = false;
                        NetworkedRemainingTimer = 0f;
                        NetworkedCooldownTimer  = actionCooldown;
                        RPC_SyncOpenSound();
                        Debug.Log($"[BioAutoDoor:{doorDisplayName}] Hết {lockdownDuration}s → Tự động MỞ lại.");
                    }
                }
            }
            else if (NetworkedCooldownTimer > 0f)
            {
                NetworkedCooldownTimer -= Runner.DeltaTime;
                if (NetworkedCooldownTimer < 0f) NetworkedCooldownTimer = 0f;
            }
        }

        public override void Render()
        {
            // Guard kép: chỉ trigger "Open" khi cửa thực sự không còn đóng
            // VÀ timer đã hết – tránh trigger "Open" sớm do Networked state
            // thoáng qua false trong quá trình prediction/rollback của Fusion.
            bool shouldBeClosed = NetworkedIsClosed || NetworkedRemainingTimer > 0f;
            ApplyAnimatorState(shouldBeClosed);
        }

        // ─── Local (Offline / Editor) Update ─────────────────────────────────────

        private void Update()
        {
            // Chỉ chạy khi không có Fusion
            if (Object != null && Object.IsValid) return;

            if (_localLockoutTimer > 0f)
            {
                _localLockoutTimer -= Time.deltaTime;
                if (_localLockoutTimer < 0f) _localLockoutTimer = 0f;
            }

            if (_localIsClosed && _localRemainingTimer < 100000f)
            {
                _localRemainingTimer -= Time.deltaTime;
                if (_localRemainingTimer <= 0f)
                {
                    if (IsPasswordProtected && !IsPasswordUnlocked)
                    {
                        _localRemainingTimer = float.MaxValue;
                        return;
                    }

                    _localIsClosed       = false;
                    _localRemainingTimer = 0f;
                    _localCooldownTimer  = actionCooldown;
                    PlaySFX(false);
                    ApplyAnimatorState(false);
                    Debug.Log($"[BioAutoDoor:{doorDisplayName}] Hết {lockdownDuration}s → Tự động MỞ lại (Local).");
                }
            }
            else if (_localCooldownTimer > 0f)
            {
                _localCooldownTimer -= Time.deltaTime;
                if (_localCooldownTimer < 0f) _localCooldownTimer = 0f;
            }
            // KHÔNG gọi ApplyAnimatorState mỗi frame khi idle → tránh loop Open trigger
        }

        // ─── Public API – DCA Button gọi ─────────────────────────────────────────

        /// <summary>
        /// DCA Dashboard gọi hàm này khi nhấn nút Bio Door.
        /// Tự kiểm tra Role + Cooldown trước khi thực thi.
        /// </summary>
        public void RequestLockdownFromDCA()
        {
            if (!IsPowered)
            {
                Debug.LogWarning($"[BioAutoDoor:{doorDisplayName}] Cửa đang mất điện, không thể điều khiển từ DCA.");
                return;
            }

            if (IsClosed)
            {
                Debug.LogWarning($"[BioAutoDoor:{doorDisplayName}] Cửa đang đóng, bỏ qua lệnh.");
                return;
            }

            if (RemainingCooldown > 0f)
            {
                Debug.LogWarning($"[BioAutoDoor:{doorDisplayName}] Còn cooldown {RemainingCooldown:F1}s.");
                return;
            }

            if (Object != null && Object.IsValid)
            {
                RPC_RequestClose();
            }
            else
            {
                // Offline / Editor test
                _localIsClosed       = true;
                _localRemainingTimer = lockdownDuration;
                PlaySFX(true);
                ApplyAnimatorState(true);
                Debug.Log($"[BioAutoDoor:{doorDisplayName}] ĐÃ ĐÓNG CỬA (Local). Tự mở sau {lockdownDuration}s.");
            }
        }

        // ─── Fusion RPC ───────────────────────────────────────────────────────────

        /// <summary>
        /// Tạo mã 4 chữ số ngẫu nhiên hoàn toàn mới cho trận đấu này.
        /// Đảm bảo mỗi trận vào chơi sẽ luôn đổi một mật mã khác nhau 100%.
        /// </summary>
        public void GenerateNewPasswordCode()
        {
            int d0 = UnityEngine.Random.Range(0, 10);
            int d1 = UnityEngine.Random.Range(0, 10);
            int d2 = UnityEngine.Random.Range(0, 10);
            int d3 = UnityEngine.Random.Range(0, 10);

            // Không cho phép cả 4 số giống hệt nhau
            while (d0 == d1 && d1 == d2 && d2 == d3)
            {
                d3 = UnityEngine.Random.Range(0, 10);
            }

            int code = d0 * 1000 + d1 * 100 + d2 * 10 + d3;
            _localPasswordCode = code;

            if (Object != null && Object.IsValid && HasStateAuthority)
            {
                NetworkedPasswordCode = code;
            }

            OnMorseCodeChanged?.Invoke(code);
            Debug.Log($"[BioAutoDoor:{doorDisplayName}] Đã tạo mã Morse mới: {code:D4}");
        }

        // ─── MG4 Morse Code Submission (Host-Authoritative) ────────────────────────

        /// <summary>
        /// Gửi mã 4 chữ số do người chơi nhập lên hệ thống để kiểm tra.
        /// Host-Authoritative: Chỉ Host mới biết mã chính xác và so sánh.
        /// </summary>
        public void SubmitMorsePassword(string inputCode)
        {
            if (IsLockedOut)
            {
                Debug.LogWarning($"[BioAutoDoor] Bàn phím đang bị khóa {RemainingLockoutTime:F1}s!");
                OnMorseSubmitResult?.Invoke(false, WrongAttempts, RemainingLockoutTime);
                return;
            }

            int code = -1;
            int.TryParse(inputCode, out code);

            if (Object != null && Object.IsValid)
            {
                RPC_SubmitMorsePassword(code, Runner.LocalPlayer);
            }
            else
            {
                // Local / Offline Test
                bool match = (code >= 0 && code == PasswordCode);
                if (match)
                {
                    _localWrongAttempts = 0;
                    _localLockoutTimer = 0f;
                    _localIsMorseUnlocked = true;
                    _localIsClosed = false;
                    _localRemainingTimer = 0f;
                    _localCooldownTimer = 0f;
                    PlaySFX(false);
                    ApplyAnimatorState(false);
                    RewardInfectedActCompleted();
                    OnMorseSubmitResult?.Invoke(true, 0, 0f);
                    OnMorseDoorUnlocked?.Invoke(this);
                }
                else
                {
                    _localWrongAttempts++;
                    PlayAlarmAudio();
                    OnMorseAlarmTriggered?.Invoke(transform.position, infectedAlertDuration);

                    float lockout = 0f;
                    if (_localWrongAttempts >= 3)
                    {
                        lockout = 15f;
                        _localLockoutTimer = lockout;
                        _localWrongAttempts = 0;
                        GenerateNewPasswordCode();
                    }
                    OnMorseSubmitResult?.Invoke(false, _localWrongAttempts, lockout);
                }
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SubmitMorsePassword(int codeInput, PlayerRef sender)
        {
            if (NetworkedLockoutTimer > 0f)
            {
                RPC_ReplyMorseSubmit(sender, false, NetworkedWrongAttempts, NetworkedLockoutTimer);
                return;
            }

            if (codeInput >= 0 && codeInput == NetworkedPasswordCode)
            {
                // MẬT MÃ ĐÚNG!
                NetworkedWrongAttempts = 0;
                NetworkedLockoutTimer = 0f;
                NetworkedIsMorseUnlocked = true;
                _localIsMorseUnlocked = true;

                NetworkedIsClosed       = false;
                NetworkedRemainingTimer = 0f;
                NetworkedCooldownTimer  = 0f;
                RPC_SyncOpenSound();
                ApplyAnimatorState(false);
                RewardInfectedActCompleted();

                RPC_ReplyMorseSubmit(sender, true, 0, 0f);
                RPC_BroadcastMorseDoorUnlocked();
                Debug.Log($"[BioAutoDoor:{doorDisplayName}] Mật mã chính xác! Đã mở cửa Kho Mật.");
            }
            else
            {
                // MẬT MÃ SAI!
                NetworkedWrongAttempts++;
                RPC_TriggerAlarm();
                RPC_AlertInfectedDoorPosition(transform.position, infectedAlertDuration);

                float lockout = 0f;
                if (NetworkedWrongAttempts >= 3)
                {
                    lockout = 15f;
                    NetworkedLockoutTimer = lockout;
                    NetworkedWrongAttempts = 0;
                    GenerateNewPasswordCode();
                    Debug.Log($"[BioAutoDoor:{doorDisplayName}] Sai 3 lần! Khóa bàn phím 15s và đổi mã Morse mới: {NetworkedPasswordCode:D4}");
                }

                RPC_ReplyMorseSubmit(sender, false, NetworkedWrongAttempts, lockout);
            }
        }

        private void RewardInfectedActCompleted()
        {
            foreach (var ps in FindObjectsByType<OUTBREAK.Game.PlayerState>(FindObjectsSortMode.None))
            {
                if (ps != null && ps.IsInfected)
                {
                    ps.AddEvolutionPoints(60f);
                    Debug.Log($"[BioAutoDoor] Hoàn thành Hồi 2 (Kho Mật) -> Thưởng 60 EXP cho Infected {ps.name}");
                }
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_BroadcastMorseDoorUnlocked()
        {
            _localIsMorseUnlocked = true;
            OnMorseDoorUnlocked?.Invoke(this);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_ReplyMorseSubmit([RpcTarget] PlayerRef target, bool isCorrect, int wrongCount, float lockout)
        {
            OnMorseSubmitResult?.Invoke(isCorrect, wrongCount, lockout);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_TriggerAlarm()
        {
            PlayAlarmAudio();
            if (NoiseManager.Instance != null && HasStateAuthority)
            {
                NoiseManager.Instance.MakeNoise(transform.position, 999f, NoiseType.DoorInteract);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_AlertInfectedDoorPosition(Vector3 pos, float duration)
        {
            OnMorseAlarmTriggered?.Invoke(pos, duration);
        }

        public void PlayAlarmAudio()
        {
            if (audioSource != null && sfxAlarm != null)
            {
                audioSource.PlayOneShot(sfxAlarm);
            }
        }

        /// <summary>Client → StateAuthority: yêu cầu đóng cửa</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestClose()
        {
            if (NetworkedIsClosed || NetworkedCooldownTimer > 0f) return;

            NetworkedIsClosed       = true;
            NetworkedRemainingTimer = lockdownDuration;
            RPC_SyncCloseSound();
            Debug.Log($"[BioAutoDoor:{doorDisplayName}] StateAuthority: ĐÓNG CỬA trong {lockdownDuration}s.");
        }

        /// <summary>
        /// Mở cửa ngay lập tức (gọi khi giải mã đúng mã Morse từ DoorPasswordBoard).
        /// Hoạt động an toàn cả Online (Fusion Network RPC) và Local / Offline.
        /// </summary>
        /// <summary>
        /// Mở cửa ngay lập tức (gọi cho cửa thường hoặc khi đã mở khóa).
        /// Hoạt động an toàn cả Online (Fusion Network RPC) và Local / Offline.
        /// </summary>
        public void RequestOpenDoor()
        {
            if (IsPasswordProtected && !IsPasswordUnlocked)
            {
                Debug.LogWarning($"[BioAutoDoor:{doorDisplayName}] Cửa có mật khẩu chưa mở khóa, không thể mở!");
                return;
            }

            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority)
                {
                    NetworkedIsClosed       = false;
                    NetworkedRemainingTimer = 0f;
                    NetworkedCooldownTimer  = 0f;
                    RPC_SyncOpenSound();
                    ApplyAnimatorState(false);
                    Debug.Log($"[BioAutoDoor:{doorDisplayName}] StateAuthority: ĐÃ MỞ CỬA.");
                }
                else
                {
                    RPC_RequestOpen();
                }
            }
            else
            {
                _localIsClosed       = false;
                _localRemainingTimer = 0f;
                _localCooldownTimer  = 0f;
                PlaySFX(false);
                ApplyAnimatorState(false);
                Debug.Log($"[BioAutoDoor:{doorDisplayName}] ĐÃ MỞ CỬA (Local).");
            }
        }

        /// <summary>Client → StateAuthority: yêu cầu mở cửa ngay</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestOpen()
        {
            if (IsPasswordProtected && !IsPasswordUnlocked)
            {
                Debug.LogWarning($"[BioAutoDoor:{doorDisplayName}] Cửa có mật khẩu chưa mở khóa, không thể mở!");
                return;
            }

            NetworkedIsClosed       = false;
            NetworkedRemainingTimer = 0f;
            NetworkedCooldownTimer  = 0f;
            RPC_SyncOpenSound();
            ApplyAnimatorState(false);
            Debug.Log($"[BioAutoDoor:{doorDisplayName}] StateAuthority: ĐÃ MỞ CỬA.");
        }

        /// <summary>
        /// Mở khóa và mở cửa ngay lập tức (gọi khi giải mã đúng mã Morse từ DoorPasswordBoard).
        /// </summary>
        public void ForceUnlockAndOpen()
        {
            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority)
                {
                    NetworkedIsMorseUnlocked = true;
                    NetworkedIsClosed       = false;
                    NetworkedRemainingTimer = 0f;
                    NetworkedCooldownTimer  = 0f;
                    RPC_SyncOpenSound();
                    ApplyAnimatorState(false);
                    RPC_BroadcastMorseDoorUnlocked();
                    Debug.Log($"[BioAutoDoor:{doorDisplayName}] StateAuthority: ĐÃ MỞ KHÓA VÀ MỞ CỬA.");
                }
                else
                {
                    RPC_RequestForceUnlockAndOpen();
                }
            }
            else
            {
                _localIsMorseUnlocked = true;
                _localIsClosed       = false;
                _localRemainingTimer = 0f;
                _localCooldownTimer  = 0f;
                PlaySFX(false);
                ApplyAnimatorState(false);
                OnMorseDoorUnlocked?.Invoke(this);
                Debug.Log($"[BioAutoDoor:{doorDisplayName}] ĐÃ MỞ KHÓA VÀ MỞ CỬA (Local).");
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestForceUnlockAndOpen()
        {
            NetworkedIsMorseUnlocked = true;
            NetworkedIsClosed       = false;
            NetworkedRemainingTimer = 0f;
            NetworkedCooldownTimer  = 0f;
            RPC_SyncOpenSound();
            ApplyAnimatorState(false);
            RPC_BroadcastMorseDoorUnlocked();
            Debug.Log($"[BioAutoDoor:{doorDisplayName}] StateAuthority: ĐÃ MỞ KHÓA VÀ MỞ CỬA.");
        }

        /// <summary>
        /// Khóa cửa đóng ngay lập tức (không giới hạn timer tự mở) để yêu cầu nhập mã Morse.
        /// </summary>
        public void LockDoorClosed()
        {
            if (Object != null && Object.IsValid)
            {
                RPC_RequestLockClosed();
            }
            else
            {
                _localIsClosed       = true;
                _localRemainingTimer = float.MaxValue;
                PlaySFX(true);
                ApplyAnimatorState(true);
                Debug.Log($"[BioAutoDoor:{doorDisplayName}] ĐÃ KHÓA CỬA CHỜ MÃ (Local).");
            }
        }

        /// <summary>Client → StateAuthority: khóa cửa đóng chờ nhập mã</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestLockClosed()
        {
            NetworkedIsClosed       = true;
            NetworkedRemainingTimer = float.MaxValue;
            RPC_SyncCloseSound();
            ApplyAnimatorState(true);
            Debug.Log($"[BioAutoDoor:{doorDisplayName}] StateAuthority: ĐÃ KHÓA CỬA CHỜ MÃ.");
        }

        /// <summary>StateAuthority → All: phát âm thanh đóng</summary>
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SyncCloseSound() => PlaySFX(true);

        /// <summary>StateAuthority → All: phát âm thanh mở</summary>
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SyncOpenSound() => PlaySFX(false);

        // ─── Helpers ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Kích hoạt đúng Trigger trên Animator – CHỈ gọi SetTrigger khi trạng thái
        /// thực sự thay đổi so với lần apply trước, tránh loop animation.
        /// Closed = true  → trigger "Close" rồi freeze Animator tại frame cuối
        ///                   (ngăn Animator tự chạy transition sang Open).
        /// Closed = false → unfreeze + trigger "Open" (clip Y 0 → 2.78 kéo lên).
        /// </summary>
        private void ApplyAnimatorState(bool closed)
        {
            if (doorAnimator == null) return;

            // Bỏ qua nếu trạng thái không đổi → animation không bị reset/loop
            if (_lastAppliedClosed.HasValue && _lastAppliedClosed.Value == closed)
                return;

            _lastAppliedClosed = closed;

            if (closed)
            {
                // Đảm bảo Animator đang bật trước khi trigger
                doorAnimator.enabled = true;

                // Hủy coroutine freeze cũ nếu còn đang chạy
                if (_freezeCoroutine != null)
                {
                    StopCoroutine(_freezeCoroutine);
                    _freezeCoroutine = null;
                }

                if (!string.IsNullOrEmpty(triggerClose))
                    doorAnimator.SetTrigger(triggerClose);

                // Chờ clip Closed chạy xong rồi freeze Animator
                // → ngăn Animator tự transition sang Open
                _freezeCoroutine = StartCoroutine(FreezeAfterClip(stateNameClosed));
            }
            else
            {
                // Hủy coroutine freeze nếu còn đang chờ
                if (_freezeCoroutine != null)
                {
                    StopCoroutine(_freezeCoroutine);
                    _freezeCoroutine = null;
                }

                // Unfreeze rồi trigger Open
                doorAnimator.enabled = true;

                if (!string.IsNullOrEmpty(triggerOpen))
                    doorAnimator.SetTrigger(triggerOpen);

                // Chờ clip Open chạy xong rồi freeze (giữ cửa ở trạng thái mở)
                _freezeCoroutine = StartCoroutine(FreezeAfterClip(stateNameOpen));
            }
        }

        /// <summary>
        /// Đợi Animator vào đúng state <paramref name="stateName"/>,
        /// chờ clip chạy xong (normalizedTime >= 1), rồi freeze bằng cách
        /// disable Animator – giữ nguyên frame cuối, không chạy transition tiếp.
        /// </summary>
        private IEnumerator FreezeAfterClip(string stateName)
        {
            if (doorAnimator == null) yield break;

            // Chờ tối đa 5s để Animator vào đúng state
            float waitLimit = 5f;
            float elapsed   = 0f;

            while (elapsed < waitLimit)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;

                AnimatorStateInfo info = doorAnimator.GetCurrentAnimatorStateInfo(0);
                if (info.IsName(stateName))
                    break; // đã vào đúng state, thoát vòng chờ
            }

            // Chờ clip chạy đến gần hết (normalizedTime >= 0.95) tránh cắt sớm
            float clipWait = 3f;
            elapsed = 0f;
            while (elapsed < clipWait)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;

                AnimatorStateInfo info = doorAnimator.GetCurrentAnimatorStateInfo(0);
                if (info.IsName(stateName) && info.normalizedTime >= 0.95f)
                    break;
            }

            // Freeze: tắt Animator – giữ nguyên pose cuối, không transition tiếp
            if (doorAnimator != null)
                doorAnimator.enabled = false;

            _freezeCoroutine = null;
        }

        private void PlaySFX(bool closed)
        {
            if (audioSource == null) return;
            AudioClip clip = closed ? sfxClose : sfxOpen;
            if (clip != null) audioSource.PlayOneShot(clip);
        }
    }
}
