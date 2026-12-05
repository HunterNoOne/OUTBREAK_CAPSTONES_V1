using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using OUTBREAK.Game;
using OUTBREAK.DCA;
using Outbreak.Game.Workflow;
using Outbreak.UI;

namespace Outbreak.PasswordDoor
{
    /// <summary>
    /// Điều khiển toàn bộ UI của PasswordDoorCanvas (Bàn phím nhập mật khẩu).
    /// Script này được gắn trực tiếp lên PasswordDoorCanvas.
    /// </summary>
    public class PasswordDoorUI : MonoBehaviour
    {
        public static PasswordDoorUI Instance { get; set; }

        [Header("Main Panels")]
        [Tooltip("Panel chứa toàn bộ giao diện")]
        [SerializeField] private GameObject rootPanel;

        [Header("Hints (Tùy chọn)")]
        [Tooltip("TextMeshProUGUI hiển thị gợi ý (nếu có)")]
        [SerializeField] private TextMeshProUGUI[] morseHintTexts;

        [Header("Password Input Display (Bảng Vào Mật Khẩu)")]
        [Tooltip("4 TextMeshProUGUI hiển thị 4 chữ số người chơi đã bấm")]
        [SerializeField] private TextMeshProUGUI[] inputDigitTexts; // 4 phần tử

        [Tooltip("Text thông báo kết quả (Đúng/Sai/Hướng dẫn)")]
        [SerializeField] private TextMeshProUGUI feedbackText;

        [Header("Numpad Buttons")]
        [Tooltip("Các nút số từ 0 đến 9")]
        [SerializeField] private Button button0;
        [SerializeField] private Button button1;
        [SerializeField] private Button button2;
        [SerializeField] private Button button3;
        [SerializeField] private Button button4;
        [SerializeField] private Button button5;
        [SerializeField] private Button button6;
        [SerializeField] private Button button7;
        [SerializeField] private Button button8;
        [SerializeField] private Button button9;

        [Header("Action Buttons")]
        [Tooltip("Nút xóa toàn bộ (CLEAR)")]
        [SerializeField] private Button clearButton;
        [Tooltip("Nút Xác nhận (ENTER)")]
        [SerializeField] private Button enterButton;
        [Tooltip("Nút xóa 1 ký tự (⌫) - dự phòng")]
        [SerializeField] private Button backspaceButton;
        [Tooltip("Nút đóng bảng (X hoặc Thoát)")]
        [SerializeField] private Button closeButton;

        [Header("Colors & Feedback")]
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color successColor = new Color(0.2f, 1f, 0.4f, 1f);
        [SerializeField] private Color errorColor = new Color(1f, 0.3f, 0.3f, 1f);

        [Header("Audio (Tùy chọn)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip sfxButtonClick;
        [SerializeField] private AudioClip sfxCorrect;
        [SerializeField] private AudioClip sfxWrong;

        // ── Internal State ────────────────────────────────────────────────────────
        private PlayerController _activePlayer;
        private DoorPasswordBoard _activeBoard;
        private string _currentInput = "";
        private bool _isProcessingResult = false;
        private bool _isOpen = false;
        private Coroutine _resultRoutine;

        // ── Math Password Mechanism (3 Lượt - 3 Rounds) ───────────────────────────
        private const int TOTAL_ROUNDS = 3;
        private int _currentRound = 1;
        private string _currentMathQuestion = "";
        private int _currentExpectedAnswer = 0;
        private int _wrongAttempts = 0;
        private float _lockoutRemaining = 0f;
        private float _dangerScanTimer = 0f;
        private string _statusFeedback = "";
        private Color _statusColor = Color.white;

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
                case 0: // Phép cộng (+)
                    a = Random.Range(3, 50);
                    b = Random.Range(3, 50);
                    answer = a + b;
                    text = $"{a} + {b}";
                    break;

                case 1: // Phép trừ (-)
                    a = Random.Range(10, 99);
                    b = Random.Range(2, a); // Đảm bảo hiệu luôn dương
                    answer = a - b;
                    text = $"{a} - {b}";
                    break;

                case 2: // Phép nhân (x)
                    a = Random.Range(2, 10);
                    b = Random.Range(2, 10);
                    answer = a * b;
                    text = $"{a} × {b}";
                    break;

                case 3: // Phép chia (:)
                default:
                    b = Random.Range(2, 10); // Số chia
                    answer = Random.Range(2, 12); // Thương số
                    a = b * answer; // Số bị chia (đảm bảo chia hết 100%)
                    text = $"{a} ÷ {b}";
                    break;
            }

            return new MathProblem { QuestionText = text, Answer = answer };
        }

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            Instance = this;

