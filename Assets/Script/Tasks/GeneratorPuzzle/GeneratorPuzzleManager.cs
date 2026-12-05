using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using OUTBREAK.Game;
using Outbreak.Game;
using Outbreak.UI;
using Outbreak.Game.Workflow;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    public enum PuzzleStage
    {
        None,
        Routing,
        Voltage,
        Frequency,
        Completed
    }

    public class GeneratorPuzzleManager : MonoBehaviour, ITaskMinigame
    {
        public static GeneratorPuzzleManager Instance { get; private set; }

        public static bool IsPuzzleActive => Instance != null && Instance.IsActive;
        public bool IsActive => currentStage != PuzzleStage.None && currentStage != PuzzleStage.Completed && _isUIOpen;
        public bool IsOpen => _isUIOpen;
        public string MinigameId => "GeneratorPuzzle";
        private System.Action<MinigameResult> _minigameResultCallback;

        [Header("Puzzle Settings")]
        public PuzzleStage currentStage = PuzzleStage.None;

        [Header("Danger & Security Settings")]
        [Tooltip("Bán kính phát hiện Infected áp sát để tự động văng ra ngoài (mét)")]
        public float infectedDangerRadius = 7.0f;

        [Tooltip("Tự động thoát khẩn cấp khi Infected tới gần")]
        public bool autoExitWhenInfectedNear = true;

        [Tooltip("Tự động khóa xoay camera 3D và di chuyển trong khi giải minigame")]
        public bool lockCameraAndMovement = true;

        [Header("Audio")]
        public AudioSource audioSource;
        public AudioClip dangerAbortSound;

        [Header("Events")]
        public UnityEvent OnPuzzleStarted;
        public UnityEvent<PuzzleStage> OnStageChanged;
        public UnityEvent OnPuzzleCompleted;
        public UnityEvent OnPuzzleFailed;
        public UnityEvent OnPuzzleClosed;
        public UnityEvent<string> OnEmergencyAborted;

        public PlayerController ActivePlayer { get; private set; }
        public GeneratorPuzzleInteractable CurrentTargetGenerator { get; private set; }

        private bool _isUIOpen = false;
        private float _openGraceTimer = 0f;
        private float _infectedScanTimer = 0f;
        private const float INFECTED_SCAN_INTERVAL = 0.15f; // Quét mỗi 0.15s để tối ưu CPU

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this)
            {
                Destroy(this);
                return;
            }

            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        private void OnDisable()
        {
            EscapeInputCoordinator.UnregisterBlocker(this);
        }

        private void OnDestroy()
        {
            if (_isUIOpen)
            {
                ClosePuzzle(false);
            }
            EscapeInputCoordinator.UnregisterBlocker(this);
            PlayerInputLockScope.ForceUnlockPlayer(ActivePlayer);
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!IsActive) return;

            // 1. Nhận phím ESC để người chơi chủ động đóng bảng điều khiển
            CheckEscapeInput();

            // 2. Tự động kiểm tra an toàn (Infected áp sát hoặc Survivor bị tấn công)
            if (autoExitWhenInfectedNear)
            {
                CheckDangerAndThreats();
            }
        }

        private void CheckEscapeInput()
        {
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
                Debug.Log("[GeneratorPuzzle] Người chơi nhấn ESC để đóng bảng điều khiển.");
                ClosePuzzle(false, "Player closed panel with ESC");
            }
        }

        private void CheckDangerAndThreats()
        {
            if (ActivePlayer == null) return;

            // Trong 1.0s đầu vừa mở bảng điều khiển, bỏ qua kiểm tra áp sát để tránh văng đột ngột
            if (_openGraceTimer > 0f)
            {
                _openGraceTimer -= Time.deltaTime;
                return;
            }

            // Kiểm tra xem Survivor có bị hạ gục / nhận sát thương nghiêm trọng không
            var playerState = ActivePlayer.GetComponent<PlayerState>();
            if (playerState != null && playerState.IsIncapacitated)
            {
                Debug.LogWarning("[GeneratorPuzzle] Người chơi bị hạ gục! Tự động thoát bảng điều khiển.");
                ClosePuzzle(true, "Player attacked / incapacitated");
                return;
            }

            // Nếu người chơi đang là Infected (chế độ test hoặc Infected tương tác), không kích hoạt cảnh báo nguy hiểm
            if (playerState != null && playerState.IsInfected)
            {
                return;
            }

            // Quét định kỳ tìm Infected áp sát
            _infectedScanTimer += Time.deltaTime;
            if (_infectedScanTimer < INFECTED_SCAN_INTERVAL) return;
            _infectedScanTimer = 0f;

            Vector3 playerPos = ActivePlayer.transform.position;

#if UNITY_2023_1_OR_NEWER
            var allPlayers = Object.FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
#else
            var allPlayers = Object.FindObjectsOfType<PlayerState>();
#endif
            foreach (var ps in allPlayers)
            {
                if (ps == null || !ps.IsInfected || ps.IsIncapacitated) continue;
                if (ps.gameObject == ActivePlayer.gameObject) continue;

                float dist = Vector3.Distance(ps.transform.position, playerPos);
                if (dist <= infectedDangerRadius)
                {
                    Debug.LogWarning($"<color=red><b>[GeneratorPuzzle] NGUY HIỂM!</b></color> Phát hiện Infected ({ps.name}) ở cự ly {dist:F1}m! Tự động thoát khẩn cấp!");
                    ClosePuzzle(true, $"Infected approaching ({dist:F1}m)");
                    break;
                }
            }
        }

        public void StartPuzzle(PlayerController player = null, GeneratorPuzzleInteractable targetGenerator = null)
        {
            CancelInvoke(nameof(AutoCloseOnComplete));

            ActivePlayer = player;
            CurrentTargetGenerator = targetGenerator;
            if (ActivePlayer == null)
            {
#if UNITY_2023_1_OR_NEWER
                var allPCs = Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
#else
                var allPCs = Object.FindObjectsOfType<PlayerController>();
#endif
                foreach (var pc in allPCs)
                {
                    if (pc != null && (pc.HasInputAuthority || allPCs.Length == 1))
                    {
                        ActivePlayer = pc;
                        break;
                    }
                }
            }

            if (CurrentTargetGenerator == null && ActivePlayer != null)
            {
                CurrentTargetGenerator = FindNearestGenerator(ActivePlayer.transform.position);
            }

            _isUIOpen = true;
            EscapeInputCoordinator.RegisterBlocker(this);
            ActivePlayer?.GetComponent<OUTBREAK.Game.PlayerState>()?.SetRepairingMachine(true);
            _openGraceTimer = 1.0f; // Bỏ qua quét nguy hiểm trong 1.0 giây đầu

            // Ẩn ngay lập tức HUD nhắc tương tác [E] và viền highlight
            Outbreak.Interaction.InteractionUI.Instance?.Hide();
            OutlineHighlighter.Instance?.ClearOutline();

            // Khóa camera và interaction detector của người chơi
            SetPlayerControlsLocked(true);

            // Tiếp tục từ vòng đã lưu của máy này (nếu có), không làm mất tiến trình
            if (CurrentTargetGenerator != null && CurrentTargetGenerator.SavedStage != PuzzleStage.None && CurrentTargetGenerator.SavedStage != PuzzleStage.Completed)
            {
                currentStage = CurrentTargetGenerator.SavedStage;
            }
            else
            {
                currentStage = PuzzleStage.Routing;
            }

            // Gọi TRỰC TIẾP OpenUI trên GeneratorPuzzleUI (tìm cả object đang inactive)
            var ui = GeneratorPuzzleUI.Instance;
            if (ui == null)
            {
#if UNITY_2023_1_OR_NEWER
                ui = UnityEngine.Object.FindFirstObjectByType<GeneratorPuzzleUI>(FindObjectsInactive.Include);
#else
                ui = UnityEngine.Object.FindObjectOfType<GeneratorPuzzleUI>(true);
#endif
            }
            if (ui != null)
            {
                ui.OpenUI(currentStage);
            }

            OnPuzzleStarted?.Invoke();
            OnStageChanged?.Invoke(currentStage);
            Debug.Log($"[GeneratorPuzzle] Mở bảng điều khiển Máy Phát Điện (Vòng {currentStage}).");
        }

        public void StartMinigame(PlayerController player, object contextData, System.Action<MinigameResult> onFinished)
        {
            _minigameResultCallback = onFinished;
            GeneratorPuzzleInteractable targetGen = contextData as GeneratorPuzzleInteractable;
            StartPuzzle(player, targetGen);
        }

        public void AbortMinigame(string reason = "", bool playAlarmSound = false)
        {
            if (!_isUIOpen) return;
            var cb = _minigameResultCallback;
            _minigameResultCallback = null;
            cb?.Invoke(MinigameResult.AbortedThreat);
            ClosePuzzle(playAlarmSound, reason);
        }

        public void ClosePuzzle(bool forceAbort = false, string reason = "")
        {
            CancelInvoke(nameof(AutoCloseOnComplete));

            if (!_isUIOpen && currentStage == PuzzleStage.None) return;
            ActivePlayer?.GetComponent<OUTBREAK.Game.PlayerState>()?.SetRepairingMachine(false);
            _isUIOpen = false;
            EscapeInputCoordinator.UnregisterBlocker(this);

            // Mở lại camera và interaction detector an toàn
            SetPlayerControlsLocked(false);
            PlayerInputLockScope.ForceUnlockPlayer(ActivePlayer);

            // Đóng tất cả Panel UI
            var ui = GeneratorPuzzleUI.Instance;
            if (ui == null)
            {
#if UNITY_2023_1_OR_NEWER
                ui = Object.FindFirstObjectByType<GeneratorPuzzleUI>(FindObjectsInactive.Include);
#else
                ui = Object.FindObjectOfType<GeneratorPuzzleUI>(true);
#endif
            }
            if (ui != null)
            {
                ui.HideUI();
            }

            OnPuzzleClosed?.Invoke();

            if (forceAbort)
            {
                OnEmergencyAborted?.Invoke(reason);

                // Phát âm thanh báo động
                if (audioSource != null && dangerAbortSound != null)
                {
                    audioSource.PlayOneShot(dangerAbortSound);
                }

                // Hiện thông báo cảnh báo đỏ trên màn hình
                ItemToastNotificationUI.ShowNotification("⚠️ WARNING: INFECTED DETECTED NEARBY! EMERGENCY EXIT!", Color.red);
            }

            if (currentStage != PuzzleStage.Completed)
            {
                var cb = _minigameResultCallback;
                _minigameResultCallback = null;
                cb?.Invoke(forceAbort ? MinigameResult.AbortedThreat : MinigameResult.Cancelled);
            }

            ActivePlayer = null;
            CurrentTargetGenerator = null;
            currentStage = PuzzleStage.None;
        }

        private void SetPlayerControlsLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;

            if (lockCameraAndMovement && ActivePlayer != null)
            {
                // Khóa / mở xoay Camera 3D
                var cam = ActivePlayer.GetComponent<PlayerCamera>();
                if (cam != null) cam.enabled = !locked;

                // Khóa / mở detector tương tác khác
                var detector = ActivePlayer.GetComponent<PlayerInteractionDetector>();
                if (detector != null) detector.enabled = !locked;
            }

            if (!locked)
            {
                PlayerInputLockScope.ForceUnlockPlayer(ActivePlayer);
            }
        }

        public void CompleteCurrentStage()
        {
            if (currentStage == PuzzleStage.Routing)
            {
                currentStage = PuzzleStage.Voltage;
                CurrentTargetGenerator?.SetStage(PuzzleStage.Voltage);
                Debug.Log("[GeneratorPuzzle] Hoàn thành Vòng 1! Chuyển sang Vòng 2: Cân bằng Điện áp.");
            }
            else if (currentStage == PuzzleStage.Voltage)
            {
                currentStage = PuzzleStage.Frequency;
                CurrentTargetGenerator?.SetStage(PuzzleStage.Frequency);
                Debug.Log("[GeneratorPuzzle] Hoàn thành Vòng 2! Chuyển sang Vòng 3: Khớp Tần số.");
            }
            else if (currentStage == PuzzleStage.Frequency)
            {
                currentStage = PuzzleStage.Completed;
                CurrentTargetGenerator?.SetStage(PuzzleStage.Completed);
                Debug.Log("<color=green><b>[GeneratorPuzzle]</b> HOÀN THÀNH TOÀN BỘ MINIGAME MÁY PHÁT ĐIỆN!</color>");
                OnPuzzleCompleted?.Invoke();

                var cb = _minigameResultCallback;
                _minigameResultCallback = null;
                cb?.Invoke(MinigameResult.Success);

                // Báo cáo hoàn thành DUY NHẤT cho máy phát đang được tương tác
                if (CurrentTargetGenerator != null)
                {
                    CurrentTargetGenerator.SetRepaired(true);
                    Debug.Log($"<color=#00FFA3>[GeneratorPuzzle] Đã hoàn thành máy phát: {CurrentTargetGenerator.gameObject.name}!</color>");
                }
                else
                {
                    var nearest = FindNearestGenerator(ActivePlayer != null ? ActivePlayer.transform.position : transform.position);
                    if (nearest != null)
                    {
                        nearest.SetRepaired(true);
                        Debug.Log($"<color=#00FFA3>[GeneratorPuzzle] Đã hoàn thành máy phát gần nhất: {nearest.gameObject.name}!</color>");
                    }
                }

                // Đóng bảng và mở lại điều khiển sau 2 giây
                CancelInvoke(nameof(AutoCloseOnComplete));
                Invoke(nameof(AutoCloseOnComplete), 2.0f);
                return;
            }

            var ui = GeneratorPuzzleUI.Instance;
            if (ui != null)
            {
                ui.UpdateUI(currentStage);
            }

            OnStageChanged?.Invoke(currentStage);
        }

        private void AutoCloseOnComplete()
        {
            ClosePuzzle(false, "Minigame completed");
        }

        public void FailPuzzle()
        {
            Debug.LogWarning("[GeneratorPuzzle] Giải sai! Máy phát chập điện.");
            currentStage = PuzzleStage.None;
            OnPuzzleFailed?.Invoke();
            ClosePuzzle(false, "Failed");
        }

        private GeneratorPuzzleInteractable FindNearestGenerator(Vector3 pos)
        {
#if UNITY_2023_1_OR_NEWER
            var allGenerators = Object.FindObjectsByType<GeneratorPuzzleInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
            var allGenerators = Object.FindObjectsOfType<GeneratorPuzzleInteractable>(true);
#endif
            GeneratorPuzzleInteractable nearest = null;
            float minDist = float.MaxValue;
            foreach (var gen in allGenerators)
            {
                if (gen != null && !gen.IsRepaired)
                {
                    float dist = Vector3.Distance(pos, gen.transform.position);
                    if (dist < minDist)
                    {
                        minDist = dist;
                        nearest = gen;
                    }
                }
            }
            return nearest;
        }
    }
}
