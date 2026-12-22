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
    public readonly struct KeypadMathProblem
    {
        public string QuestionText { get; }
        public int Answer { get; }

        public KeypadMathProblem(string questionText, int answer)
        {
            QuestionText = questionText;
            Answer = answer;
        }
    }

    public enum KeypadAnswerResult
    {
        CorrectNextRound,
        CorrectCompleted,
        WrongRetry,
        WrongLockedOut
    }

    public class KeypadMathChallenge
    {
        private const int RequiredRounds = 3;
        private const int MaxWrongAttemptsBeforeLockout = 3;
        private const float PenaltyLockoutDuration = 10f;

        private int _currentRound = 1;
        private int _wrongAttempts = 0;
        private float _lockoutTimer = 0f;
        private int _lastDisplayedLockoutSeconds = -1;
        private KeypadMathProblem _currentProblem;

        private bool _isInitialized = false;

        public int CurrentRound => _currentRound;
        public int TotalRounds => RequiredRounds;
        public int WrongAttempts => _wrongAttempts;
        public float RemainingLockoutTime => _lockoutTimer;
        public int RemainingLockoutSeconds => Mathf.CeilToInt(_lockoutTimer);
        public bool IsLockedOut => _lockoutTimer > 0f;
        public string CurrentQuestion => _currentProblem.QuestionText ?? "";
        public int ExpectedAnswer => _currentProblem.Answer;

        public void EnsureInitialized()
        {
            if (!_isInitialized)
            {
                Reset();
            }
        }

        public void Reset()
        {
            _currentRound = 1;
            _wrongAttempts = 0;
            _lockoutTimer = 0f;
            _lastDisplayedLockoutSeconds = -1;
            _isInitialized = true;
            GenerateNewProblem();
        }

        public void GenerateNewProblem()
        {
            _isInitialized = true;
            _currentProblem = CreateRandomProblem();
        }

        public bool TickLockout(float deltaTime, out bool secondsChanged)
        {
            secondsChanged = false;
            if (_lockoutTimer <= 0f)
            {
                return false;
            }

            _lockoutTimer -= deltaTime;
            if (_lockoutTimer <= 0f)
            {
                _lockoutTimer = 0f;
                _lastDisplayedLockoutSeconds = -1;
                return true;
            }

            int ceilSeconds = Mathf.CeilToInt(_lockoutTimer);
            if (ceilSeconds != _lastDisplayedLockoutSeconds)
            {
                _lastDisplayedLockoutSeconds = ceilSeconds;
                secondsChanged = true;
            }

            return false;
        }

        public KeypadAnswerResult EvaluateAnswer(int enteredVal)
        {
            if (enteredVal == _currentProblem.Answer)
            {
                if (_currentRound < RequiredRounds)
                {
                    _currentRound++;
                    _wrongAttempts = 0;
                    GenerateNewProblem();
                    return KeypadAnswerResult.CorrectNextRound;
                }

                return KeypadAnswerResult.CorrectCompleted;
            }

            _wrongAttempts++;
            if (_wrongAttempts >= MaxWrongAttemptsBeforeLockout)
            {
                _currentRound = 1;
                _wrongAttempts = 0;
                _lockoutTimer = PenaltyLockoutDuration;
                _lastDisplayedLockoutSeconds = Mathf.CeilToInt(_lockoutTimer);
                GenerateNewProblem();
                return KeypadAnswerResult.WrongLockedOut;
            }

            return KeypadAnswerResult.WrongRetry;
        }

        private static KeypadMathProblem CreateRandomProblem()
        {
            int operationType = Random.Range(0, 4);
            int a;
            int b;
            int answer;
            string text;

            switch (operationType)
            {
                case 0:
                    a = Random.Range(5, 50);
                    b = Random.Range(3, 40);
                    answer = a + b;
                    text = $"{a} + {b}";
                    break;

                case 1:
                    a = Random.Range(10, 60);
                    b = Random.Range(2, a);
                    answer = a - b;
                    text = $"{a} - {b}";
                    break;

                case 2:
                    a = Random.Range(2, 10);
                    b = Random.Range(2, 10);
                    answer = a * b;
                    text = $"{a} x {b}";
                    break;

                case 3:
                default:
                    b = Random.Range(2, 10);
                    answer = Random.Range(2, 10);
                    a = b * answer;
                    text = $"{a} : {b}";
                    break;
            }

            return new KeypadMathProblem(text, answer);
        }
    }

    public static class KeypadButtonScanner
    {
        private static readonly RaycastHit[] _hitBuffer = new RaycastHit[32];
        private sealed class HitDistanceComparer : System.Collections.Generic.IComparer<RaycastHit>
        {
            public static readonly HitDistanceComparer Instance = new HitDistanceComparer();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        public static string ScanHoveredButton(Transform keypadRoot, PlayerController player, float maxDistance)
        {
            if (player == null || keypadRoot == null) return null;

            Camera playerCamera = GetPlayerCamera(player);
            if (playerCamera == null) return null;

            Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            int hitCount = Physics.RaycastNonAlloc(ray, _hitBuffer, maxDistance + 2f);
            if (hitCount == 0) return null;

            if (hitCount > 1)
                System.Array.Sort(_hitBuffer, 0, hitCount, HitDistanceComparer.Instance);

            Transform playerTransform = player.transform;
            string result = null;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _hitBuffer[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (hit.transform == playerTransform || hit.transform.IsChildOf(playerTransform)) continue;

                if (hit.transform == keypadRoot || hit.transform.IsChildOf(keypadRoot))
                {
                    string hitName = hit.transform.name.ToUpper();
                    if (hitName.Contains("BTN_") || hitName.Contains("BUTTON_"))
                    {
                        string buttonId = ExtractButtonId(hitName);
                        if (!string.IsNullOrEmpty(buttonId))
                        {
                            result = buttonId;
                            break;
                        }
                    }
                }
            }

            System.Array.Clear(_hitBuffer, 0, hitCount);
            return result;
        }

        public static string ExtractButtonId(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string upper = name.ToUpper();
            if (upper.Contains("CLEAR") || upper.Contains("CLR")) return "CLEAR";
            if (upper.Contains("ENTER") || upper.Contains("ENT")) return "ENTER";
            for (char d = '0'; d <= '9'; d++)
            {
                if (upper.IndexOf(d) >= 0) return d.ToString();
            }
            return null;
        }

        public static string GetButtonDisplayName(string buttonId)
        {
            if (buttonId == "CLEAR") return "CLEAR";
            if (buttonId == "ENTER") return "ENTER";
            return buttonId;
        }

        private static Camera GetPlayerCamera(PlayerController player)
        {
            var pc = player.GetComponent<PlayerCamera>();
            if (pc != null && pc.Camera != null) return pc.Camera;
            Camera mainCam = Camera.main;
            return mainCam;
        }
    }

    public static class KeypadInputReader
    {
        public static bool IsEscapePressed()
        {
            try
            {
                if (UnityEngine.InputSystem.Keyboard.current != null &&
                    UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    return true;
                }
            }
            catch { }

            try
            {
                return Input.GetKeyDown(KeyCode.Escape);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsActionButtonPressed()
        {
            try
            {
                if (UnityEngine.InputSystem.Mouse.current != null &&
                    UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
                {
                    return true;
                }
            }
            catch { }

            try
            {
                if (UnityEngine.InputSystem.Keyboard.current != null &&
                    UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame)
                {
                    return true;
                }
            }
            catch { }

            try
            {
                if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E))
                {
                    return true;
                }
            }
            catch { }

            return false;
        }

        public static bool TryGetDigitInput(out string digit)
        {
            digit = null;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.digit0Key.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame) { digit = "0"; return true; }
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) { digit = "1"; return true; }
                if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) { digit = "2"; return true; }
                if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) { digit = "3"; return true; }
                if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) { digit = "4"; return true; }
                if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) { digit = "5"; return true; }
                if (kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame) { digit = "6"; return true; }
                if (kb.digit7Key.wasPressedThisFrame || kb.numpad7Key.wasPressedThisFrame) { digit = "7"; return true; }
                if (kb.digit8Key.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame) { digit = "8"; return true; }
                if (kb.digit9Key.wasPressedThisFrame || kb.numpad9Key.wasPressedThisFrame) { digit = "9"; return true; }
            }

            try
            {
                for (int i = 0; i <= 9; i++)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i))
                    {
                        digit = i.ToString();
                        return true;
                    }
                }
            }
            catch { }

            return false;
        }

        public static bool IsEnterPressed()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                return true;
            }

            try
            {
                return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsBackspacePressed()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.backspaceKey.wasPressedThisFrame)
            {
                return true;
            }

            try
            {
                return Input.GetKeyDown(KeyCode.Backspace);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsClearPressed()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && (kb.deleteKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame))
            {
                return true;
            }

            try
            {
                return Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.C);
            }
            catch
            {
                return false;
            }
        }
    }

    public class DoorPasswordBoard : MonoBehaviour, IInteractable, ILocalClientInteractable
    {
        [Header("Target Door References")]
        [SerializeField] private List<BioAutoDoorController> targetDoors = new List<BioAutoDoorController>();
        [SerializeField] private BioAutoDoorController targetDoorController;
        [SerializeField] private Animator targetDoorAnimator;

        [Header("Power / E-Box Requirements (Tùy chọn)")]
        [SerializeField] private List<EBoxInteraction> requiredEBoxes = new List<EBoxInteraction>();

        [Header("Interaction Settings")]
        [SerializeField] private string interactionPrompt = "Enter Door Password";
        [SerializeField] private float maxInteractDistance = 3.0f;
        [SerializeField] private NetworkSessionMutex sessionMutex;

        [Header("Audio (Tùy chọn)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip sfxSuccess;
        [SerializeField] private AudioClip sfxWrong;
        [SerializeField] private AudioClip sfxButtonClick;

        [Header("Screen Display (World Space Canvas View)")]
        [SerializeField] private KeypadScreenView screenView;

        [Header("Legacy 3D Screen Display (Optional Fallback)")]
        [SerializeField] private TextMesh screenTextMesh;
        [SerializeField] private TextMeshPro screenTMP;

        private bool _isUnlocked = false;
        private bool _isPowered = false;
        private bool _isExecutingUnlockDoors = false;
        private bool _lastRenderedPoweredState = false;
        private bool _lastRenderedUnlockedState = false;

        private KeypadMathChallenge _mathChallenge;
        private KeypadMathChallenge MathChallenge => _mathChallenge ??= new KeypadMathChallenge();
        private string _currentInput = "";
        private bool _isInteracting = false;
        private int _openedFrame = -1;
        private PlayerController _activePlayer;
        private Fusion.PlayerRef _activeSessionPlayer = Fusion.PlayerRef.None;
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
                if (!_zoneSearched)
                {
                    _cachedZone = GetComponentInParent<RoomPowerZone>();
                    if (_cachedZone == null && RoomPowerZone.AllRooms != null)
                        _cachedZone = FindMatchingZone(RoomPowerZone.AllRooms);
                    if (_cachedZone == null)
                        _cachedZone = FindMatchingZone(FindObjectsByType<RoomPowerZone>(FindObjectsSortMode.None));
                    _zoneSearched = true;
                }
                return _cachedZone;
            }
        }

        private RoomPowerZone FindMatchingZone(IList<RoomPowerZone> zones)
        {
            if (zones == null) return null;
            for (int i = 0; i < zones.Count; i++)
            {
                var z = zones[i];
                if (z == null) continue;
                if (z.PasswordBoard == this) return z;
                if (targetDoorController != null && z.RoomDoors != null && z.RoomDoors.Contains(targetDoorController)) return z;
                if (targetDoorController != null && z.RoomDoor == targetDoorController) return z;
            }
            return null;
        }

        public BioAutoDoorController TargetDoorController => targetDoorController;
        public List<BioAutoDoorController> TargetDoors => targetDoors;
        public List<EBoxInteraction> RequiredEBoxes => requiredEBoxes;
        public bool IsUnlocked => _isUnlocked || (targetDoorController != null && targetDoorController.IsPasswordUnlocked);
        public float MaxInteractDistance => maxInteractDistance;

        public bool IsLockedOut => MathChallenge.IsLockedOut || (targetDoorController != null && targetDoorController.IsLockedOut);
        public float RemainingLockoutTime => MathChallenge.IsLockedOut ? MathChallenge.RemainingLockoutTime : (targetDoorController != null ? targetDoorController.RemainingLockoutTime : 0f);
        public int WrongAttempts => MathChallenge.WrongAttempts;

        public bool IsPowered
        {
            get
            {
                if (PowerGridManager.Instance != null)
                {
                    if (!PowerGridManager.Instance.IsMainPowerOnline) return false;
                    if (Zone != null && Zone.RequiresSecondaryRegulator && !PowerGridManager.Instance.IsSecondaryRegulatorOnline)
                        return false;
                }

                if (Zone != null)
                {
                    return Zone.IsRoomPowered;
                }

                if (targetDoorController != null)
                {
                    return targetDoorController.IsPowered;
                }

                if (requiredEBoxes != null && requiredEBoxes.Count > 0)
                {
                    for (int i = 0; i < requiredEBoxes.Count; i++)
                    {
                        var eb = requiredEBoxes[i];
                        if (eb == null) continue;
                        var ebTask = eb.GetComponent<GameTaskObject>();
                        if (eb.IsFixed || (ebTask != null && ebTask.IsCompleted))
                            return true;
                    }
                    return false;
                }

                return _isPowered;
            }
        }

        public void SetPowered(bool powered)
        {
            bool wasPowered = _isPowered;
            _isPowered = powered;
            if (!powered)
            {
                if (_isInteracting)
                {
                    StopDirectKeypadInput();
                }
            }
            else
            {
                if (_isUnlocked && !wasPowered)
                {
                    ExecuteUnlockDoors();
                }
            }
            _lastRenderedPoweredState = IsPowered;
            UpdateScreenDisplay();
        }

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
                        return "Keypad has no power (Reconnect E-Box wires in this room)";
                    return "Keypad has no power (Check main power generator)";
                }
                return "Keypad has no power (Repair transformer / regulator)";
            }
            if (IsUnlocked) return "Door Unlocked [OK]";

            if (IsLockedOut)
            {
                return $"[Keypad locked {RemainingLockoutTime:F0}s] Please wait...";
            }

            if (!_isInteracting)
            {
                if (sessionMutex != null && sessionMutex.IsOccupiedByOther(ResolvePlayerRef(player)))
                    return NetworkSessionMutex.BusyPromptText;
                return "[E] " + interactionPrompt;
            }

            if (!string.IsNullOrEmpty(_hoveredButton))
            {
                return $"[Left Click / E] Press: [ {KeypadButtonScanner.GetButtonDisplayName(_hoveredButton)} ] | [ESC] Exit";
            }

            MathChallenge.EnsureInitialized();
            string ans = string.IsNullOrEmpty(_currentInput) ? "_" : _currentInput;
            if (!string.IsNullOrEmpty(_statusFeedback))
                return $"[{_statusFeedback}] Round {MathChallenge.CurrentRound}/3: {MathChallenge.CurrentQuestion} = [{ans}] | [ESC] Exit";
            return $"[Entering] Round {MathChallenge.CurrentRound}/3: {MathChallenge.CurrentQuestion} = [{ans}] | [ESC] Exit";
        }

        public bool CanInteract(PlayerController player)
        {
            if (player == null) return false;
            if (!IsPowered) return false;
            if (IsUnlocked) return false;
            if (!IsDoorCurrentlyClosed) return false;

            if (!_isInteracting && sessionMutex != null && sessionMutex.IsOccupiedByOther(ResolvePlayerRef(player)))
                return false;

            var state = player.GetComponent<PlayerState>();
            if (state != null)
            {
                if (state.IsInfected) return false;
                if (state.IsNetworkReady && !state.IsSurvivor && !state.IsDCA) return false;
            }

            Vector3 diff = transform.position - player.transform.position;
            diff.y = Mathf.Max(0f, Mathf.Abs(diff.y) - 1.5f);
            if (diff.magnitude > maxInteractDistance) return false;

            return true;
        }

        public void OnInteract(PlayerController player)
        {
            if (!CanInteract(player)) return;
            if (_isInteracting && _activePlayer == player) return;

            if (sessionMutex != null)
            {
                Fusion.PlayerRef localRef = ResolvePlayerRef(player);
                sessionMutex.RequestAcquire(localRef, granted =>
                {
                    if (!granted)
                    {
                        Outbreak.UI.ItemToastNotificationUI.ShowNotification(NetworkSessionMutex.BusyPromptText);
                        return;
                    }
                    if (!this || !CanInteract(player))
                    {
                        sessionMutex.Release(localRef);
                        return;
                    }
                    _activeSessionPlayer = localRef;
                    StartDirectKeypadInput(player);
                });
                return;
            }

            StartDirectKeypadInput(player);
        }

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }

        public void SetTargetDoor(BioAutoDoorController door)
        {
            targetDoorController = door;
        }

        public void StartDirectKeypadInput(PlayerController player)
        {
            if (!CanInteract(player)) return;
            if (_isInteracting && _activePlayer == player) return;

            _activePlayer = player;
            _isInteracting = true;
            _openedFrame = Time.frameCount;
            _currentInput = "";
            _statusFeedback = "";
            _hoveredButton = null;

            MathChallenge.EnsureInitialized();

            UpdateScreenDisplay();
        }

        public void StopDirectKeypadInput()
        {
            if (!_isInteracting) return;
            _isInteracting = false;
            _statusFeedback = "";
            _currentInput = "";
            _hoveredButton = null;

            if (_activePlayer != null)
            {
                PlayerInputLockScope.ForceUnlockPlayer(_activePlayer);
            }
            _activePlayer = null;
            ReleaseSessionMutex();
            UpdateScreenDisplay();
        }

        private void HandleLocalSessionLost()
        {
            _activeSessionPlayer = Fusion.PlayerRef.None;
            if (_isInteracting)
            {
                StopDirectKeypadInput();
            }
        }

        private void ReleaseSessionMutex()
        {
            if (sessionMutex != null && _activeSessionPlayer != Fusion.PlayerRef.None)
            {
                Fusion.PlayerRef holder = _activeSessionPlayer;
                _activeSessionPlayer = Fusion.PlayerRef.None;
                sessionMutex.Release(holder);
            }
        }

        private static Fusion.PlayerRef ResolvePlayerRef(PlayerController player)
        {
            if (player == null) return Fusion.PlayerRef.None;
            if (player.Object != null && player.Object.IsValid && player.Object.InputAuthority != Fusion.PlayerRef.None)
                return player.Object.InputAuthority;
            if (player.Runner != null)
                return player.Runner.LocalPlayer;
            return Fusion.PlayerRef.None;
        }

        private void EnsureScreenView()
        {
            if (screenView == null)
            {
                screenView = GetComponentInChildren<KeypadScreenView>(true);
            }

            if (screenView != null)
            {
                screenView.Initialize(screenTextMesh, screenTMP);
            }
        }

        public void UpdateScreenDisplay()
        {
            EnsureScreenView();
            if (screenView == null) return;

            if (!IsPowered)
            {
                screenView.ShowUnpowered();
            }
            else if (IsUnlocked)
            {
                screenView.ShowUnlocked();
            }
            else if (MathChallenge.IsLockedOut)
            {
                screenView.ShowLockout(MathChallenge.RemainingLockoutSeconds);
            }
            else if (!_isInteracting)
            {
                screenView.ShowIdle();
            }
            else
            {
                MathChallenge.EnsureInitialized();
                string inputDisplay = string.IsNullOrEmpty(_currentInput) ? "____" : _currentInput;
                screenView.ShowActiveRound(
                    MathChallenge.CurrentRound,
                    MathChallenge.TotalRounds,
                    MathChallenge.CurrentQuestion,
                    inputDisplay,
                    _statusFeedback
                );
            }
        }

        private void ExecuteButtonAction(string btnId)
        {
            if (string.IsNullOrEmpty(btnId)) return;

            if (btnId == "CLEAR")
            {
                _currentInput = "";
                _statusFeedback = "";
                PlayAudio(sfxButtonClick);
                UpdateScreenDisplay();
                return;
            }

            if (btnId == "ENTER")
            {
                SubmitMathAnswer();
                return;
            }

            AddDigit(btnId);
            PlayAudio(sfxButtonClick);
        }

        private void Update()
        {
            bool currentPowered = IsPowered;
            bool currentUnlocked = IsUnlocked;
            if (currentPowered != _lastRenderedPoweredState || currentUnlocked != _lastRenderedUnlockedState)
            {
                _lastRenderedPoweredState = currentPowered;
                _lastRenderedUnlockedState = currentUnlocked;
                UpdateScreenDisplay();
            }

            if (MathChallenge.IsLockedOut)
            {
                bool unlockedNow = MathChallenge.TickLockout(Time.deltaTime, out bool secondsChanged);
                if (unlockedNow)
                {
                    _statusFeedback = "Keypad unlocked! Enter answer:";
                    UpdateScreenDisplay();
                }
                else if (secondsChanged)
                {
                    UpdateScreenDisplay();
                }
            }

            if (!_isInteracting) return;

            if (!IsPowered)
            {
                StopDirectKeypadInput();
                return;
            }

            _dangerScanTimer += Time.deltaTime;
            if (_dangerScanTimer >= 0.2f)
            {
                _dangerScanTimer = 0f;
                if (ShouldAbortActiveInteraction())
                {
                    StopDirectKeypadInput();
                    return;
                }
            }

            if (KeypadInputReader.IsEscapePressed())
            {
                StopDirectKeypadInput();
                return;
            }

            if (MathChallenge.IsLockedOut) return;

            _hoveredButton = KeypadButtonScanner.ScanHoveredButton(transform, _activePlayer, maxInteractDistance);

            if (Time.frameCount == _openedFrame) return;

            if (KeypadInputReader.IsActionButtonPressed() && !string.IsNullOrEmpty(_hoveredButton))
            {
                ExecuteButtonAction(_hoveredButton);
                return;
            }

            HandleKeypadInput();
        }

        private bool ShouldAbortActiveInteraction()
        {
            if (_activePlayer == null) return true;

            var pState = _activePlayer.GetComponent<PlayerState>();
            if (pState != null && pState.IsIncapacitated)
            {
                return true;
            }

            Vector3 diff = transform.position - _activePlayer.transform.position;
            diff.y = Mathf.Max(0f, Mathf.Abs(diff.y) - 1.5f);
            if (diff.magnitude > maxInteractDistance + 1.2f)
            {
                return true;
            }

            var allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            for (int i = 0; i < allPlayers.Length; i++)
            {
                var p = allPlayers[i];
                if (p == null || p == _activePlayer) continue;
                var ps = p.GetComponent<PlayerState>();
                if (ps != null && ps.IsInfected && !ps.IsIncapacitated)
                {
                    if (Vector3.Distance(_activePlayer.transform.position, p.transform.position) < 7.0f)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void HandleKeypadInput()
        {
            if (KeypadInputReader.IsEnterPressed())
            {
                SubmitMathAnswer();
                return;
            }

            if (KeypadInputReader.IsBackspacePressed())
            {
                if (_currentInput.Length > 0)
                {
                    _currentInput = _currentInput.Substring(0, _currentInput.Length - 1);
                    _statusFeedback = "";
                    UpdateScreenDisplay();
                }
                return;
            }

            if (KeypadInputReader.IsClearPressed())
            {
                _currentInput = "";
                _statusFeedback = "";
                UpdateScreenDisplay();
                return;
            }

            if (KeypadInputReader.TryGetDigitInput(out string digit))
            {
                AddDigit(digit);
            }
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
                _statusFeedback = "NO INPUT ENTERED";
                UpdateScreenDisplay();
                return;
            }

            if (!int.TryParse(_currentInput, out int enteredVal))
            {
                _currentInput = "";
                UpdateScreenDisplay();
                return;
            }

            MathChallenge.EnsureInitialized();
            KeypadAnswerResult result = MathChallenge.EvaluateAnswer(enteredVal);
            switch (result)
            {
                case KeypadAnswerResult.CorrectNextRound:
                    PlayAudio(sfxSuccess);
                    _currentInput = "";
                    _statusFeedback = $"CORRECT! ROUND {MathChallenge.CurrentRound}/3";
                    UpdateScreenDisplay();
                    break;

                case KeypadAnswerResult.CorrectCompleted:
                    PlayAudio(sfxSuccess);
                    _statusFeedback = "CORRECT! OPENING DOOR...";
                    UpdateScreenDisplay();
                    UnlockDoor();
                    StopDirectKeypadInput();
                    break;

                case KeypadAnswerResult.WrongRetry:
                    PlayAudio(sfxWrong);
                    _currentInput = "";
                    _statusFeedback = $"INCORRECT! RETRY ({MathChallenge.WrongAttempts}/3)";
                    UpdateScreenDisplay();
                    break;

                case KeypadAnswerResult.WrongLockedOut:
                    PlayAudio(sfxWrong);
                    _currentInput = "";
                    _statusFeedback = "3 WRONG ATTEMPTS! LOCKED 10s";
                    UpdateScreenDisplay();
                    break;
            }
        }

        private void PlayAudio(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        private void SubscribeEBoxEvents() => SetEBoxSubscriptions(true);
        private void UnsubscribeEBoxEvents() => SetEBoxSubscriptions(false);

        private void SetEBoxSubscriptions(bool subscribe)
        {
            if (requiredEBoxes != null)
            {
                for (int i = 0; i < requiredEBoxes.Count; i++)
                    SetEBoxSubscription(requiredEBoxes[i], subscribe);
            }

            if (Zone != null)
            {
                SetEBoxSubscription(Zone.EBox1, subscribe);
                SetEBoxSubscription(Zone.EBox2, subscribe);
                if (Zone.AdditionalEBoxes != null)
                {
                    for (int i = 0; i < Zone.AdditionalEBoxes.Count; i++)
                        SetEBoxSubscription(Zone.AdditionalEBoxes[i], subscribe);
                }
            }
        }

        private void SetEBoxSubscription(EBoxInteraction eb, bool subscribe)
        {
            if (eb == null) return;
            eb.OnEBoxFixedStateChanged -= HandleEBoxFixedStateChanged;
            if (subscribe) eb.OnEBoxFixedStateChanged += HandleEBoxFixedStateChanged;
        }

        private void OnEnable()
        {
            BioAutoDoorController.OnPasswordDoorUnlocked += HandlePasswordDoorUnlocked;
            SubscribeEBoxEvents();
            if (sessionMutex != null)
                sessionMutex.OnLocalSessionLost += HandleLocalSessionLost;
        }

        private void OnDisable()
        {
            BioAutoDoorController.OnPasswordDoorUnlocked -= HandlePasswordDoorUnlocked;
            UnsubscribeEBoxEvents();
            if (sessionMutex != null)
                sessionMutex.OnLocalSessionLost -= HandleLocalSessionLost;
            if (_isInteracting)
            {
                StopDirectKeypadInput();
            }
            ReleaseSessionMutex();
        }

        private void OnDestroy()
        {
            if (sessionMutex != null)
                sessionMutex.OnLocalSessionLost -= HandleLocalSessionLost;
            ReleaseSessionMutex();
        }

        private void HandleEBoxFixedStateChanged(EBoxInteraction ebox, bool isFixed)
        {
            _lastRenderedPoweredState = IsPowered;
            UpdateScreenDisplay();
        }

        private void HandlePasswordDoorUnlocked(BioAutoDoorController door)
        {
            bool isRelevantDoor = targetDoorController == null
                || door == targetDoorController
                || (targetDoors != null && targetDoors.Contains(door))
                || (Zone != null && Zone.RoomDoors != null && Zone.RoomDoors.Contains(door))
                || (Zone != null && Zone.RoomDoor == door);

            if (isRelevantDoor)
            {
                _isUnlocked = true;
                if (_isInteracting)
                {
                    StopDirectKeypadInput();
                }
                _lastRenderedUnlockedState = true;
                UpdateScreenDisplay();
            }
        }

        private void Awake()
        {
            if (sessionMutex == null) sessionMutex = GetComponent<NetworkSessionMutex>();
            MathChallenge.EnsureInitialized();
            FindTargetDoor();

            if (targetDoorAnimator == null)
            {
                if (targetDoorController != null)
                    targetDoorAnimator = targetDoorController.GetComponent<Animator>();
                if (targetDoorAnimator == null)
                    targetDoorAnimator = GetComponentInParent<Animator>();
                if (targetDoorAnimator == null)
                    targetDoorAnimator = GetComponentInChildren<Animator>();
            }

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
                    box.size = Vector3.one;
                    box.isTrigger = true;
                }
            }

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

            SubscribeEBoxEvents();

            if (targetDoorController != null && (targetDoors == null || !targetDoors.Contains(targetDoorController)))
            {
                if (targetDoors == null) targetDoors = new List<BioAutoDoorController>();
                targetDoors.Add(targetDoorController);
            }

            EnsureScreenView();
            _lastRenderedPoweredState = IsPowered;
            _lastRenderedUnlockedState = IsUnlocked;
            UpdateScreenDisplay();

            _taskObj = GetComponent<GameTaskObject>();
        }

        private void Start()
        {
            if (targetDoorController == null)
            {
                FindTargetDoor();
            }

            if (targetDoorController != null && !IsUnlocked)
            {
                targetDoorController.SetPasswordBoard(this);
                targetDoorController.LockDoorClosed();
            }

            SubscribeEBoxEvents();

            _lastRenderedPoweredState = IsPowered;
            _lastRenderedUnlockedState = IsUnlocked;
            UpdateScreenDisplay();
        }

        public void FindTargetDoor()
        {
            if (targetDoorController == null)
            {
                targetDoorController = GetComponentInParent<BioAutoDoorController>();
                if (targetDoorController == null)
                    targetDoorController = GetComponentInChildren<BioAutoDoorController>();
            }

            if (targetDoorController == null)
            {
                BioAutoDoorController closestDoor = null;
                float closestDist = 10f;
                var allDoors = FindObjectsByType<BioAutoDoorController>(FindObjectsSortMode.None);
                for (int i = 0; i < allDoors.Length; i++)
                {
                    var door = allDoors[i];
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

        public void UnlockDoor()
        {
            if (_isUnlocked || (targetDoorController != null && targetDoorController.IsPasswordUnlocked))
                return;

            _isUnlocked = true;
            _lastRenderedUnlockedState = true;

            if (_taskObj == null) _taskObj = GetComponent<GameTaskObject>();
            if (_taskObj != null)
            {
                _taskObj.ReportComplete();
            }

            PlayAudio(sfxSuccess);

            if (!IsPowered)
            {
                Debug.LogWarning("[DoorPasswordBoard] Mật khẩu chính xác nhưng phòng đang MẤT ĐIỆN! Trạng thái mở khóa đã lưu, cửa sẽ tự động trượt mở ngay khi có điện lại.");
                return;
            }

            ExecuteUnlockDoors();
        }

        private void ExecuteUnlockDoors()
        {
            if (_isExecutingUnlockDoors) return;

            _isExecutingUnlockDoors = true;
            try
            {
                if (targetDoors != null)
                {
                    for (int i = 0; i < targetDoors.Count; i++)
                    {
                        var door = targetDoors[i];
                        if (door != null)
                        {
                            door.ForceUnlockAndOpen();
                        }
                    }
                }

                if (targetDoorController != null && (targetDoors == null || !targetDoors.Contains(targetDoorController)))
                {
                    targetDoorController.ForceUnlockAndOpen();
                }

                if (Zone != null)
                {
                    Zone.UnlockAndOpenAllRoomDoors();
                }
                else if (targetDoorAnimator != null)
                {
                    targetDoorAnimator.enabled = true;
                    targetDoorAnimator.SetTrigger("Open");
                    targetDoorAnimator.Play("Bio_AutoDoor_Open");
                }

                Debug.Log($"[DoorPasswordBoard] ĐÃ MỞ CỬA THÀNH CÔNG: {(targetDoorController != null ? targetDoorController.name : gameObject.name)}");
            }
            finally
            {
                _isExecutingUnlockDoors = false;
            }
        }
    }
}