            // Đăng ký sự kiện các nút số
            RegisterButton(button0, "0");
            RegisterButton(button1, "1");
            RegisterButton(button2, "2");
            RegisterButton(button3, "3");
            RegisterButton(button4, "4");
            RegisterButton(button5, "5");
            RegisterButton(button6, "6");
            RegisterButton(button7, "7");
            RegisterButton(button8, "8");
            RegisterButton(button9, "9");

            // Nút Enter / Submit
            if (enterButton != null)
                enterButton.onClick.AddListener(OnSubmitClicked);
            if (submitButton != null && submitButton != enterButton)
                submitButton.onClick.AddListener(OnSubmitClicked);

            if (backspaceButton != null)
                backspaceButton.onClick.AddListener(OnBackspaceClicked);

            if (clearButton != null)
                clearButton.onClick.AddListener(OnClearClicked);

            if (closeButton != null)
                closeButton.onClick.AddListener(Close);

            // Mặc định ẩn canvas khi khởi động
            if (rootPanel != null)
                rootPanel.SetActive(false);
            else
                gameObject.SetActive(false);
        }

        private void RegisterButton(Button btn, string digit)
        {
            if (btn != null)
            {
                btn.onClick.AddListener(() => OnDigitClicked(digit));
            }
        }

        private void Update()
        {
            if (!_isOpen) return;

            // Nhận phím ESC để đóng UI
            bool escPressed = false;
            try
            {
                if (Keyboard.current != null)
                    escPressed = Keyboard.current.escapeKey.wasPressedThisFrame;
            }
            catch { }

            if (!escPressed)
            {
                try { escPressed = Input.GetKeyDown(KeyCode.Escape); } catch { }
            }

            if (escPressed)
            {
                EscapeInputCoordinator.ConsumeEscapeThisFrame();
                Close();
                return;
            }

            // Đóng bảng nếu người chơi di chuyển quá xa (bị đẩy, bị tấn công)
            if (_activeBoard != null && _activePlayer != null)
            {
                Vector3 diff = _activeBoard.transform.position - _activePlayer.transform.position;
                diff.y = Mathf.Max(0f, Mathf.Abs(diff.y) - 1.5f);
                if (diff.magnitude > _activeBoard.MaxInteractDistance + 1.5f)
                {
                    Close();
                    return;
                }
            }

            // Danger Scan (Chuẩn audit TaskManager): Quét Infected áp sát < 7m hoặc người chơi bị hạ gục
            _dangerScanTimer += Time.unscaledDeltaTime;
            if (_dangerScanTimer >= 0.2f)
            {
                _dangerScanTimer = 0f;
                if (_activePlayer != null)
                {
                    var pState = _activePlayer.GetComponent<PlayerState>();
                    if (pState != null && pState.IsIncapacitated)
                    {
                        Close();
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
                                Close();
                                return;
                            }
                        }
                    }
                }
            }

            // KIỂM TRA MẤT ĐIỆN KHẨN CẤP: Nếu phòng hoặc bảng bị mất điện khi đang mở UI
            if (_activeBoard != null && !_activeBoard.IsPowered)
            {
                if (!_isProcessingResult)
                {
                    _isProcessingResult = true;
                    SetFeedback("⚠️ ROOM POWER LOST! KEYPAD OFFLINE.", errorColor);
                    CancelInvoke(nameof(Close));
                    Invoke(nameof(Close), 1.0f);
                }
                return;
            }

            // Xử lý đếm ngược khi bị phạt Delay 10 giây
            if (_lockoutRemaining > 0f)
            {
                _lockoutRemaining -= Time.unscaledDeltaTime;
                if (_lockoutRemaining <= 0f)
                {
                    _lockoutRemaining = 0f;
                    _isProcessingResult = false;
                    _currentRound = 1;
                    _wrongAttempts = 0;
                    var p = GenerateMathProblem();
                    _currentMathQuestion = p.QuestionText;
                    _currentExpectedAnswer = p.Answer;
                    _currentInput = "";
                    _statusFeedback = "Keypad unlocked! Enter the answer:";
                    _statusColor = normalColor;
                }
                UpdateDisplay();
                return;
            }

            if (_isProcessingResult) return;

            // Hỗ trợ gõ trực tiếp số từ bàn phím (Cả phím số thường và Numpad)
            HandleKeyboardInput();
        }

        private void HandleKeyboardInput()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                {
                    OnSubmitClicked();
                    return;
                }

                // Phím số hàng trên (0-9) & Numpad (0-9)
                if (kb.digit0Key.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame) { OnDigitClicked("0"); return; }
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) { OnDigitClicked("1"); return; }
                if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) { OnDigitClicked("2"); return; }
                if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) { OnDigitClicked("3"); return; }
                if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) { OnDigitClicked("4"); return; }
                if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) { OnDigitClicked("5"); return; }
                if (kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame) { OnDigitClicked("6"); return; }
                if (kb.digit7Key.wasPressedThisFrame || kb.numpad7Key.wasPressedThisFrame) { OnDigitClicked("7"); return; }
                if (kb.digit8Key.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame) { OnDigitClicked("8"); return; }
                if (kb.digit9Key.wasPressedThisFrame || kb.numpad9Key.wasPressedThisFrame) { OnDigitClicked("9"); return; }

                // Xóa 1 ký tự
                if (kb.backspaceKey.wasPressedThisFrame)
                {
                    OnBackspaceClicked();
                    return;
                }

                // Xóa toàn bộ
                if (kb.deleteKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame)
                {
                    OnClearClicked();
                    return;
                }
            }

            // Fallback an toàn cho Legacy Input (nếu có hỗ trợ)
            try
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    OnSubmitClicked();
                    return;
                }

                for (int i = 0; i <= 9; i++)
                {
                    KeyCode alphaKey = KeyCode.Alpha0 + i;
                    KeyCode keypadKey = KeyCode.Keypad0 + i;

                    if (Input.GetKeyDown(alphaKey) || Input.GetKeyDown(keypadKey))
                    {
                        OnDigitClicked(i.ToString());
                        return;
                    }
                }

                if (Input.GetKeyDown(KeyCode.Backspace))
                {
                    OnBackspaceClicked();
                }
                else if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.C))
                {
                    OnClearClicked();
                }
            }
            catch { }
        }

        // ── Public API ────────────────────────────────────────────────────────────

        /// <summary>
        /// Mở bảng nhập mật khẩu cho người chơi đang đứng trước cửa.
        /// </summary>
        [Tooltip("Nút Xác nhận (Enter/OK) - tùy chọn")]
        [SerializeField] private Button submitButton;

        private void OnEnable()
        {
            BioAutoDoorController.OnPasswordSubmitResult += HandleSubmitResult;
        }

        private void OnDisable()
        {
            BioAutoDoorController.OnPasswordSubmitResult -= HandleSubmitResult;
            if (_isOpen)
            {
                Close();
            }
            else
            {
                SetPlayerInputLocked(false);
            }
            EscapeInputCoordinator.UnregisterBlocker(this);
        }

        private void OnDestroy()
        {
            EscapeInputCoordinator.UnregisterBlocker(this);
        }

        private void HandleSubmitResult(bool isCorrect, int wrongCount, float lockoutDuration)
        {
            if (!_isOpen) return;

            if (isCorrect)
            {
                if (_resultRoutine != null) StopCoroutine(_resultRoutine);
                _resultRoutine = StartCoroutine(CompleteAndCloseRoutine());
            }
        }

        /// <summary>
        /// Mở bảng nhập mã Numpad cho người chơi đang đứng trước cửa KeyPadTrue.
        /// (ĐÃ VÔ HIỆU HÓA CANVAS: 100% hiển thị trên mô hình 3D KeyPadTrue, không bao giờ mở Canvas)
        /// </summary>
        public void Open(PlayerController player, DoorPasswordBoard board)
        {
            Close();
            if (board != null)
            {
                board.StartDirectKeypadInput(player);
            }
        }

        /// <summary>
        /// Đóng bảng và hoàn trả điều khiển cho người chơi.
        /// </summary>
        public void Close()
        {
            if (!_isOpen) return;
            _isOpen = false;
            EscapeInputCoordinator.UnregisterBlocker(this);
            _isProcessingResult = false;

            CancelInvoke();
            if (_resultRoutine != null)
            {
                StopCoroutine(_resultRoutine);
                _resultRoutine = null;
            }

            SetPlayerInputLocked(false);

            if (rootPanel != null)
                rootPanel.SetActive(false);
            gameObject.SetActive(false);

            _activeBoard = null;
        }

        // ── Xử Lý Nhập Số & Tính Toán ─────────────────────────────────────────────

        private void OnDigitClicked(string digit)
        {
            if (_activeBoard != null && !_activeBoard.IsPowered)
            {
                SetFeedback("⚠️ KEYPAD HAS NO POWER! WIRE THE E-BOX FIRST.", errorColor);
                return;
            }

            if (_lockoutRemaining > 0f || _isProcessingResult || _currentInput.Length >= 4) return;

            PlaySound(sfxButtonClick);
            _currentInput += digit;
            UpdateDisplay();
        }

        private void OnSubmitClicked()
        {
            if (_lockoutRemaining > 0f || _isProcessingResult) return;

            if (_activeBoard != null && !_activeBoard.IsPowered)
            {
                SetFeedback("⚠️ KEYPAD HAS NO POWER! WIRE THE E-BOX FIRST.", errorColor);
                return;
            }

            if (_currentInput.Length == 0)
            {
                _statusFeedback = "PLEASE ENTER THE ANSWER AND PRESS ENTER!";
                _statusColor = errorColor;
                UpdateDisplay();
                return;
            }

            CheckMathAnswer();
        }

        private void OnBackspaceClicked()
        {
            if (_lockoutRemaining > 0f || _isProcessingResult || _currentInput.Length == 0) return;

            PlaySound(sfxButtonClick);
            _currentInput = _currentInput.Substring(0, _currentInput.Length - 1);
            UpdateDisplay();
        }

        private void OnClearClicked()
        {
            if (_lockoutRemaining > 0f || _isProcessingResult) return;

            PlaySound(sfxButtonClick);
            _currentInput = "";
            _statusFeedback = "CLEARED. RE-ENTER THE ANSWER AND PRESS ENTER.";
            _statusColor = normalColor;
            UpdateDisplay();
        }

        private void CheckMathAnswer()
        {
            if (_activeBoard == null) return;

            if (int.TryParse(_currentInput, out int enteredVal) && enteredVal == _currentExpectedAnswer)
            {
                // Đúng phép tính!
                PlaySound(sfxCorrect);

                if (_currentRound < TOTAL_ROUNDS)
                {
                    // "nếu bấm đúng thì nhảy qua cái khác"
                    _currentRound++;
                    _currentInput = "";
                    var nextP = GenerateMathProblem();
                    _currentMathQuestion = nextP.QuestionText;
                    _currentExpectedAnswer = nextP.Answer;

                    _statusFeedback = $"✓ CORRECT! MOVING TO ROUND {_currentRound}/{TOTAL_ROUNDS}...";
                    _statusColor = successColor;
                    UpdateDisplay();
                }
                else
                {
                    // Hoàn thành cả 3 lượt!
                    _isProcessingResult = true;
                    _statusFeedback = "🎉 ALL 3 ROUNDS CORRECT! OPENING DOOR...";
                    _statusColor = successColor;
                    UpdateDisplay();

                    if (_activeBoard != null && !_activeBoard.IsUnlocked)
                    {
                        _activeBoard.UnlockDoor();
                    }

                    if (_resultRoutine != null) StopCoroutine(_resultRoutine);
                    _resultRoutine = StartCoroutine(CompleteAndCloseRoutine());
                }
            }
            else
            {
                // Sai phép tính!
                PlaySound(sfxWrong);
                _wrongAttempts++;
                _currentInput = "";

                if (_wrongAttempts < 3)
                {
                    // "nếu bấm sai làm lại phép tính"
                    _statusFeedback = $"✗ WRONG ANSWER! Try again (Mistakes {_wrongAttempts}/3)";
                    _statusColor = errorColor;
                    UpdateDisplay();
                }
                else
                {
                    // "sai 3 lần thì reset lại và hiện phép tính khác", "Delay 10 giây"
                    _currentRound = 1;
                    _wrongAttempts = 0;
                    var resetP = GenerateMathProblem();
                    _currentMathQuestion = resetP.QuestionText;
                    _currentExpectedAnswer = resetP.Answer;
                    _lockoutRemaining = 10.0f; // Delay đúng 10 giây!

                    _statusFeedback = "⚠️ 3 MISTAKES! RESETTING TO ROUND 1 & LOCKED FOR 10s!";
                    _statusColor = errorColor;
                    UpdateDisplay();
                }
            }
        }

        private IEnumerator CompleteAndCloseRoutine()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            Close();
        }

        private void UpdateDisplay()
        {
            if (_activeBoard != null && !_activeBoard.IsPowered)
            {
                SetFeedback("⚠️ KEYPAD HAS NO POWER!\nWIRE THE ROOM'S E-BOX FIRST.", errorColor);
                ClearDigitTexts();
                return;
            }

            if (_lockoutRemaining > 0f)
            {
                SetFeedback($"⚠️ 3 MISTAKES! KEYPAD LOCKED: {Mathf.CeilToInt(_lockoutRemaining)}s\n(New equation will load at Round 1/3)", errorColor);
                ClearDigitTexts();
                return;
            }

            string header = $"[ROUND {_currentRound}/{TOTAL_ROUNDS}]  {_currentMathQuestion} = ?";
            string msg = string.IsNullOrEmpty(_statusFeedback) ? "Enter answer and press ENTER" : _statusFeedback;
            SetFeedback($"{header}\n{msg}", _statusColor);

            if (inputDigitTexts != null)
            {
                for (int i = 0; i < inputDigitTexts.Length; i++)
                {
                    if (inputDigitTexts[i] == null) continue;
                    if (i < _currentInput.Length)
                    {
                        inputDigitTexts[i].text = $"[ {_currentInput[i]} ]";
                    }
                    else
                    {
                        inputDigitTexts[i].text = "[   ]";
                    }
                }
            }
        }

        private void ClearDigitTexts()
        {
            if (inputDigitTexts != null)
            {
                for (int i = 0; i < inputDigitTexts.Length; i++)
                {
                    if (inputDigitTexts[i] != null) inputDigitTexts[i].text = "[   ]";
                }
            }
        }

        private void SetFeedback(string msg, Color col)
        {
            if (feedbackText != null)
            {
                feedbackText.text = msg;
                feedbackText.color = col;
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        private void SetPlayerInputLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;

            if (_activePlayer == null)
            {
                foreach (var p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
                {
                    if (p.Object != null && p.Object.IsValid && p.HasInputAuthority)
                    {
                        _activePlayer = p;
                        break;
                    }
                }
            }

            if (_activePlayer != null)
            {
                var cam = _activePlayer.GetComponent<PlayerCamera>();
                if (cam != null) cam.enabled = !locked;

                var detector = _activePlayer.GetComponent<PlayerInteractionDetector>();
                if (detector != null) detector.enabled = !locked;
            }

            if (!locked)
            {
                PlayerInputLockScope.ForceUnlockPlayer(_activePlayer);
            }
        }
    }
}
