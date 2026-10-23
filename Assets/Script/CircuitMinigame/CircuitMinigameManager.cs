using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Outbreak.Game;
using OUTBREAK.Game;
using Outbreak.Interaction;
using Outbreak.UI;
using Outbreak.Game.Workflow;

namespace Outbreak.CircuitMinigame
{
    /// <summary>
    /// Quản lý vòng đời (Lifecycle) của Minigame Sửa Mạch Điều Áp Phụ:
    /// - Quản lý mở/đóng Canvas, khóa điều khiển nhân vật.
    /// - Hỗ trợ khay linh kiện tự đặt mảnh (Spider-Man Piece Inventory) bằng chuột trái/phải.
    /// - Hỗ trợ cả 2 chế độ: Chọn ngẫu nhiên 1 màn (Random) HOẶC chuỗi nhiều Stage liên tiếp.
    /// - Quét mối nguy (Danger Scan) tự động văng khẩn cấp khi Infected áp sát trong 7m.
    /// </summary>
    public class CircuitMinigameManager : MonoBehaviour, ITaskMinigame
    {
        private static CircuitMinigameManager _fallbackInstance;

        public static CircuitMinigameManager Instance
        {
            get
            {
                if (_fallbackInstance == null)
                {
#if UNITY_2023_1_OR_NEWER
                    _fallbackInstance = UnityEngine.Object.FindFirstObjectByType<CircuitMinigameManager>(FindObjectsInactive.Include);
#else
                    _fallbackInstance = UnityEngine.Object.FindObjectOfType<CircuitMinigameManager>(true);
#endif
                }
                return _fallbackInstance;
            }
            private set => _fallbackInstance = value;
        }

        public static bool IsMinigameActive => Instance != null && Instance.IsOpen;

        [Header("UI Component References")]
        public GameObject mainCanvas;
        public CircuitBoardUI boardUI;
        public CircuitVoltageGaugeUI voltageGaugeUI;
        public CircuitPieceTrayUI pieceTrayUI;
        public TextMeshProUGUI stageIndicatorText;
        public Button closeButton;
        public Button resetButton;

        [Header("Data Configuration")]
        public CircuitLevelData activeLevelData;

        [Header("Danger & Security Settings")]
        [Tooltip("Bán kính quét Infected áp sát để tự động văng khẩn cấp (mét)")]
        public float infectedDangerRadius = 7.0f;
        public bool autoExitWhenInfectedNear = true;

        [Header("Audio")]
        public AudioSource audioSource;
        public AudioClip clickSound;
        public AudioClip voltageChangeSound;
        public AudioClip successSound;
        public AudioClip overloadSound;
        public AudioClip dangerAbortSound;

        // Runtime State
        public CircuitGrid Grid { get; private set; }
        public PlayerController ActivePlayer { get; private set; }
        public bool IsOpen { get; private set; } = false;
        public bool IsCompleted { get; private set; } = false;

        private Action _onCompleteCallback;
        private float _openGraceTimer = 0f;
        private float _dangerScanTimer = 0f;
        private const float DANGER_SCAN_INTERVAL = 0.15f;
        private bool _isLockedForVictory = false;

        // Piece Placement Tracking
        private Dictionary<int, int> _remainingInventoryCounts = new Dictionary<int, int>();
        private Dictionary<int, int> _placedPieceSourceSlot = new Dictionary<int, int>();

        // Multi-Stage Tracking
        private List<CircuitLevelData> _activeStages = new List<CircuitLevelData>();
        private int _currentStageIndex = 0;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            if (closeButton != null) closeButton.onClick.AddListener(() => ClosePuzzle(false, "Bấm nút đóng [X]"));
            if (resetButton != null) resetButton.onClick.AddListener(ResetPuzzle);

            if (boardUI != null)
            {
                boardUI.OnTileClicked -= HandleTileClicked;
                boardUI.OnTileClicked += HandleTileClicked;
                boardUI.OnTileRightClicked -= HandleTileRightClicked;
                boardUI.OnTileRightClicked += HandleTileRightClicked;
            }

