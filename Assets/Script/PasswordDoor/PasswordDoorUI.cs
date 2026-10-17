using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using OUTBREAK.Game;
using OUTBREAK.DCA;

namespace Outbreak.PasswordDoor
{
    /// <summary>
    /// Điều khiển toàn bộ UI của PasswordDoorCanvas theo thiết kế giao diện mã Morse.
    /// Script này được gắn trực tiếp lên PasswordDoorCanvas.
    /// </summary>
    public class PasswordDoorUI : MonoBehaviour
    {
        public static PasswordDoorUI Instance { get; set; }

        [Header("Main Panels")]
        [Tooltip("Panel chứa toàn bộ giao diện")]
        [SerializeField] private GameObject rootPanel;

        [Header("Morse Hints (Bảng Gợi Ý Mật Khẩu Đã Nhận)")]
        [Tooltip("4 TextMeshProUGUI hiển thị 4 mã Morse")]
        [SerializeField] private TextMeshProUGUI[] morseHintTexts; // 4 phần tử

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

            // KIỂM TRA MẤT ĐIỆN KHẨN CẤP: Nếu phòng hoặc bảng bị mất điện khi đang mở UI
            if (_activeBoard != null && !_activeBoard.IsPowered)
            {
                if (!_isProcessingResult)
                {
                    _isProcessingResult = true;
                    SetFeedback("⚠️ MẤT ĐIỆN PHÒNG! BÀN PHÍM BỊ NGẮT NGUỒN.", errorColor);
                    CancelInvoke(nameof(Close));
                    Invoke(nameof(Close), 1.0f);
                }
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
        /// Mở bảng giải mã Morse cho người chơi đang đứng trước cửa.
        /// </summary>
        [Tooltip("Nút Xác nhận (Enter/OK) - tùy chọn")]
        [SerializeField] private Button submitButton;

        private void OnEnable()
        {
            BioAutoDoorController.OnMorseSubmitResult += HandleSubmitResult;
        }

        private void OnDisable()
        {
            BioAutoDoorController.OnMorseSubmitResult -= HandleSubmitResult;
            if (_isOpen)
            {
                Close();
            }
            else
            {
                SetPlayerInputLocked(false);
            }
        }

        private void HandleSubmitResult(bool isCorrect, int wrongCount, float lockoutDuration)
        {
            if (!_isOpen) return;

            if (_resultRoutine != null)
            {
                StopCoroutine(_resultRoutine);
                _resultRoutine = null;
            }

            if (isCorrect)
            {
                _resultRoutine = StartCoroutine(CorrectPasswordRoutine());
            }
            else
            {
                _resultRoutine = StartCoroutine(WrongPasswordRoutine(wrongCount, lockoutDuration));
            }
        }

        // ── Public API ────────────────────────────────────────────────────────────

        /// <summary>
        /// Mở bảng nhập mã Numpad cho Survivor đang đứng trước cửa Kho Mật.
        /// - Nếu có DCA: Che mã Morse, DCA phải xem qua Camera và báo qua voice.
        /// - Nếu không có DCA (fallback): Hiện trực tiếp chuỗi Morse trên bảng để Survivor tự tra cứu.
        /// </summary>
        public void Open(PlayerController player, DoorPasswordBoard board)
        {
            if (board == null || board.IsUnlocked) return;

            board.UpdatePasswordFromDoor();

            _activePlayer = player;
            _activeBoard = board;
            _currentInput = "";
            _isProcessingResult = false;
            _isOpen = true;

            // Kiểm tra xem có người chơi DCA trong trận không
            bool hasDCA = false;
            foreach (var ps in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
            {
                if (ps != null && ps.IsDCA) { hasDCA = true; break; }
            }

            if (morseHintTexts != null && morseHintTexts.Length > 0)
            {
                for (int i = 0; i < morseHintTexts.Length; i++)
                {
                    if (morseHintTexts[i] == null) continue;
                    if (hasDCA)
                    {
                        morseHintTexts[i].text = "[ ? ? ? ? ? ]";
                    }
                    else
                    {
                        if (board.MorseCodes != null && i < board.MorseCodes.Length)
                        {
                            morseHintTexts[i].text = board.MorseCodes[i];
                        }
                        else
                        {
                            morseHintTexts[i].text = "[ ? ? ? ? ? ]";
                        }
                    }
                }
            }

            UpdateDisplay();

            if (board.IsLockedOut)
            {
                if (_resultRoutine != null) StopCoroutine(_resultRoutine);
                _resultRoutine = StartCoroutine(LockoutCountdownRoutine(board.RemainingLockoutTime));
            }
            else if (!board.IsPowered)
            {
                SetFeedback("BÀN PHÍM CHƯA CÓ ĐIỆN! CẦN NỐI DÂY Ở HỘP E-BOX CỦA PHÒNG.", errorColor);
            }
            else if (hasDCA)
            {
                SetFeedback("HÃY HỎI DCA QUA VOICE CHAT ĐỂ LẤY MÃ MORSE", normalColor);
            }
            else
            {
                SetFeedback("KHÔNG CÓ DCA TRONG PHÒNG: MÃ MORSE ĐÃ HIỆN TRÊN BẢNG ĐỂ TỰ TRA CỨU", normalColor);
            }

            if (rootPanel != null)
                rootPanel.SetActive(true);
            gameObject.SetActive(true);

            SetPlayerInputLocked(true);
        }

        /// <summary>
        /// Đóng bảng và hoàn trả điều khiển cho người chơi.
        /// </summary>
        public void Close()
        {
            if (!_isOpen) return;
            _isOpen = false;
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

        // ── Xử Lý Nhập Số ────────────────────────────────────────────────────────

        private void OnDigitClicked(string digit)
        {
            if (_activeBoard != null && !_activeBoard.IsPowered)
            {
                SetFeedback("BÀN PHÍM CHƯA CÓ ĐIỆN! CẦN NỐI DÂY Ở HỘP E-BOX.", errorColor);
                return;
            }

            if (_isProcessingResult || _currentInput.Length >= 4) return;

            PlaySound(sfxButtonClick);
            _currentInput += digit;
            UpdateDisplay();
        }

        private void OnSubmitClicked()
        {
            if (_isProcessingResult) return;

            if (_currentInput.Length < 4)
            {
                SetFeedback("VUI LÒNG NHẬP ĐỦ 4 CHỮ SỐ RỒI BẤM ENTER!", errorColor);
                return;
            }

            CheckPassword();
        }

        private void OnBackspaceClicked()
        {
            if (_isProcessingResult || _currentInput.Length == 0) return;

            PlaySound(sfxButtonClick);
            _currentInput = _currentInput.Substring(0, _currentInput.Length - 1);
            UpdateDisplay();
        }

        private void OnClearClicked()
        {
            if (_isProcessingResult) return;

            PlaySound(sfxButtonClick);
            _currentInput = "";
            UpdateDisplay();
            SetFeedback("ĐÃ XÓA MẬT KHẨU. HÃY NHẬP LẠI VÀ BẤM ENTER.", normalColor);
        }

        private void UpdateDisplay()
        {
            if (inputDigitTexts == null) return;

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

        private void CheckPassword()
        {
            if (_activeBoard == null) return;

            if (!_activeBoard.IsPowered)
            {
                SetFeedback("BÀN PHÍM CHƯA CÓ ĐIỆN! CẦN NỐI DÂY Ở HỘP E-BOX.", errorColor);
                return;
            }

            _isProcessingResult = true;
            SetFeedback("ĐANG XÁC THỰC MẬT KHẨU...", normalColor);

            // Gửi kiểm tra qua Host-authoritative
            _activeBoard.SubmitPassword(_currentInput);
        }

        private IEnumerator CorrectPasswordRoutine()
        {
            _isProcessingResult = true;
            PlaySound(sfxCorrect);
            SetFeedback("MẬT KHẨU CHÍNH XÁC! ĐÃ MỞ CỬA KHO MẬT...", successColor);

            if (_activeBoard != null && !_activeBoard.IsUnlocked)
            {
                _activeBoard.UnlockDoor();
            }

            yield return new WaitForSecondsRealtime(1.5f);

            Close();
        }

        private IEnumerator WrongPasswordRoutine(int wrongCount, float lockoutDuration)
        {
            _isProcessingResult = true;
            PlaySound(sfxWrong);

            if (lockoutDuration > 0f)
            {
                SetFeedback("SAI 3 LẦN! ĐÈN MORSE ĐÃ ĐỔI MÃ MỚI VÀ KHÓA 15 GIÂY!", errorColor);
            }
            else
            {
                SetFeedback($"SAI MẬT KHẨU (LẦN {wrongCount}/3)! VUI LÒNG NHẬP LẠI.", errorColor);
            }

            yield return new WaitForSecondsRealtime(1.0f);

            // Xóa sạch ô nhập để người chơi bấm lại
            _currentInput = "";
            UpdateDisplay();

            if (lockoutDuration > 0f)
            {
                yield return StartCoroutine(LockoutCountdownRoutine(lockoutDuration));
            }
            else
            {
                _isProcessingResult = false;
                SetFeedback("HÃY XEM ĐÈN MORSE VÀ NHẬP LẠI RỒI BẤM ENTER.", normalColor);
            }
        }

        private IEnumerator LockoutCountdownRoutine(float duration)
        {
            _isProcessingResult = true;
            float remaining = duration;

            while (remaining > 0f)
            {
                if (_activeBoard != null && !_activeBoard.IsPowered)
                {
                    SetFeedback("⚠️ MẤT ĐIỆN PHÒNG! BÀN PHÍM BỊ NGẮT NGUỒN.", errorColor);
                    yield return null;
                    continue;
                }

                if (_activeBoard != null && _activeBoard.RemainingLockoutTime > 0f)
                {
                    remaining = _activeBoard.RemainingLockoutTime;
                }
                else
                {
                    remaining -= Time.unscaledDeltaTime;
                }

                SetFeedback($"BÀN PHÍM BỊ KHÓA: {Mathf.CeilToInt(remaining)}s (MÃ MORSE MỚI ĐÃ ĐƯỢC PHÁT)", errorColor);
                yield return null;
            }

            _isProcessingResult = false;
            SetFeedback("BÀN PHÍM ĐÃ MỞ KHÓA! HÃY HỎI DCA MÃ MORSE MỚI.", normalColor);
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
        }
    }
}
