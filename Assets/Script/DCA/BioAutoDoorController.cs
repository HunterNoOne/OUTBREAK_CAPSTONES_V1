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
    /// Hỗ trợ cả chơi mạng (Fusion NetworkBehaviour) và chơi đơn/offline test.
    /// - Quản lý đóng/mở/khóa DCA và khóa mật mã cửa Keypad (Hồi 2).
    /// - Tích hợp chặt chẽ với RoomPowerZone: khi mất điện cửa đóng và khóa bảng mã.
    /// - Tối ưu hóa: Cache Animator Hash, cache Zone/PasswordBoard, loại bỏ FindObjectsByType mỗi frame.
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

        // ─── Events cho Cửa Mật Khẩu (Keypad PIN) ─────────────────────────────────
        public static event System.Action<BioAutoDoorController> OnPasswordDoorUnlocked;
        public static event System.Action<BioAutoDoorController, int> OnPasswordCodeChanged;
        public static event System.Action<bool, int, float> OnPasswordSubmitResult;
        public static event System.Action<Vector3, float> OnMorseAlarmTriggered;

        // Aliases cho tương thích ngược
        public static event System.Action<BioAutoDoorController> OnMorseDoorUnlocked
        {
            add => OnPasswordDoorUnlocked += value;
            remove => OnPasswordDoorUnlocked -= value;
        }
        public static event System.Action<BioAutoDoorController, int> OnMorseCodeChanged
        {
            add => OnPasswordCodeChanged += value;
            remove => OnPasswordCodeChanged -= value;
        }
        public static event System.Action<bool, int, float> OnMorseSubmitResult
        {
            add => OnPasswordSubmitResult += value;
            remove => OnPasswordSubmitResult -= value;
        }

        // ─── Networked State (Fusion) ─────────────────────────────────────────────
        [Networked] public NetworkBool NetworkedIsClosed { get; set; }
        [Networked] public NetworkBool NetworkedIsPowered { get; set; } = true;
        [Networked] public float NetworkedRemainingTimer { get; set; }
        [Networked] public float NetworkedCooldownTimer { get; set; }
        [Networked, OnChangedRender(nameof(OnNetworkedPasswordChanged))] public int NetworkedPasswordCode { get; set; } = -1;
        [Networked] public int NetworkedWrongAttempts { get; set; }
        [Networked] public float NetworkedLockoutTimer { get; set; }
        [Networked] public NetworkBool NetworkedIsPasswordUnlocked { get; set; }

        // ─── Local State (Editor / Offline Test) ─────────────────────────────────
        private bool   _localIsClosed;
        private bool   _localIsPowered = true;
        private float  _localRemainingTimer;
        private float  _localCooldownTimer;
        private int    _localPasswordCode = -1;
        private int    _localWrongAttempts = 0;
        private float  _localLockoutTimer = 0f;
        private bool   _localIsPasswordUnlocked = false;

        // ─── Cache & Optimization Flags ──────────────────────────────────────────
        private float _originX;
        private float _originZ;
        private bool  _originCached;
        private bool  _passwordBoardSearched;
        private bool  _zoneSearched;
        private RoomPowerZone _cachedZone;
        private int _zoneRegistryVersion = -1;
        private int _zoneSceneHandle = -1;
        private int   _hashTriggerClose;
        private int   _hashTriggerOpen;
        private bool? _lastAppliedClosed = null;
        private bool _initialClosedStateRequested;
        private Coroutine _freezeCoroutine;

        // ─── Properties ──────────────────────────────────────────────────────────

        public string DoorDisplayName => doorDisplayName;

        public DoorPasswordBoard PasswordBoard
        {
            get => passwordBoard;
            set
            {
                passwordBoard = value;
                _passwordBoardSearched = true;
                InvalidateZoneCache();
            }
        }

        public void SetPasswordBoard(DoorPasswordBoard board) => PasswordBoard = board;

        public bool IsPasswordProtected
        {
            get
            {
                if (startLockedForPassword) return true;
                if (passwordBoard != null) return true;

                if (!_passwordBoardSearched)
                {
                    _passwordBoardSearched = true;
                    passwordBoard = GetComponentInChildren<DoorPasswordBoard>(true) ?? GetComponentInParent<DoorPasswordBoard>(true);
                    if (passwordBoard == null)
                    {
                        foreach (var pb in FindObjectsByType<DoorPasswordBoard>(FindObjectsSortMode.None))
                        {
                            if (pb != null && pb.TargetDoorController == this)
                            {
                                passwordBoard = pb;
                                break;
                            }
                        }
                    }
                }
                return passwordBoard != null;
            }
        }

        public bool IsPasswordUnlocked
            => (Object != null && Object.IsValid) ? (bool)NetworkedIsPasswordUnlocked : _localIsPasswordUnlocked;

        public bool IsMorseUnlocked => IsPasswordUnlocked;

        public RoomPowerZone Zone
        {
            get
            {
                int sceneHandle = gameObject.scene.handle;
                if (!_zoneSearched
                    || _zoneRegistryVersion != RoomPowerZone.RegistryVersion
                    || _zoneSceneHandle != sceneHandle)
                {
                    ResolveZone();
                }
                return _cachedZone;
            }
        }

        private void ResolveZone()
        {
            _cachedZone = GetComponentInParent<RoomPowerZone>();

            if (_cachedZone == null && RoomPowerZone.AllRooms != null)
            {
                foreach (var zone in RoomPowerZone.AllRooms)
                {
                    if (zone == null) continue;
                    if (zone.RoomDoor == this || (zone.RoomDoors != null && zone.RoomDoors.Contains(this)))
                    {
                        _cachedZone = zone;
                        break;
                    }
                    if (passwordBoard != null && zone.PasswordBoard == passwordBoard)
                    {
                        _cachedZone = zone;
                        break;
                    }
                }
            }

            _zoneSearched = true;
            _zoneRegistryVersion = RoomPowerZone.RegistryVersion;
            _zoneSceneHandle = gameObject.scene.handle;
        }

        public void InvalidateZoneCache()
        {
            _zoneSearched = false;
            _cachedZone = null;
        }

        private void OnValidate()
        {
            InvalidateZoneCache();
        }

        private void OnTransformParentChanged()
        {
            InvalidateZoneCache();
        }

        public bool IsPowered
        {
            get
            {
                if (Zone != null && Zone.HasEBoxes)
                {
                    return Zone.IsRoomPowered;
                }
                return (Object != null && Object.IsValid) ? (bool)NetworkedIsPowered : _localIsPowered;
            }
            set
            {
                if (Object != null && Object.IsValid && HasStateAuthority)
                    NetworkedIsPowered = value;
                else
                    _localIsPowered = value;
            }
        }

        public int PasswordCode
            => (Object != null && Object.IsValid) ? NetworkedPasswordCode : _localPasswordCode;

        public int WrongAttempts
            => (Object != null && Object.IsValid) ? NetworkedWrongAttempts : _localWrongAttempts;

        public float RemainingLockoutTime
            => (Object != null && Object.IsValid) ? NetworkedLockoutTimer : _localLockoutTimer;

        public bool IsLockedOut => RemainingLockoutTime > 0f;

        public bool IsClosed
        {
            get
            {
                if (Object != null && Object.IsValid)
                    return NetworkedIsClosed || NetworkedRemainingTimer > 0f;
                return _localIsClosed;
            }
        }

        public float RemainingLockdownTime
            => (Object != null && Object.IsValid) ? NetworkedRemainingTimer : _localRemainingTimer;

        public float RemainingCooldown
            => (Object != null && Object.IsValid) ? NetworkedCooldownTimer : _localCooldownTimer;

        public bool CanLockdown => IsPowered && !IsClosed && RemainingCooldown <= 0f;

        // ─── Unity Lifecycle ──────────────────────────────────────────────────────

        private void Awake()
        {
            if (doorAnimator == null)
                doorAnimator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();

            if (doorAnimator != null)
                doorAnimator.applyRootMotion = false;

            _hashTriggerClose = !string.IsNullOrEmpty(triggerClose) ? Animator.StringToHash(triggerClose) : 0;
            _hashTriggerOpen  = !string.IsNullOrEmpty(triggerOpen)  ? Animator.StringToHash(triggerOpen)  : 0;

            _originX      = transform.localPosition.x;
            _originZ      = transform.localPosition.z;
            _originCached = true;

            // Tìm sẵn passwordBoard nếu có
            if (passwordBoard == null)
            {
                passwordBoard = GetComponentInChildren<DoorPasswordBoard>(true) ?? GetComponentInParent<DoorPasswordBoard>(true);
            }

            if (IsPasswordProtected && !IsPasswordUnlocked)
            {
                _localIsClosed = true;
                _localRemainingTimer = float.MaxValue;
                GenerateNewPasswordCode();
            }
        }

        private void OnDisable()
        {
            if (_freezeCoroutine != null)
            {
                StopCoroutine(_freezeCoroutine);
                _freezeCoroutine = null;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            base.Despawned(runner, hasState);
            if (_freezeCoroutine != null)
            {
                StopCoroutine(_freezeCoroutine);
                _freezeCoroutine = null;
            }
        }

        private void LateUpdate()
        {
            if (!_originCached) return;

            Vector3 pos = transform.localPosition;
            if (pos.x != _originX || pos.z != _originZ)
            {
                transform.localPosition = new Vector3(_originX, pos.y, _originZ);
            }
        }

        // ─── Fusion Network Lifecycle ─────────────────────────────────────────────

        private void OnNetworkedPasswordChanged()
        {
            if (NetworkedPasswordCode >= 0)
            {
                OnPasswordCodeChanged?.Invoke(this, NetworkedPasswordCode);
                Debug.Log($"[BioAutoDoor:{doorDisplayName}] OnNetworkedPasswordChanged: {NetworkedPasswordCode:D4}");
            }
        }

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                if (_initialClosedStateRequested)
                {
                    NetworkedIsClosed = true;
                    NetworkedRemainingTimer = 0f;
                }

                if (IsPasswordProtected && !IsPasswordUnlocked)
                {
                    NetworkedIsClosed = true;
                    NetworkedRemainingTimer = float.MaxValue;
                    if (NetworkedPasswordCode < 0)
                    {
                        if (_localPasswordCode >= 0)
                            NetworkedPasswordCode = _localPasswordCode;
                        else
                            EnsurePasswordGenerated();
                    }
                }

                if (startLockedForPassword)
                {
                    NetworkedIsClosed       = true;
                    NetworkedRemainingTimer = float.MaxValue;
                    ApplyAnimatorState(true, instant: true);
                }
            }
            else
            {
                // Client / Late-joiner: Nhận mã đã sinh trước đó từ StateAuthority
                if (NetworkedPasswordCode >= 0)
                {
                    OnPasswordCodeChanged?.Invoke(this, NetworkedPasswordCode);
                }
            }

            if (NetworkedIsPasswordUnlocked)
            {
                _localIsPasswordUnlocked = true;
                OnPasswordDoorUnlocked?.Invoke(this);
            }

            bool spawnedClosed = (bool)NetworkedIsClosed || (IsPasswordProtected && !IsPasswordUnlocked);
            ApplyAnimatorState(spawnedClosed, instant: true);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            // FREEZE STATE: Đóng băng bộ đếm thời gian khi phòng mất điện
            if (!IsPowered) return;

            if (NetworkedLockoutTimer > 0f)
            {
                NetworkedLockoutTimer -= Runner.DeltaTime;
                if (NetworkedLockoutTimer < 0f) NetworkedLockoutTimer = 0f;
            }

            if (NetworkedIsClosed)
            {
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
            bool shouldBeClosed = NetworkedIsClosed || NetworkedRemainingTimer > 0f;
            ApplyAnimatorState(shouldBeClosed);
        }

        // ─── Local / Offline Update ───────────────────────────────────────────────

        private void Update()
        {
            if (Object != null && Object.IsValid) return;

            // FREEZE STATE: Đóng băng khi mất điện (Offline / Test)
            if (!IsPowered) return;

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
        }

        // ─── Public Control API ───────────────────────────────────────────────────

        public void SetPowerState(bool powered)
        {
            IsPowered = powered;
            if (!powered)
            {
                // FREEZE STATE: Giữ nguyên trạng thái hiện tại của cửa khi mất điện!
                // Cửa đang MỞ -> Giữ nguyên MỞ, không tự sập xuống đóng.
                // Cửa đang ĐÓNG -> Giữ nguyên ĐÓNG, không tự bung mở.
                Debug.Log($"[BioAutoDoor:{doorDisplayName}] Mất điện: Freeze State (Cửa đang {(IsClosed ? "ĐÓNG" : "MỞ")}).");
            }
            else
            {
                if (IsPasswordProtected && !IsPasswordUnlocked)
                {
                    Debug.Log($"[BioAutoDoor:{doorDisplayName}] Có điện trở lại: Cửa có bảng mật mã giữ nguyên khóa đóng.");
                    return;
                }

                if (IsClosed && RemainingLockdownTime <= 0f)
                {
                    RequestOpenDoor();
                }
            }
        }

        public void InitializeClosedState()
        {
            _initialClosedStateRequested = true;

            if (Object != null && Object.IsValid)
            {
                if (!HasStateAuthority) return;

                NetworkedIsClosed = true;
                NetworkedRemainingTimer = 0f;
            }
            else
            {
                _localIsClosed = true;
                _localRemainingTimer = 0f;
            }

            ApplyAnimatorState(true);
        }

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
                if (HasStateAuthority) ExecuteNetworkedClose(lockdownDuration);
                else RPC_RequestClose();
            }
            else
            {
                _localIsClosed       = true;
                _localRemainingTimer = lockdownDuration;
                PlaySFX(true);
                ApplyAnimatorState(true);
                Debug.Log($"[BioAutoDoor:{doorDisplayName}] ĐÃ ĐÓNG CỬA (Local). Tự mở sau {lockdownDuration}s.");
            }
        }

        public void RequestOpenDoor()
        {
            if (IsPasswordProtected && !IsPasswordUnlocked)
            {
                Debug.LogWarning($"[BioAutoDoor:{doorDisplayName}] Cửa có mật khẩu chưa mở khóa, không thể mở!");
                return;
            }

            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority) ExecuteNetworkedOpen();
                else RPC_RequestOpen();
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

        public void ForceUnlockAndOpen()
        {
            if (!IsPowered)
            {
                Debug.LogWarning($"[BioAutoDoor:{doorDisplayName}] Cửa chưa có điện (E-Box chưa được nối dây), không thể mở cửa!");
                return;
            }

            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority) ExecuteNetworkedUnlockAndOpen();
                else RPC_RequestForceUnlockAndOpen();
            }
            else
            {
                _localIsPasswordUnlocked = true;
                _localIsClosed       = false;
                _localRemainingTimer = 0f;
                _localCooldownTimer  = 0f;
                PlaySFX(false);
                ApplyAnimatorState(false);
                OnPasswordDoorUnlocked?.Invoke(this);
                Debug.Log($"[BioAutoDoor:{doorDisplayName}] ĐÃ MỞ KHÓA VÀ MỞ CỬA (Local).");
            }
        }

        public void LockDoorClosed()
        {
            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority) ExecuteNetworkedLockClosed();
                else RPC_RequestLockClosed();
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

        public int EnsurePasswordGenerated()
        {
            if (PasswordCode >= 0) return PasswordCode;

            int d0 = Random.Range(0, 10);
            int d1 = Random.Range(0, 10);
            int d2 = Random.Range(0, 10);
            int d3 = Random.Range(0, 10);

            while (d0 == d1 && d1 == d2 && d2 == d3)
            {
                d3 = Random.Range(0, 10);
            }

            int code = d0 * 1000 + d1 * 100 + d2 * 10 + d3;
            _localPasswordCode = code;

            if (Object != null && Object.IsValid && HasStateAuthority)
            {
                NetworkedPasswordCode = code;
            }

            OnPasswordCodeChanged?.Invoke(this, code);
            Debug.Log($"[BioAutoDoor:{doorDisplayName}] EnsurePasswordGenerated -> Đã tạo mật mã: {code:D4}");
            return code;
        }

        public void GenerateNewPasswordCode()
        {
            if (IsPasswordUnlocked) return;

            int d0 = Random.Range(0, 10);
            int d1 = Random.Range(0, 10);
            int d2 = Random.Range(0, 10);
            int d3 = Random.Range(0, 10);

            while (d0 == d1 && d1 == d2 && d2 == d3)
            {
                d3 = Random.Range(0, 10);
            }

            int code = d0 * 1000 + d1 * 100 + d2 * 10 + d3;
            _localPasswordCode = code;

            if (Object != null && Object.IsValid && HasStateAuthority)
            {
                NetworkedPasswordCode = code;
            }

            OnPasswordCodeChanged?.Invoke(this, code);
            Debug.Log($"[BioAutoDoor:{doorDisplayName}] Đã tạo mật mã mới: {code:D4}");
        }

        public void SubmitPassword(string inputCode)
        {
            if (IsPasswordUnlocked)
            {
                Debug.Log($"[BioAutoDoor:{doorDisplayName}] Cửa đã được mở khóa trước đó, không cần nhập lại!");
                return;
            }

            if (!IsPowered)
            {
                Debug.LogWarning($"[BioAutoDoor:{doorDisplayName}] Cửa chưa có điện (E-Box chưa được nối dây), không thể nhận mật mã!");
                OnPasswordSubmitResult?.Invoke(false, WrongAttempts, 0f);
                return;
            }

            if (IsLockedOut)
            {
                Debug.LogWarning($"[BioAutoDoor] Bàn phím đang bị khóa {RemainingLockoutTime:F1}s!");
                OnPasswordSubmitResult?.Invoke(false, WrongAttempts, RemainingLockoutTime);
                return;
            }

            if (string.IsNullOrEmpty(inputCode) || inputCode.Trim().Length != 4 || !int.TryParse(inputCode.Trim(), out int code) || code < 0)
            {
                Debug.LogWarning($"[BioAutoDoor:{doorDisplayName}] Mật mã không hợp lệ (phải gồm đúng 4 chữ số)! Nhận: '{inputCode}'");
                OnPasswordSubmitResult?.Invoke(false, WrongAttempts, 0f);
                return;
            }

            if (Object != null && Object.IsValid)
            {
                RPC_SubmitPassword(code, Runner.LocalPlayer);
            }
            else
            {
                int expected = PasswordCode;
                if (expected < 0)
                {
                    expected = EnsurePasswordGenerated();
                }

                bool match = (code >= 0 && (code == expected || inputCode.Trim() == expected.ToString("D4")));
                Debug.Log($"[BioAutoDoor:{doorDisplayName}] Kiểm tra mã Offline: Nhập '{inputCode}' (parsed: {code:D4}) | Mã cửa: {expected:D4} | Khớp: {match}");

                if (match)
                {
                    _localWrongAttempts = 0;
                    _localLockoutTimer = 0f;
                    _localIsPasswordUnlocked = true;
                    _localIsClosed = false;
                    _localRemainingTimer = 0f;
                    _localCooldownTimer = 0f;
                    PlaySFX(false);
                    ApplyAnimatorState(false);
                    RewardInfectedActCompleted();
                    OnPasswordSubmitResult?.Invoke(true, 0, 0f);
                    OnPasswordDoorUnlocked?.Invoke(this);

                    if (Zone != null && !Zone.IsPasswordUnlocked)
                    {
                        Zone.UnlockAndOpenAllRoomDoors();
                    }
                }
                else
                {
                    _localWrongAttempts++;
                    PlayAlarmAudio();

                    float lockout = 0f;
                    if (_localWrongAttempts >= 3)
                    {
                        lockout = 15f;
                        _localLockoutTimer = lockout;
                        _localWrongAttempts = 0;
                        GenerateNewPasswordCode();
                    }
                    OnPasswordSubmitResult?.Invoke(false, _localWrongAttempts, lockout);
                }
            }
        }

        public void SubmitMorsePassword(string inputCode) => SubmitPassword(inputCode);

        public void PlayAlarmAudio()
        {
            if (audioSource != null && sfxAlarm != null)
                audioSource.PlayOneShot(sfxAlarm);

            OnMorseAlarmTriggered?.Invoke(transform.position, infectedAlertDuration);
        }

        public static void TriggerPasswordSubmitResult(bool isCorrect, int wrongCount, float lockoutDuration)
        {
            OnPasswordSubmitResult?.Invoke(isCorrect, wrongCount, lockoutDuration);
        }

        public static void TriggerMorseSubmitResult(bool isCorrect, int wrongCount, float lockoutDuration)
            => TriggerPasswordSubmitResult(isCorrect, wrongCount, lockoutDuration);

        // ─── Networked StateAuthority Execution Helpers ───────────────────────────

        private void ExecuteNetworkedClose(float duration)
        {
            NetworkedIsClosed       = true;
            NetworkedRemainingTimer = duration;
            RPC_SyncCloseSound();
            ApplyAnimatorState(true);
            Debug.Log($"[BioAutoDoor:{doorDisplayName}] StateAuthority: ĐÓNG CỬA trong {duration}s.");
        }

        private void ExecuteNetworkedOpen()
        {
            NetworkedIsClosed       = false;
            NetworkedRemainingTimer = 0f;
            NetworkedCooldownTimer  = 0f;
            RPC_SyncOpenSound();
            ApplyAnimatorState(false);
            Debug.Log($"[BioAutoDoor:{doorDisplayName}] StateAuthority: ĐÃ MỞ CỬA.");
        }

        private void ExecuteNetworkedUnlockAndOpen()
        {
            NetworkedIsPasswordUnlocked = true;
            NetworkedIsClosed        = false;
            NetworkedRemainingTimer  = 0f;
            NetworkedCooldownTimer   = 0f;
            RPC_SyncOpenSound();
            ApplyAnimatorState(false);
            RPC_BroadcastPasswordDoorUnlocked();
            Debug.Log($"[BioAutoDoor:{doorDisplayName}] StateAuthority: ĐÃ MỞ KHÓA VÀ MỞ CỬA.");

            if (Zone != null && !Zone.IsPasswordUnlocked)
            {
                Zone.UnlockAndOpenAllRoomDoors();
            }
        }

        private void ExecuteNetworkedLockClosed()
        {
            NetworkedIsClosed       = true;
            NetworkedRemainingTimer = float.MaxValue;
            RPC_SyncCloseSound();
            ApplyAnimatorState(true);
            Debug.Log($"[BioAutoDoor:{doorDisplayName}] StateAuthority: ĐÃ KHÓA CỬA CHỜ MÃ.");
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

        // ─── Fusion RPCs ──────────────────────────────────────────────────────────

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestClose()
        {
            if (NetworkedIsClosed || NetworkedCooldownTimer > 0f) return;
            ExecuteNetworkedClose(lockdownDuration);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestOpen()
        {
            if (IsPasswordProtected && !IsPasswordUnlocked) return;
            ExecuteNetworkedOpen();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestForceUnlockAndOpen()
        {
            if (!IsPowered) return;
            ExecuteNetworkedUnlockAndOpen();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestLockClosed()
        {
            ExecuteNetworkedLockClosed();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SubmitPassword(int codeInput, PlayerRef sender)
        {
            if (!IsPowered)
            {
                RPC_ReplyPasswordSubmit(sender, false, NetworkedWrongAttempts, 0f);
                return;
            }

            if (NetworkedLockoutTimer > 0f)
            {
                RPC_ReplyPasswordSubmit(sender, false, NetworkedWrongAttempts, NetworkedLockoutTimer);
                return;
            }

            if (NetworkedPasswordCode < 0)
            {
                if (_localPasswordCode >= 0)
                    NetworkedPasswordCode = _localPasswordCode;
                else
                    EnsurePasswordGenerated();
            }

            bool match = (codeInput >= 0 && (codeInput == NetworkedPasswordCode || (NetworkedPasswordCode >= 0 && (codeInput == _localPasswordCode || codeInput.ToString("D4") == NetworkedPasswordCode.ToString("D4")))));
            Debug.Log($"[BioAutoDoor:{doorDisplayName}] Host xác thực mã từ {sender}: Nhận {codeInput:D4} | NetPass: {NetworkedPasswordCode:D4} | LocalPass: {_localPasswordCode:D4} | Khớp: {match}");

            if (match)
            {
                NetworkedWrongAttempts   = 0;
                NetworkedLockoutTimer    = 0f;
                _localIsPasswordUnlocked = true;

                ExecuteNetworkedUnlockAndOpen();
                RewardInfectedActCompleted();

                RPC_ReplyPasswordSubmit(sender, true, 0, 0f);
                if (Runner != null && Runner.LocalPlayer == sender)
                {
                    OnPasswordSubmitResult?.Invoke(true, 0, 0f);
                }
            }
            else
            {
                NetworkedWrongAttempts++;
                RPC_TriggerAlarm();

                float lockout = 0f;
                if (NetworkedWrongAttempts >= 3)
                {
                    lockout = 10f;
                    NetworkedLockoutTimer = lockout;
                    NetworkedWrongAttempts = 0;
                    GenerateNewPasswordCode();
                }

                RPC_ReplyPasswordSubmit(sender, false, NetworkedWrongAttempts, lockout);
                if (Runner != null && Runner.LocalPlayer == sender)
                {
                    OnPasswordSubmitResult?.Invoke(false, NetworkedWrongAttempts, lockout);
                }
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_BroadcastPasswordDoorUnlocked()
        {
            _localIsPasswordUnlocked = true;
            OnPasswordDoorUnlocked?.Invoke(this);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All, InvokeLocal = true)]
        private void RPC_ReplyPasswordSubmit([RpcTarget] PlayerRef target, bool isCorrect, int wrongCount, float lockout)
        {
            OnPasswordSubmitResult?.Invoke(isCorrect, wrongCount, lockout);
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
        private void RPC_SyncCloseSound() => PlaySFX(true);

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SyncOpenSound() => PlaySFX(false);

        // ─── Animator Helpers ─────────────────────────────────────────────────────

        private void ApplyAnimatorState(bool closed, bool instant = false)
        {
            if (doorAnimator == null) return;
            if (!instant && _lastAppliedClosed.HasValue && _lastAppliedClosed.Value == closed) return;

            _lastAppliedClosed = closed;

            if (_freezeCoroutine != null)
            {
                StopCoroutine(_freezeCoroutine);
                _freezeCoroutine = null;
            }

            doorAnimator.enabled = true;
            string targetState = closed ? stateNameClosed : stateNameOpen;

            if (instant)
            {
                // Khởi tạo ngay lập tức pose cuối (dùng cho Spawned hoặc Late-join)
                if (!string.IsNullOrEmpty(targetState))
                {
                    doorAnimator.Play(targetState, 0, 1.0f);
                    doorAnimator.Update(0f);
                }
                doorAnimator.enabled = false;
                return;
            }

            // Chuyển trạng thái animation thông thường trong gameplay
            if (!string.IsNullOrEmpty(targetState))
            {
                doorAnimator.Play(targetState, 0, 0f);
                doorAnimator.Update(0f);
                _freezeCoroutine = StartCoroutine(FreezeAfterClip(targetState));
            }
        }

        private IEnumerator FreezeAfterClip(string stateName)
        {
            if (doorAnimator == null) yield break;

            // Chờ tối thiểu để Mecanim thoát khỏi frame đầu tiên của lệnh Play
            yield return null;

            // Bước 1: Chờ Animator chuyển thành công vào đúng State đích (hoặc đang transition vào State đó)
            float enterLimit = 2f;
            float elapsed = 0f;
            bool enteredState = false;

            while (elapsed < enterLimit)
            {
                if (doorAnimator == null) yield break;

                AnimatorStateInfo currentInfo = doorAnimator.GetCurrentAnimatorStateInfo(0);
                AnimatorStateInfo nextInfo = doorAnimator.GetNextAnimatorStateInfo(0);

                if (currentInfo.IsName(stateName) || nextInfo.IsName(stateName))
                {
                    enteredState = true;
                    break;
                }

                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }

            if (!enteredState)
            {
                Debug.LogWarning($"[BioAutoDoor:{doorDisplayName}] FreezeAfterClip: Không tìm thấy hoặc không thể chuyển vào state '{stateName}'!");
                _freezeCoroutine = null;
                yield break;
            }

            // Bước 2: Chờ State transition hoàn tất và Clip đích phát đạt tối thiểu 95%
            float clipLimit = 3f;
            elapsed = 0f;
            bool clipCompleted = false;

            while (elapsed < clipLimit)
            {
                if (doorAnimator == null) yield break;

                bool inTransition = doorAnimator.IsInTransition(0);
                AnimatorStateInfo info = doorAnimator.GetCurrentAnimatorStateInfo(0);

                if (!inTransition && info.IsName(stateName) && info.normalizedTime >= 0.95f)
                {
                    clipCompleted = true;
                    break;
                }

                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }

            if (!clipCompleted)
            {
                Debug.LogWarning($"[BioAutoDoor:{doorDisplayName}] FreezeAfterClip: Clip '{stateName}' chưa hoàn tất sau {clipLimit}s hoặc bị gián đoạn.");
            }

            if (doorAnimator != null)
            {
                doorAnimator.enabled = false;
            }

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
