using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using OUTBREAK.Game;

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
        [Tooltip("Nút xóa toàn bộ (C)")]
        [SerializeField] private Button clearButton;
        [Tooltip("Nút xóa 1 ký tự (⌫)")]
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

            if (clearButton != null)
                clearButton.onClick.AddListener(OnClearClicked);

            if (backspaceButton != null)
                backspaceButton.onClick.AddListener(OnBackspaceClicked);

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

            if (_isProcessingResult) return;

            // Hỗ trợ gõ trực tiếp số từ bàn phím (Cả phím số thường và Numpad)
            HandleKeyboardInput();
        }

        private void HandleKeyboardInput()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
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
        public void Open(PlayerController player, DoorPasswordBoard board)
        {
            if (board == null || board.IsUnlocked) return;

            _activePlayer = player;
            _activeBoard = board;
            _currentInput = "";
            _isProcessingResult = false;
            _isOpen = true;

            // Hiển thị 4 mã Morse gợi ý từ cửa
            if (morseHintTexts != null && board.MorseCodes != null)
            {
                for (int i = 0; i < morseHintTexts.Length; i++)
                {
                    if (morseHintTexts[i] != null)
                    {
                        if (i < board.MorseCodes.Length)
                            morseHintTexts[i].text = $"[ {board.MorseCodes[i]} ]";
                        else
                            morseHintTexts[i].text = "";
                    }
                }
            }

            UpdateDisplay();
            SetFeedback("", normalColor);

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

            SetPlayerInputLocked(false);

            if (rootPanel != null)
                rootPanel.SetActive(false);
            gameObject.SetActive(false);

            _activeBoard = null;
        }

        // ── Xử Lý Nhập Số ────────────────────────────────────────────────────────

        private void OnDigitClicked(string digit)
        {
            if (_isProcessingResult || _currentInput.Length >= 4) return;

            PlaySound(sfxButtonClick);
            _currentInput += digit;
            UpdateDisplay();

            // Đã nhập đủ 4 chữ số -> Kiểm tra mật khẩu
            if (_currentInput.Length == 4)
            {
                CheckPassword();
            }
        }

        private void OnBackspaceClicked()
        {
            if (_isProcessingResult || _currentInput.Length == 0) return;

            PlaySound(sfxButtonClick);
            _currentInput = _currentInput.Substring(0, _currentInput.Length - 1);
            UpdateDisplay();
            SetFeedback("", normalColor);
        }

        private void OnClearClicked()
        {
            if (_isProcessingResult) return;

            PlaySound(sfxButtonClick);
            _currentInput = "";
            UpdateDisplay();
            SetFeedback("", normalColor);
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

            if (_currentInput == _activeBoard.TargetPassword)
            {
                // ĐÚNG MẬT KHẨU
                StartCoroutine(CorrectPasswordRoutine());
            }
            else
            {
                // SAI MẬT KHẨU
                StartCoroutine(WrongPasswordRoutine());
            }
        }

        private IEnumerator CorrectPasswordRoutine()
        {
            _isProcessingResult = true;
            PlaySound(sfxCorrect);
            SetFeedback("MẬT KHẨU CHÍNH XÁC! ĐANG MỞ CỬA...", successColor);

            // Mở đúng cửa này
            if (_activeBoard != null)
            {
                _activeBoard.UnlockDoor();
            }

            yield return new WaitForSecondsRealtime(1.2f);

            Close();
        }

        private IEnumerator WrongPasswordRoutine()
        {
            _isProcessingResult = true;
            PlaySound(sfxWrong);
            SetFeedback("SAI MẬT KHẨU! VUI LÒNG NHẬP LẠI.", errorColor);

            yield return new WaitForSecondsRealtime(0.9f);

            _currentInput = "";
            UpdateDisplay();
            SetFeedback("", normalColor);
            _isProcessingResult = false;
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