            if (mainCanvas != null) mainCanvas.SetActive(false);
        }

        // ── ITaskMinigame State ───────────────────────────────────────────
        public string MinigameId => "CircuitMinigame";
        private Action<MinigameResult> _minigameResultCallback;

        private void OnDestroy()
        {
            if (IsOpen)
            {
                ClosePuzzle(false);
            }
            PlayerInputLockScope.ForceUnlockPlayer(ActivePlayer);
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!IsOpen) return;

            // Đảm bảo chuột luôn tự do và hiển thị để người chơi tương tác với bảng mạch
            if (Cursor.lockState != CursorLockMode.None)
            {
                Cursor.lockState = CursorLockMode.None;
            }
            if (!Cursor.visible)
            {
                Cursor.visible = true;
            }

            // 1. Phím ESC: Người chơi chủ động đóng minigame
            CheckEscapeInput();

            // 2. Phím R: Đặt lại ban đầu
            CheckResetInput();

            // 3. Quét kiểm tra an toàn (Danger Scan)
            if (autoExitWhenInfectedNear)
            {
                CheckDangerAndThreats();
            }
        }

        private void CheckResetInput()
        {
            bool rPressed = false;
            try
            {
                if (Keyboard.current != null)
                    rPressed = Keyboard.current.rKey.wasPressedThisFrame;
            }
            catch { }

            if (!rPressed)
            {
                try { rPressed = Input.GetKeyDown(KeyCode.R); } catch { }
            }

            if (rPressed)
            {
                ResetPuzzle();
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
                ClosePuzzle(false, "Người chơi bấm phím ESC");
            }
        }

        private void CheckDangerAndThreats()
        {
            if (ActivePlayer == null) return;

            if (_openGraceTimer > 0f)
            {
                _openGraceTimer -= Time.unscaledDeltaTime;
                return;
            }

            var playerState = ActivePlayer.GetComponent<PlayerState>();
            if (playerState != null && playerState.IsIncapacitated)
            {
                ClosePuzzle(true, "Người chơi bị hạ gục");
                return;
            }

            if (playerState != null && playerState.IsInfected) return;

            _dangerScanTimer += Time.unscaledDeltaTime;
            if (_dangerScanTimer < DANGER_SCAN_INTERVAL) return;
            _dangerScanTimer = 0f;

            Vector3 playerPos = ActivePlayer.transform.position;
#if UNITY_2023_1_OR_NEWER
            var allPlayers = UnityEngine.Object.FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
#else
            var allPlayers = UnityEngine.Object.FindObjectsOfType<PlayerState>();
#endif
            foreach (var ps in allPlayers)
            {
                if (ps == null || !ps.IsInfected || ps.IsIncapacitated) continue;
                if (ps.gameObject == ActivePlayer.gameObject) continue;

                float dist = Vector3.Distance(ps.transform.position, playerPos);
                if (dist <= infectedDangerRadius)
                {
                    ClosePuzzle(true, $"Phát hiện Infected áp sát ({dist:F1}m)");
                    break;
                }
            }
        }

        /// <summary>
        /// Mở Minigame với một màn chơi đơn lẻ.
        /// </summary>
        public void StartPuzzle(PlayerController player, CircuitLevelData levelData = null, Action onComplete = null)
        {
            _activeStages.Clear();
            _currentStageIndex = 0;
            _onCompleteCallback = onComplete;

            StartStageInternal(player, levelData);
        }

        /// <summary>
        /// Mở Minigame theo chuỗi nhiều Stage liên tiếp (Stage 1 -> Stage 2 -> Stage 3).
        /// </summary>
        public void StartPuzzleStages(PlayerController player, List<CircuitLevelData> stages, Action onComplete = null)
        {
            _activeStages = (stages != null && stages.Count > 0) ? new List<CircuitLevelData>(stages) : new List<CircuitLevelData>();
            _currentStageIndex = 0;
            _onCompleteCallback = onComplete;

            if (_activeStages.Count == 0)
            {
                StartPuzzle(player, null, onComplete);
                return;
            }

            StartStageInternal(player, _activeStages[0]);
        }

        private void StartStageInternal(PlayerController player, CircuitLevelData levelData)
        {
            ActivePlayer = player;
            IsCompleted = false;
            _isLockedForVictory = false;
            _openGraceTimer = 1.0f; // Bỏ qua quét quái trong 1 giây đầu

            if (levelData != null) activeLevelData = levelData;

            // Khởi tạo Grid từ LevelData hoặc sinh preset mặc định nếu chưa gán
            if (activeLevelData == null)
            {
                activeLevelData = ScriptableObject.CreateInstance<CircuitLevelData>();
                activeLevelData.SetupDefaultSecondaryRegulatorPreset();
            }

            Grid = new CircuitGrid(activeLevelData.rows, activeLevelData.cols);
            activeLevelData.PopulateGrid(Grid);

            // Cấu hình kho linh kiện tự đặt mảnh (Piece Inventory)
            _placedPieceSourceSlot.Clear();
            _remainingInventoryCounts.Clear();
            if (activeLevelData.pieceInventory != null)
            {
                for (int i = 0; i < activeLevelData.pieceInventory.Count; i++)
                {
                    _remainingInventoryCounts[i] = activeLevelData.pieceInventory[i].count;
                }
            }

            if (pieceTrayUI != null)
            {
                pieceTrayUI.SetupTray(activeLevelData.pieceInventory, _remainingInventoryCounts);
            }

            // Cấu hình UI Board
            if (boardUI != null)
            {
                boardUI.ConfigureGridLayout(activeLevelData.rows, activeLevelData.cols);
                boardUI.EnsureCellViews();
            }

            if (voltageGaugeUI != null)
            {
                voltageGaugeUI.SetTargetVoltage(activeLevelData.targetVoltage, activeLevelData.maxSafeVoltage);
            }

            // Cập nhật huy hiệu hiển thị số vòng (Round / Stage)
            if (stageIndicatorText != null)
            {
                if (_activeStages != null && _activeStages.Count > 1)
                {
                    stageIndicatorText.gameObject.SetActive(true);
                    stageIndicatorText.text = $"◆ VÒNG {_currentStageIndex + 1} / {_activeStages.Count} ◆";
                }
                else
                {
                    stageIndicatorText.gameObject.SetActive(false);
                }
            }

            // Đánh giá ban đầu và làm mới UI
            EvaluateAndUpdateVisuals();

            // Mở Canvas và khóa điều khiển nhân vật
            if (mainCanvas != null) mainCanvas.SetActive(true);
            SetPlayerControlsLocked(true);
            IsOpen = true;
            ActivePlayer?.GetComponent<OUTBREAK.Game.PlayerState>()?.SetRepairingMachine(true);

            // Ẩn HUD tương tác 3D
            InteractionUI.Instance?.Hide();
            OutlineHighlighter.Instance?.ClearOutline();
        }

        public void StartMinigame(PlayerController player, object contextData, Action<MinigameResult> onFinished)
        {
            _minigameResultCallback = onFinished;
            if (contextData is CircuitLevelData level)
            {
                StartPuzzle(player, level, () =>
                {
                    var cb = _minigameResultCallback;
                    _minigameResultCallback = null;
                    cb?.Invoke(MinigameResult.Success);
                });
            }
            else if (contextData is List<CircuitLevelData> stages)
            {
                StartPuzzleStages(player, stages, () =>
                {
                    var cb = _minigameResultCallback;
                    _minigameResultCallback = null;
                    cb?.Invoke(MinigameResult.Success);
                });
            }
            else
            {
                StartPuzzle(player, null, () =>
                {
                    var cb = _minigameResultCallback;
                    _minigameResultCallback = null;
                    cb?.Invoke(MinigameResult.Success);
                });
            }
        }

        public void AbortMinigame(string reason = "", bool playAlarmSound = false)
        {
            if (!IsOpen) return;
            var cb = _minigameResultCallback;
            _minigameResultCallback = null;
            cb?.Invoke(MinigameResult.AbortedThreat);
            ClosePuzzle(playAlarmSound, reason);
        }

        public void ClosePuzzle(bool forceAbort = false, string reason = "")
        {
            if (!IsOpen) return;
            ActivePlayer?.GetComponent<OUTBREAK.Game.PlayerState>()?.SetRepairingMachine(false);
            IsOpen = false;

            if (mainCanvas != null) mainCanvas.SetActive(false);
            SetPlayerControlsLocked(false);

            if (forceAbort)
            {
                PlaySound(dangerAbortSound);
                ItemToastNotificationUI.ShowNotification("⚠️ CẢNH BÁO: PHÁT HIỆN NGUY HIỂM ÁP SÁT! TỰ ĐỘNG THOÁT!", Color.red);
            }

            if (!IsCompleted)
            {
                var cb = _minigameResultCallback;
                _minigameResultCallback = null;
                cb?.Invoke(forceAbort ? MinigameResult.AbortedThreat : MinigameResult.Cancelled);
            }

            ActivePlayer = null;
        }

        public void ResetPuzzle()
        {
            if (_isLockedForVictory || activeLevelData == null || Grid == null) return;

            PlaySound(clickSound);

            // Thu hồi toàn bộ mảnh đã đặt về khay
            _placedPieceSourceSlot.Clear();
            _remainingInventoryCounts.Clear();
            if (activeLevelData.pieceInventory != null)
            {
                for (int i = 0; i < activeLevelData.pieceInventory.Count; i++)
                {
                    _remainingInventoryCounts[i] = activeLevelData.pieceInventory[i].count;
                }
            }
            if (pieceTrayUI != null)
            {
                pieceTrayUI.SetupTray(activeLevelData.pieceInventory, _remainingInventoryCounts);
            }

            activeLevelData.PopulateGrid(Grid);
            EvaluateAndUpdateVisuals();
        }

        private void HandleTileClicked(int cellIndex)
        {
            if (_isLockedForVictory || !IsOpen || Grid == null) return;

            var currentCell = Grid.GetCell(cellIndex);

            // 1. Nếu click vào ô trống -> Đặt mảnh từ khay linh kiện
            if (currentCell.Type == CellType.Empty)
            {
                if (pieceTrayUI != null && pieceTrayUI.GetSelectedPiece(out var piece, out int slotIndex))
                {
                    if (_remainingInventoryCounts.TryGetValue(slotIndex, out int count) && count > 0)
                    {
                        byte basePorts = CircuitBitmask.GetDefaultBasePorts(piece.pieceType);
                        var newCell = new CircuitCellData(piece.pieceType, basePorts, rotationSteps: 0, isRotatable: true, voltageDelta: piece.voltageDelta);
                        Grid.SetCell(cellIndex, newCell);

                        _placedPieceSourceSlot[cellIndex] = slotIndex;
                        _remainingInventoryCounts[slotIndex]--;
                        pieceTrayUI.UpdateCounts(_remainingInventoryCounts);

                        PlaySound(clickSound);
                        EvaluateAndUpdateVisuals();
                        return;
                    }
                }
            }

            // 2. Nếu ô đã có mạch -> Xoay mảnh
            if (currentCell.IsRotatable)
            {
                bool rotated = Grid.RotateCellCW(cellIndex);
                if (rotated)
                {
                    PlaySound(clickSound);
                    EvaluateAndUpdateVisuals();
                }
            }
        }

        private void HandleTileRightClicked(int cellIndex)
        {
            if (_isLockedForVictory || !IsOpen || Grid == null) return;

            // Nếu ô này được người chơi đặt từ khay linh kiện -> Thu hồi về khay
            if (_placedPieceSourceSlot.TryGetValue(cellIndex, out int slotIndex))
            {
                Grid.SetCell(cellIndex, CircuitCellData.CreateEmpty());
                _placedPieceSourceSlot.Remove(cellIndex);

                if (_remainingInventoryCounts.ContainsKey(slotIndex))
                    _remainingInventoryCounts[slotIndex]++;
                else
                    _remainingInventoryCounts[slotIndex] = 1;

                if (pieceTrayUI != null) pieceTrayUI.UpdateCounts(_remainingInventoryCounts);

                PlaySound(clickSound);
                EvaluateAndUpdateVisuals();
            }
        }

        private void EvaluateAndUpdateVisuals()
        {
            if (Grid == null || activeLevelData == null) return;

            var result = CircuitConnectivitySolver.EvaluateCircuit(
                Grid,
                activeLevelData.sourceIndex,
                activeLevelData.targetIndex,
                activeLevelData.sourceVoltage,
                activeLevelData.targetVoltage,
                activeLevelData.maxSafeVoltage);

            // Cập nhật hiển thị bàn cờ
            if (boardUI != null)
            {
                boardUI.RefreshVisuals(Grid, result);
            }

            // Cập nhật thanh đo điện áp
            if (voltageGaugeUI != null)
            {
                voltageGaugeUI.UpdateGauge(result);
            }

            // Kiểm tra điều kiện thắng
            if (result.IsSuccess && !IsCompleted && !_isLockedForVictory)
            {
                StartCoroutine(VictorySequenceRoutine());
            }
        }

        private IEnumerator VictorySequenceRoutine()
        {
            _isLockedForVictory = true;
            PlaySound(successSound);

            // Nếu còn Vòng tiếp theo trong chuỗi
            if (_activeStages != null && _currentStageIndex + 1 < _activeStages.Count)
            {
                ItemToastNotificationUI.ShowNotification($"⚡ VÒNG {_currentStageIndex + 1} / {_activeStages.Count} HOÀN TẤT! ĐANG NẠP VÒNG TIẾP THEO...", Color.cyan);
                yield return new WaitForSecondsRealtime(1.0f);

                _currentStageIndex++;
                _isLockedForVictory = false;
                StartStageInternal(ActivePlayer, _activeStages[_currentStageIndex]);
                yield break;
            }

            // Đã hoàn thành toàn bộ màn chơi
            IsCompleted = true;
            ItemToastNotificationUI.ShowNotification($"⚡ ĐÃ CÂN BẰNG TOÀN BỘ {_activeStages?.Count ?? 1} VÒNG! MÁY ĐIỀU ÁP PHỤ ĐÃ KHÔI PHỤC!", Color.green);
            yield return new WaitForSecondsRealtime(1.2f);

            var cb = _minigameResultCallback;
            _minigameResultCallback = null;
            cb?.Invoke(MinigameResult.Success);

            _onCompleteCallback?.Invoke();
            _onCompleteCallback = null;

            ClosePuzzle(false, "Hoàn thành cân bằng điện áp thành công!");
        }

        private void SetPlayerControlsLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;

            if (ActivePlayer == null)
            {
#if UNITY_2023_1_OR_NEWER
                foreach (var p in UnityEngine.Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
#else
                foreach (var p in UnityEngine.Object.FindObjectsOfType<PlayerController>())
#endif
                {
                    if (p != null && p.Object != null && p.Object.IsValid && p.HasInputAuthority)
                    {
                        ActivePlayer = p;
                        break;
                    }
                }
            }

            if (ActivePlayer != null)
            {
                ActivePlayer.enabled = !locked;

                var cam = ActivePlayer.GetComponent<PlayerCamera>();
                if (cam != null) cam.enabled = !locked;

                var detector = ActivePlayer.GetComponent<global::PlayerInteractionDetector>();
                if (detector != null) detector.enabled = !locked;
            }

            if (!locked)
            {
                PlayerInputLockScope.ForceUnlockPlayer(ActivePlayer);
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (clip != null && audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
