using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Outbreak.Interaction;
using OUTBREAK.DCA;
using OUTBREAK.Game;
using Outbreak.Game;
using Outbreak.WireTask;
using Outbreak.Game.Workflow;
using TMPro;

namespace Outbreak.PasswordDoor
{
    /// <summary>
    /// Gắn lên Prefab DoorPasswordBoard / KeyPadTrue.
    /// Kéo prefab này làm con của bất kỳ LAB3_Door... (ví dụ: LAB3_Door_11_HUB.001).
    /// 
    /// - Cả 3 role (Survivor, DCA, Infected) đều có thể tiếp cận. Survivor/DCA bấm E để nhập mật khẩu.
    /// - Hiển thị 100% trên màn hình 3D của KeyPadTrue trong thế giới (KHÔNG dùng Canvas).
    /// - Cơ chế phép tính cộng trừ nhân chia cơ bản (+, -, ×, ÷), 3 lượt tính đúng (1/3, 2/3, 3/3).
    /// - Nhập sai cho phép làm lại phép tính; nếu sai 3 lần thì reset về lượt 1 và khóa 10 giây (Delay 10s).
    /// - Tủ phải có điện thông qua E-Box; phòng có nhiều E-Box chỉ cần 1 trong các E-Box nối dây là hoạt động được.
    /// - Khi hoàn thành 3 lượt, mở cùng lúc các cửa được cấu hình trong targetDoors.
    /// </summary>
    public class DoorPasswordBoard : MonoBehaviour, IInteractable, ILocalClientInteractable
    {
        [Header("Target Door References")]
        [Tooltip("Danh sách tất cả các cửa sẽ mở khi nhập đúng mật khẩu (tùy chọn theo user, có thể mở cùng lúc nhiều cửa).")]
        [SerializeField] private List<BioAutoDoorController> targetDoors = new List<BioAutoDoorController>();

        [Tooltip("BioAutoDoorController của cửa cần mở (tương thích ngược). Để trống sẽ tự động tìm trên GameObject cha.")]
        [SerializeField] private BioAutoDoorController targetDoorController;

        [Tooltip("Animator của cửa. Để trống sẽ tự động tìm trên cửa.")]
        [SerializeField] private Animator targetDoorAnimator;

        [Header("Power / E-Box Requirements (Tùy chọn)")]
        [Tooltip("Danh sách các E-Box cấp nguồn cho KeyPad (ví dụ: E-Box (4), E-Box (5)...). Chỉ cần 1 trong các E-Box này nối dây là KeyPad hoạt động được.")]
        [SerializeField] private List<EBoxInteraction> requiredEBoxes = new List<EBoxInteraction>();

        [Header("Interaction Settings")]
        [SerializeField] private string interactionPrompt = "Nhập Mật Khẩu Cửa";
#pragma warning disable CS0414
        [SerializeField] private float maxInteractDistance = 3.0f;
#pragma warning restore CS0414

        [Header("Audio (Tùy chọn)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip sfxSuccess;
        [SerializeField] private AudioClip sfxWrong;
        [SerializeField] private AudioClip sfxButtonClick;

        [Header("3D KeyPad Screen Display (No Canvas)")]
        [Tooltip("TextMesh 3D hiển thị phép tính ngay trên màn hình KeyPadTrue (Không dùng Canvas)")]
        [SerializeField] private TextMesh screenTextMesh;

        [Tooltip("TextMeshPro 3D hiển thị phép tính ngay trên màn hình KeyPadTrue (Không dùng Canvas)")]
        [SerializeField] private TextMeshPro screenTMP;

        [Tooltip("Tọa độ offset tương đối trên mặt kính KeyPad")]
        [SerializeField] private Vector3 screenLocalOffset = new Vector3(0f, 0.42f, 0.06f);

        private string _targetPassword = "";
        private bool _isUnlocked = false;
        private bool _isPowered = false;

        // ── Trạng Thái Toán Học 3 Lượt (Direct In-World Math Mechanism) ───────────
        private int _currentRound = 1;
        private string _currentMathQuestion = "";
        private int _currentExpectedAnswer = 0;
        private int _wrongAttempts = 0;
        private float _lockoutTimer = 0f;
        private string _currentInput = "";
        private bool _isInteracting = false;
        private PlayerController _activePlayer;
        private float _dangerScanTimer = 0f;
        private string _statusFeedback = "";
        private string _hoveredButton = null;

        private GameTaskObject _taskObj;
        public GameTaskObject TaskObject => _taskObj;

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
        public List<BioAutoDoorController> TargetDoors => targetDoors;
        public List<EBoxInteraction> RequiredEBoxes => requiredEBoxes;
        public string TargetPassword => _targetPassword;
        public bool IsUnlocked => _isUnlocked || (targetDoorController != null && targetDoorController.IsPasswordUnlocked);
        public float MaxInteractDistance => maxInteractDistance;

        public bool IsLockedOut => _lockoutTimer > 0f || (targetDoorController != null && targetDoorController.IsLockedOut);
        public float RemainingLockoutTime => _lockoutTimer > 0f ? _lockoutTimer : (targetDoorController != null ? targetDoorController.RemainingLockoutTime : 0f);
        public int WrongAttempts => _wrongAttempts;

        public bool IsPowered
        {
            get
            {
                // Cây nguồn điện (Power Hierarchy): Gốc (Nguồn tổng) -> Thân (Biến áp/Điều áp) -> Cành (E-Box phòng) -> Quả (Keypad & Cửa)
                // 1. Nếu GỐC (Máy phát/Máy cấp điện) hoặc THÂN (Biến áp/Điều áp) chết -> Keypad mất điện ngay lập tức!
                if (PowerGridManager.Instance != null)
                {
                    if (!PowerGridManager.Instance.IsMainPowerOnline) return false;
                    if (Zone != null && Zone.RequiresSecondaryRegulator && !PowerGridManager.Instance.IsSecondaryRegulatorOnline)
                        return false;
                }

                // 2. Nếu bảng thuộc về RoomPowerZone trong Scene -> Tuân thủ nghiêm ngặt trạng thái điện của phòng (Gốc + Thân + Cành E-Box)
                if (Zone != null)
                {
                    return Zone.IsRoomPowered;
                }

                // 3. Nếu có targetDoorController được quản lý điện
                if (targetDoorController != null)
                {
                    return targetDoorController.IsPowered;
                }

                // 4. Nếu có danh sách E-Box riêng
                if (requiredEBoxes != null && requiredEBoxes.Count > 0)
                {
                    foreach (var eb in requiredEBoxes)
                    {
                        if (eb != null && (eb.IsFixed || (eb.GetComponent<GameTaskObject>()?.IsCompleted ?? false)))
                            return true;
                    }
                    return false;
                }

                // 5. Fallback theo biến _isPowered
                return _isPowered;
            }
        }

        public void SetPowered(bool powered)
        {
            _isPowered = powered;
            if (!powered)
            {
                if (_isInteracting)
                {
                    StopDirectKeypadInput();
                }
                UpdateScreenDisplay();
            }
            else
            {
                // Khi có điện trở lại: Nếu trước đó đã giải mã xong, tự động mở cửa!
                if (_isUnlocked)
                {
                    ExecuteUnlockDoors();
                }
                UpdateScreenDisplay();
            }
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

        public void OnLocalInteract(PlayerController player)
        {
            OnInteract(player);
        }

        public string GetInteractionPrompt(PlayerController player)
        {
            if (!IsPowered)
            {
                if (Zone != null && Zone.HasEBoxes)
                {
                    if (!Zone.IsAnyEBoxFixed)
                        return "Bảng mật khẩu chưa có điện (Cần nối dây điện ở hộp E-Box của phòng)";
                    return "Bảng mật khẩu chưa có điện (Cần kiểm tra nguồn điện tổng)";
                }
                return "Bảng mật khẩu chưa có điện (Cần sửa máy điều áp / biến áp)";
            }
            if (IsUnlocked) return "Cửa đã mở khóa [OK]";

            if (IsLockedOut)
            {
                return $"[Bàn phím bị khóa {RemainingLockoutTime:F0}s] Vui lòng đợi...";
            }

            // Khi chưa bấm [E]: Giữ nguyên prompt theo đúng yêu cầu user
            if (!_isInteracting)
            {
                return "[E] " + interactionPrompt;
            }

            // Khi đang tương tác: Nếu chấm đỏ nhắm vào nút nào, hiển thị prompt bấm nút đó
            if (!string.IsNullOrEmpty(_hoveredButton))
            {
                return $"[Chuột Trái / E] Bấm: [ {GetButtonDisplayName(_hoveredButton)} ] | [ESC] Thoát";
            }

            string ans = string.IsNullOrEmpty(_currentInput) ? "_" : _currentInput;
            if (!string.IsNullOrEmpty(_statusFeedback))
                return $"[{_statusFeedback}] Lượt {_currentRound}/3: {_currentMathQuestion} = [{ans}] | [ESC] Thoát";
            return $"[Đang Nhập] Lượt {_currentRound}/3: {_currentMathQuestion} = [{ans}] | [ESC] Thoát";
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
                if (_taskObj == null) _taskObj = GetComponent<GameTaskObject>();
                return _taskObj != null && !_taskObj.IsTaskActive;
            }
        }

        public void OnInteract(PlayerController player)
        {
            if (!CanInteract(player)) return;
            StartDirectKeypadInput(player);
        }

        public void SubmitPassword(string inputCode)
        {
            if (!IsPowered)
            {
                Debug.LogWarning("[DoorPasswordBoard] Cửa chưa có điện (E-Box chưa được nối dây), không thể xác thực mật mã!");
                BioAutoDoorController.TriggerPasswordSubmitResult(false, WrongAttempts, 0f);
                return;
            }

            if (targetDoorController == null)
            {
                FindTargetDoor();
            }

            if (targetDoorController != null)
            {
                targetDoorController.SubmitPassword(inputCode);
            }
            else
            {
                // Fallback nếu không có targetDoorController (offline / unit test)
                bool correct = (inputCode == _targetPassword);
                if (correct)
                {
                    UnlockDoor();
                    BioAutoDoorController.TriggerPasswordSubmitResult(true, 0, 0f);
                }
                else
                {
                    if (audioSource != null && sfxWrong != null)
                        audioSource.PlayOneShot(sfxWrong);
                    BioAutoDoorController.TriggerPasswordSubmitResult(false, 1, 0f);
                }
            }
        }

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }

        public void SetTargetDoor(BioAutoDoorController door)
        {
            targetDoorController = door;
        }

        // ── Direct In-World Math Mechanism (3 Lượt - Basic Arithmetic) ─────────────
        private struct MathProblem
        {
            public string QuestionText;
            public int Answer;
        }

        private MathProblem GenerateMathProblem()
        {
            int op = Random.Range(0, 4); // 0: +, 1: -, 2: x, 3: :
            int a, b, answer;
            string text;

            switch (op)
            {
                case 0: // Cộng (+)
                    a = Random.Range(5, 50);
                    b = Random.Range(3, 40);
                    answer = a + b;
                    text = $"{a} + {b}";
                    break;

                case 1: // Trừ (-)
                    a = Random.Range(10, 60);
                    b = Random.Range(2, a); // Luôn đảm bảo đáp án dương
                    answer = a - b;
                    text = $"{a} - {b}";
                    break;

                case 2: // Nhân (x)
                    a = Random.Range(2, 10);
                    b = Random.Range(2, 10);
                    answer = a * b;
                    text = $"{a} \u00D7 {b}";
                    break;

                case 3: // Chia (:)
                default:
                    b = Random.Range(2, 10);
                    answer = Random.Range(2, 10);
                    a = b * answer; // Luôn chia hết
                    text = $"{a} \u00F7 {b}";
                    break;
            }

            return new MathProblem { QuestionText = text, Answer = answer };
        }

        public void StartDirectKeypadInput(PlayerController player)
        {
            if (!CanInteract(player)) return;

            _activePlayer = player;
            _isInteracting = true;
            _currentInput = "";
            _statusFeedback = "";
            _hoveredButton = null;

            if (string.IsNullOrEmpty(_currentMathQuestion))
            {
                _currentRound = 1;
                _wrongAttempts = 0;
                var p = GenerateMathProblem();
                _currentMathQuestion = p.QuestionText;
                _currentExpectedAnswer = p.Answer;
            }

            EnsureScreenDisplay();
            AlignScreenToRect();
            UpdateScreenDisplay();
        }

        public void StopDirectKeypadInput()
        {
            if (!_isInteracting) return;
            _isInteracting = false;
            _statusFeedback = "";
            _currentInput = "";
            _hoveredButton = null;

            _activePlayer = null;
            UpdateScreenDisplay();
        }

        private void SetPlayerInputLocked(bool locked)
        {
            // Để người chơi tự do lia chuột nhằm ngắm chấm tròn đỏ vào từng nút phím
            if (!locked && _activePlayer != null)
            {
                PlayerInputLockScope.ForceUnlockPlayer(_activePlayer);
            }
        }

        private void EnsureScreenDisplay()
        {
            if (screenTextMesh != null || screenTMP != null) return;

            screenTMP = GetComponentInChildren<TextMeshPro>(true);
            if (screenTMP != null) return;

            screenTextMesh = GetComponentInChildren<TextMesh>(true);
            if (screenTextMesh != null) return;

            var existingChild = transform.Find("ScreenText");
            if (existingChild == null) existingChild = transform.Find("KeyPadScreen_3DText");

            if (existingChild != null)
            {
                screenTextMesh = existingChild.GetComponent<TextMesh>();
                if (screenTextMesh != null) return;
            }

            // Tạo 3D TextMesh trực tiếp trên màn hình chữ nhật KeyPad (World Space, KHÔNG Canvas)
            GameObject screenObj = new GameObject("ScreenText");
            screenObj.transform.SetParent(transform, false);

            screenTextMesh = screenObj.AddComponent<TextMesh>();
            screenTextMesh.alignment = TextAlignment.Center;
            screenTextMesh.anchor = TextAnchor.MiddleCenter;
            screenTextMesh.fontSize = 32;
            screenTextMesh.fontStyle = FontStyle.Bold;
            screenTextMesh.characterSize = 0.04f;
            screenTextMesh.color = new Color(0.2f, 1f, 0.4f, 1f); // Neon green
        }

        public void AlignScreenToRect()
        {
            // Tôn trọng 100% vị trí, góc xoay và kích cỡ đã được tinh chỉnh trong Prefab KeyPadTrue.prefab.
            // Tuyệt đối không ghi đè position, rotation hay localScale để chữ không bị lệch hay quá to trong Playmode và Build.
        }

        public void UpdateScreenDisplay()
        {
            if (screenTextMesh == null && screenTMP == null)
            {
                EnsureScreenDisplay();
            }

            string displayString;
            if (!IsPowered)
            {
                displayString = "[MẤT ĐIỆN]\nCẦN E-BOX";
            }
            else if (IsWaitingForPhase)
            {
                displayString = "[CHƯA MỞ]\nCHƯA TỚI HỒI";
            }
            else if (IsUnlocked)
            {
                displayString = "[ACCESS GRANTED]\nCỬA ĐÃ MỞ";
            }
            else if (_lockoutTimer > 0f)
            {
                displayString = $"[BỊ KHÓA 10S]\nĐỢI {_lockoutTimer:F0}s";
            }
            else if (!_isInteracting)
            {
                // Khi chưa bấm E: Màn hình chữ nhật ở chế độ chờ
                displayString = "[KEYPAD SỐ]\nBẤM [E] ĐỂ NHẬP";
            }
            else
            {
                // Khi đang tương tác sau khi bấm E: Hiển thị phép tính rõ ràng
                string inputDisplay = string.IsNullOrEmpty(_currentInput) ? "____" : _currentInput;
                if (!string.IsNullOrEmpty(_statusFeedback))
                {
                    displayString = $"[{_statusFeedback}]\n{_currentMathQuestion} = {inputDisplay}";
                }
                else
                {
                    displayString = $"[LƯỢT {_currentRound}/3] {_currentMathQuestion} = ?\nĐÁP ÁN: [ {inputDisplay} ]";
                }
            }

            if (screenTMP != null)
            {
                screenTMP.text = displayString;
            }
            if (screenTextMesh != null)
            {
                screenTextMesh.text = displayString;
            }
        }

        private string ExtractButtonId(string objName)
        {
            if (string.IsNullOrEmpty(objName)) return null;
            objName = objName.ToUpper();
            if (objName.Contains("CLEAR") || objName.Contains("CLR")) return "CLEAR";
            if (objName.Contains("ENTER") || objName.Contains("ENT")) return "ENTER";
            if (objName.Contains("1")) return "1";
            if (objName.Contains("2")) return "2";
            if (objName.Contains("3")) return "3";
            if (objName.Contains("4")) return "4";
            if (objName.Contains("5")) return "5";
            if (objName.Contains("6")) return "6";
            if (objName.Contains("7")) return "7";
            if (objName.Contains("8")) return "8";
            if (objName.Contains("9")) return "9";
            if (objName.Contains("0")) return "0";
            return null;
        }

        private string GetButtonIdFromGrid(int row, int col)
        {
            if (row == 0)
            {
                if (col == 0) return "1";
                if (col == 1) return "2";
                if (col == 2) return "3";
            }
            else if (row == 1)
            {
                if (col == 0) return "4";
                if (col == 1) return "5";
                if (col == 2) return "6";
            }
            else if (row == 2)
            {
                if (col == 0) return "7";
                if (col == 1) return "8";
                if (col == 2) return "9";
            }
            else if (row == 3)
            {
                if (col == 0) return "CLEAR";
                if (col == 1) return "0";
                if (col == 2) return "ENTER";
            }
            return null;
        }

        private string GetButtonDisplayName(string btnId)
        {
            if (btnId == "CLEAR") return "CLEAR (Xóa)";
            if (btnId == "ENTER") return "ENTER (Nộp)";
            return btnId;
        }

        private void ExecuteButtonAction(string btnId)
        {
            if (string.IsNullOrEmpty(btnId)) return;

            if (btnId == "CLEAR")
            {
                _currentInput = "";
                _statusFeedback = "";
                if (audioSource != null && sfxButtonClick != null)
                    audioSource.PlayOneShot(sfxButtonClick);
                UpdateScreenDisplay();
                return;
            }

            if (btnId == "ENTER")
            {
                SubmitMathAnswer();
                return;
            }

            AddDigit(btnId);
            if (audioSource != null && sfxButtonClick != null)
                audioSource.PlayOneShot(sfxButtonClick);
        }

        private string CheckHoveredButton(PlayerController player)
        {
            if (player == null) return null;

            Camera cam = null;
            var pc = player.GetComponent<PlayerCamera>();
            if (pc != null) cam = pc.Camera;
            if (cam == null) cam = Camera.main;
            if (cam == null) return null;

            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit[] hits = Physics.RaycastAll(ray, maxInteractDistance + 2f);
            if (hits != null && hits.Length > 0)
            {
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                foreach (var hit in hits)
                {
                    if (hit.collider == null || hit.collider.isTrigger) continue;
                    if (player != null && (hit.transform == player.transform || hit.transform.IsChildOf(player.transform))) continue;

                    if (hit.transform == transform || hit.transform.IsChildOf(transform))
                    {
                        string hitName = hit.transform.name.ToUpper();
                        if (hitName.Contains("BTN_") || hitName.Contains("BUTTON_"))
                        {
                            string id = ExtractButtonId(hitName);
                            if (!string.IsNullOrEmpty(id)) return id;
                        }

                        // Fallback theo lưới nếu tia trúng thân tủ KeyPad
                        var mf = GetComponent<MeshFilter>();
                        if (mf != null && mf.sharedMesh != null)
                        {
                            Bounds b = mf.sharedMesh.bounds;
                            Vector3 localHit = transform.InverseTransformPoint(hit.point);

                            float normX = Mathf.InverseLerp(b.min.x, b.max.x, localHit.x);
                            float normY = Mathf.InverseLerp(b.min.z, b.max.z, localHit.z);

                            int col = -1;
                            if (normX >= 0.08f && normX < 0.38f) col = 0;
                            else if (normX >= 0.38f && normX < 0.62f) col = 1;
                            else if (normX >= 0.62f && normX < 0.92f) col = 2;

                            int row = -1;
                            if (normY >= 0.48f && normY < 0.66f) row = 0;
                            else if (normY >= 0.33f && normY < 0.48f) row = 1;
                            else if (normY >= 0.18f && normY < 0.33f) row = 2;
                            else if (normY >= 0.02f && normY < 0.18f) row = 3;

                            if (col != -1 && row != -1)
                            {
                                return GetButtonIdFromGrid(row, col);
                            }
                        }
                    }
                }
            }
            return null;
        }

        private void Update()
        {
            // Đếm ngược khóa bàn phím khi bị phạt Delay 10 giây
            if (_lockoutTimer > 0f)
            {
                _lockoutTimer -= Time.deltaTime;
                if (_lockoutTimer <= 0f)
                {
                    _lockoutTimer = 0f;
                    _statusFeedback = "Bàn phím đã mở khóa! Hãy nhập đáp án:";
                    UpdateScreenDisplay();
                }
                else
                {
                    UpdateScreenDisplay();
                }
            }

            if (!_isInteracting) return;

            // Mất điện đột ngột
            if (!IsPowered)
            {
                StopDirectKeypadInput();
                return;
            }

            // Quét an toàn và khoảng cách (Audit TaskManager)
            _dangerScanTimer += Time.deltaTime;
            if (_dangerScanTimer >= 0.2f)
            {
                _dangerScanTimer = 0f;
                if (_activePlayer == null)
                {
                    StopDirectKeypadInput();
                    return;
                }

                var pState = _activePlayer.GetComponent<PlayerState>();
                if (pState != null && pState.IsIncapacitated)
                {
                    StopDirectKeypadInput();
                    return;
                }

                Vector3 diff = transform.position - _activePlayer.transform.position;
                diff.y = Mathf.Max(0f, Mathf.Abs(diff.y) - 1.5f);
                if (diff.magnitude > maxInteractDistance + 1.2f)
                {
                    StopDirectKeypadInput();
                    return;
                }

                foreach (var p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
                {
                    if (p == null || p == _activePlayer) continue;
                    var ps = p.GetComponent<PlayerState>();
                    if (ps != null && ps.IsInfected)
                    {
                        if (Vector3.Distance(_activePlayer.transform.position, p.transform.position) < 7.0f)
                        {
                            StopDirectKeypadInput();
                            return;
                        }
                    }
                }
            }

            // Thoát bằng ESC
            bool escPressed = false;
            try
            {
                if (UnityEngine.InputSystem.Keyboard.current != null)
                    escPressed = UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
            }
            catch { }
            if (!escPressed)
            {
                try { escPressed = Input.GetKeyDown(KeyCode.Escape); } catch { }
            }
            if (escPressed)
            {
                StopDirectKeypadInput();
                return;
            }

            if (_lockoutTimer > 0f) return;

            // Quét nút được chấm tròn đỏ ngắm vào
            _hoveredButton = CheckHoveredButton(_activePlayer);

            // Bấm nút bằng Chuột Trái hoặc phím E
            bool clickPressed = false;
            try
            {
                if (UnityEngine.InputSystem.Mouse.current != null)
                    clickPressed = UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame;
            }
            catch { }
            if (!clickPressed)
            {
                try { clickPressed = Input.GetMouseButtonDown(0); } catch { }
            }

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

            if ((clickPressed || ePressed) && !string.IsNullOrEmpty(_hoveredButton))
            {
                ExecuteButtonAction(_hoveredButton);
                return;
            }

            HandleKeypadInput();
        }

        private void HandleKeypadInput()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                {
                    SubmitMathAnswer();
                    return;
                }

                if (kb.backspaceKey.wasPressedThisFrame)
                {
                    if (_currentInput.Length > 0)
                    {
                        _currentInput = _currentInput.Substring(0, _currentInput.Length - 1);
                        _statusFeedback = "";
                        UpdateScreenDisplay();
                    }
                    return;
                }

                if (kb.deleteKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame)
                {
                    _currentInput = "";
                    _statusFeedback = "";
                    UpdateScreenDisplay();
                    return;
                }

                if (kb.digit0Key.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame) { AddDigit("0"); return; }
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) { AddDigit("1"); return; }
                if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) { AddDigit("2"); return; }
                if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) { AddDigit("3"); return; }
                if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) { AddDigit("4"); return; }
                if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) { AddDigit("5"); return; }
                if (kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame) { AddDigit("6"); return; }
                if (kb.digit7Key.wasPressedThisFrame || kb.numpad7Key.wasPressedThisFrame) { AddDigit("7"); return; }
                if (kb.digit8Key.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame) { AddDigit("8"); return; }
                if (kb.digit9Key.wasPressedThisFrame || kb.numpad9Key.wasPressedThisFrame) { AddDigit("9"); return; }
            }

            try
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    SubmitMathAnswer();
                    return;
                }
                if (Input.GetKeyDown(KeyCode.Backspace))
                {
                    if (_currentInput.Length > 0)
                    {
                        _currentInput = _currentInput.Substring(0, _currentInput.Length - 1);
                        _statusFeedback = "";
                        UpdateScreenDisplay();
                    }
                    return;
                }
                if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.C))
                {
                    _currentInput = "";
                    _statusFeedback = "";
                    UpdateScreenDisplay();
                    return;
                }
                for (int i = 0; i <= 9; i++)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i))
                    {
                        AddDigit(i.ToString());
                        return;
                    }
                }
            }
            catch { }
        }

        private void AddDigit(string digit)
        {
            if (_currentInput.Length >= 4) return;
            _currentInput += digit;
            _statusFeedback = "";
            UpdateScreenDisplay();
        }

        private void SubmitMathAnswer()
        {
            if (_currentInput.Length == 0)
            {
                _statusFeedback = "CHƯA NHẬP ĐÁP ÁN";
                UpdateScreenDisplay();
                return;
            }

            if (!int.TryParse(_currentInput, out int enteredVal))
            {
                _currentInput = "";
                UpdateScreenDisplay();
                return;
            }

            if (enteredVal == _currentExpectedAnswer)
            {
                if (audioSource != null && sfxSuccess != null)
                    audioSource.PlayOneShot(sfxSuccess);

                if (_currentRound < 3)
                {
                    _currentRound++;
                    _currentInput = "";
                    _wrongAttempts = 0;
                    var nextProb = GenerateMathProblem();
                    _currentMathQuestion = nextProb.QuestionText;
                    _currentExpectedAnswer = nextProb.Answer;
                    _statusFeedback = $"ĐÚNG! LƯỢT {_currentRound}/3";
                    UpdateScreenDisplay();
                }
                else
                {
                    _statusFeedback = "ĐÚNG! ĐANG MỞ CỬA...";
                    UpdateScreenDisplay();
                    UnlockDoor();
                    StopDirectKeypadInput();
                }
            }
            else
            {
                _wrongAttempts++;
                if (audioSource != null && sfxWrong != null)
                    audioSource.PlayOneShot(sfxWrong);

                _currentInput = "";

                if (_wrongAttempts >= 3)
                {
                    // Sai 3 lần: Reset về lượt 1, Delay 10 giây, sinh câu hỏi mới
                    _currentRound = 1;
                    _wrongAttempts = 0;
                    _lockoutTimer = 10f;
                    var newProb = GenerateMathProblem();
                    _currentMathQuestion = newProb.QuestionText;
                    _currentExpectedAnswer = newProb.Answer;
                    _statusFeedback = "SAI 3 LẦN! KHÓA 10 GIÂY";
                    UpdateScreenDisplay();
                }
                else
                {
                    // Sai < 3 lần: Cho phép làm lại phép tính hiện tại
                    _statusFeedback = $"SAI! HÃY LÀM LẠI ({_wrongAttempts}/3)";
                    UpdateScreenDisplay();
                }
            }
        }

        // ── Unity Lifecycle ───────────────────────────────────────────────────────

        private void OnEnable()
        {
            BioAutoDoorController.OnPasswordCodeChanged += HandlePasswordCodeChanged;
            BioAutoDoorController.OnPasswordDoorUnlocked += HandlePasswordDoorUnlocked;
        }

        private void OnDisable()
        {
            BioAutoDoorController.OnPasswordCodeChanged -= HandlePasswordCodeChanged;
            BioAutoDoorController.OnPasswordDoorUnlocked -= HandlePasswordDoorUnlocked;
            if (_isInteracting)
            {
                StopDirectKeypadInput();
            }
        }

        private void HandlePasswordCodeChanged(BioAutoDoorController door, int code)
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
                    Debug.Log($"[DoorPasswordBoard] Đã đồng bộ mật mã mới từ {door.DoorDisplayName}: {_targetPassword}");
                    return;
                }

                UpdatePasswordFromDoor();
            }
        }

        private void HandlePasswordDoorUnlocked(BioAutoDoorController door)
        {
            if (targetDoorController == null || door == targetDoorController)
            {
                _isUnlocked = true;
                UpdateScreenDisplay();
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

            // Tự động tìm các E-Box anh em (sibling) hoặc trong cùng phòng nếu inspector chưa kéo thả
            if (requiredEBoxes == null || requiredEBoxes.Count == 0)
            {
                if (transform.parent != null)
                {
                    var siblings = transform.parent.GetComponentsInChildren<EBoxInteraction>(true);
                    if (siblings != null && siblings.Length > 0)
                    {
                        if (requiredEBoxes == null) requiredEBoxes = new List<EBoxInteraction>();
                        requiredEBoxes.AddRange(siblings);
                    }
                }
            }

            // Đảm bảo targetDoorController cũng có trong targetDoors nếu chưa có
            if (targetDoorController != null && (targetDoors == null || !targetDoors.Contains(targetDoorController)))
            {
                if (targetDoors == null) targetDoors = new List<BioAutoDoorController>();
                targetDoors.Add(targetDoorController);
            }

            UpdatePasswordFromDoor();

            if (string.IsNullOrEmpty(_currentMathQuestion))
            {
                var p = GenerateMathProblem();
                _currentMathQuestion = p.QuestionText;
                _currentExpectedAnswer = p.Answer;
                _currentRound = 1;
                _wrongAttempts = 0;
            }

            EnsureScreenDisplay();
            UpdateScreenDisplay();

            _taskObj = GetComponent<GameTaskObject>();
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

            UpdateScreenDisplay();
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
        }

        // ── Trigger Zone Backup (Đảm bảo 100% bấm E là tương tác KeyPad trực tiếp) ─────────────────────

        private void OnTriggerStay(Collider other)
        {
            if (!IsPowered || _isUnlocked) return;
            if (_isInteracting) return;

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
                StartDirectKeypadInput(player);
            }
        }

        // ── Bắt Đầu Tương Tác Trực Tiếp Trên KeyPadTrue (Không dùng Canvas) ─────────

        public void OpenPasswordCanvas(PlayerController player)
        {
            // Tương thích ngược: Thay vì mở PasswordDoorCanvas, chuyển 100% sang nhập trực tiếp trên 3D KeyPad
            if (!CanInteract(player)) return;
            StartDirectKeypadInput(player);
        }

        // ── Mở Cửa Khi Giải Mã Đúng ──────────────────────────────────────────────

        public void UnlockDoor()
        {
            if (_isUnlocked || (targetDoorController != null && targetDoorController.IsPasswordUnlocked))
                return;

            _isUnlocked = true;

            // Báo cáo hoàn thành nhiệm vụ nếu có GameTaskObject gắn trên bảng
            if (_taskObj == null) _taskObj = GetComponent<GameTaskObject>();
            if (_taskObj != null)
            {
                _taskObj.ReportComplete();
            }

            if (audioSource != null && sfxSuccess != null)
            {
                audioSource.PlayOneShot(sfxSuccess);
            }

            if (!IsPowered)
            {
                Debug.LogWarning("[DoorPasswordBoard] Mật khẩu chính xác nhưng phòng đang MẤT ĐIỆN! Trạng thái mở khóa đã lưu, cửa sẽ tự động trượt mở ngay khi có điện lại.");
                return;
            }

            ExecuteUnlockDoors();
        }

        private void ExecuteUnlockDoors()
        {
            // 1. Mở danh sách tất cả các cửa được chọn (Tùy chọn theo user, mở cùng lúc nhiều cửa)
            if (targetDoors != null && targetDoors.Count > 0)
            {
                foreach (var door in targetDoors)
                {
                    if (door != null)
                    {
                        door.ForceUnlockAndOpen();
                    }
                }
            }

            // 2. Mở ĐỒNG LOẠT TẤT CẢ CỬA thuộc phòng này nếu có RoomPowerZone
            if (Zone != null)
            {
                Zone.UnlockAndOpenAllRoomDoors();
            }
            // 3. Fallback nếu chỉ liên kết với 1 cửa đơn lẻ ngoài phòng
            else if (targetDoorController != null && (targetDoors == null || !targetDoors.Contains(targetDoorController)))
            {
                targetDoorController.ForceUnlockAndOpen();
            }
            // 4. Fallback nếu cửa chỉ dùng Animator đơn thuần
            else if (targetDoorAnimator != null)
            {
                targetDoorAnimator.enabled = true;
                targetDoorAnimator.SetTrigger("Open");
                targetDoorAnimator.Play("Bio_AutoDoor_Open");
            }

            Debug.Log($"[DoorPasswordBoard] ĐÃ MỞ CỬA THÀNH CÔNG: {(targetDoorController != null ? targetDoorController.name : gameObject.name)}");
        }
    }
}
