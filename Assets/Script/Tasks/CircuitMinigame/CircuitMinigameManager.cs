using System;
using System.Collections;
using System.Collections.Generic;
using Outbreak.Game.Workflow;
using Outbreak.Interaction;
using Outbreak.UI;
using OUTBREAK.Game;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Outbreak.CircuitMinigame
{
    public class CircuitMinigameManager : MonoBehaviour, ITaskMinigame
    {
        private const float DANGER_SCAN_INTERVAL = 0.15f;

        private static CircuitMinigameManager _fallbackInstance;

        public static CircuitMinigameManager Instance
        {
            get
            {
                if (_fallbackInstance == null)
                {
#if UNITY_2023_1_OR_NEWER
                    _fallbackInstance = FindFirstObjectByType<CircuitMinigameManager>(FindObjectsInactive.Include);
#else
                    _fallbackInstance = FindObjectOfType<CircuitMinigameManager>(true);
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

        public CircuitGrid Grid { get; private set; }
        public PlayerController ActivePlayer { get; private set; }
        public bool IsOpen { get; private set; } = false;
        public bool IsCompleted { get; private set; } = false;
        public string MinigameId => "CircuitMinigame";

        private Action _onCompleteCallback;
        private Action<MinigameResult> _minigameResultCallback;
        private float _openGraceTimer = 0f;
        private float _dangerScanTimer = 0f;
        private bool _isLockedForVictory = false;

        private readonly Dictionary<int, int> _remainingInventoryCounts = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _placedPieceSourceSlot = new Dictionary<int, int>();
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

            if (closeButton != null) closeButton.onClick.AddListener(() => ClosePuzzle(false, "Clicked close button [X]"));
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

        private void OnDisable()
        {
            EscapeInputCoordinator.UnregisterBlocker(this);
        }

        private void OnDestroy()
        {
            if (IsOpen) ClosePuzzle(false);
            EscapeInputCoordinator.UnregisterBlocker(this);
            PlayerInputLockScope.ForceUnlockPlayer(ActivePlayer);
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!IsOpen) return;

            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;

            if (WasKeyPressed(Key.Escape, KeyCode.Escape))
            {
                EscapeInputCoordinator.ConsumeEscapeThisFrame();
                ClosePuzzle(false, "Player pressed ESC");
            }

            if (WasKeyPressed(Key.R, KeyCode.R))
                ResetPuzzle();

            if (autoExitWhenInfectedNear)
                CheckDangerAndThreats();
        }

        public void StartPuzzle(PlayerController player, CircuitLevelData levelData = null, Action onComplete = null)
        {
            _activeStages.Clear();
            _currentStageIndex = 0;
            _onCompleteCallback = onComplete;
            StartStageInternal(player, levelData);
        }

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

        public void StartMinigame(PlayerController player, object contextData, Action<MinigameResult> onFinished)
        {
            _minigameResultCallback = onFinished;
            Action onSuccess = () =>
            {
                var cb = _minigameResultCallback;
                _minigameResultCallback = null;
                cb?.Invoke(MinigameResult.Success);
            };

            if (contextData is CircuitLevelData level)
                StartPuzzle(player, level, onSuccess);
            else if (contextData is List<CircuitLevelData> stages)
                StartPuzzleStages(player, stages, onSuccess);
            else
                StartPuzzle(player, null, onSuccess);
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
            SetActivePlayerRepairing(false);
            IsOpen = false;
            EscapeInputCoordinator.UnregisterBlocker(this);

            if (mainCanvas != null) mainCanvas.SetActive(false);
            SetPlayerControlsLocked(false);

            if (forceAbort)
            {
                PlaySound(dangerAbortSound);
                ItemToastNotificationUI.ShowNotification("⚠️ WARNING: THREAT DETECTED NEARBY! EMERGENCY EXIT!", Color.red);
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
            ResetPieceInventory();
            activeLevelData.PopulateGrid(Grid);
            EvaluateAndUpdateVisuals();
        }

        private void StartStageInternal(PlayerController player, CircuitLevelData levelData)
        {
            ActivePlayer = player;
            IsCompleted = false;
            _isLockedForVictory = false;
            _openGraceTimer = 1.0f;

            if (levelData != null) activeLevelData = levelData;

            if (activeLevelData == null)
            {
                activeLevelData = ScriptableObject.CreateInstance<CircuitLevelData>();
                activeLevelData.SetupDefaultSecondaryRegulatorPreset();
            }

            Grid = new CircuitGrid(activeLevelData.rows, activeLevelData.cols);
            activeLevelData.PopulateGrid(Grid);

            ResetPieceInventory();

            if (boardUI != null)
            {
                boardUI.ConfigureGridLayout(activeLevelData.rows, activeLevelData.cols);
                boardUI.EnsureCellViews();
            }

            if (voltageGaugeUI != null)
                voltageGaugeUI.SetTargetVoltage(activeLevelData.targetVoltage, activeLevelData.maxSafeVoltage);

            if (stageIndicatorText != null)
            {
                if (_activeStages != null && _activeStages.Count > 1)
                {
                    stageIndicatorText.gameObject.SetActive(true);
                    stageIndicatorText.text = $"◆ ROUND {_currentStageIndex + 1} / {_activeStages.Count} ◆";
                }
                else
                {
                    stageIndicatorText.gameObject.SetActive(false);
                }
            }

            EvaluateAndUpdateVisuals();

            if (mainCanvas != null) mainCanvas.SetActive(true);
            SetPlayerControlsLocked(true);
            IsOpen = true;
            EscapeInputCoordinator.RegisterBlocker(this);
            SetActivePlayerRepairing(true);

            if (InteractionUI.Instance != null) InteractionUI.Instance.Hide();
            if (OutlineHighlighter.Instance != null) OutlineHighlighter.Instance.ClearOutline();
        }

        private void ResetPieceInventory()
        {
            _placedPieceSourceSlot.Clear();
            _remainingInventoryCounts.Clear();
            if (activeLevelData.pieceInventory != null)
            {
                for (int i = 0; i < activeLevelData.pieceInventory.Count; i++)
                    _remainingInventoryCounts[i] = activeLevelData.pieceInventory[i].count;
            }

            if (pieceTrayUI != null)
                pieceTrayUI.SetupTray(activeLevelData.pieceInventory, _remainingInventoryCounts);
        }

        private void SetActivePlayerRepairing(bool repairing)
        {
            if (ActivePlayer == null) return;
            var ps = ActivePlayer.GetComponent<PlayerState>();
            if (ps != null) ps.SetRepairingMachine(repairing);
        }

        private static bool WasKeyPressed(Key newKey, KeyCode legacyKey)
        {
            try
            {
                if (Keyboard.current != null && Keyboard.current[newKey].wasPressedThisFrame)
                    return true;
            }
            catch { }

            try
            {
                return Input.GetKeyDown(legacyKey);
            }
            catch
            {
                return false;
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
                ClosePuzzle(true, "Player was incapacitated");
                return;
            }

            if (playerState != null && playerState.IsInfected) return;

            _dangerScanTimer += Time.unscaledDeltaTime;
            if (_dangerScanTimer < DANGER_SCAN_INTERVAL) return;
            _dangerScanTimer = 0f;

            Vector3 playerPos = ActivePlayer.transform.position;
#if UNITY_2023_1_OR_NEWER
            var allPlayers = FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
#else
            var allPlayers = FindObjectsOfType<PlayerState>();
#endif
            foreach (var ps in allPlayers)
            {
                if (ps == null || !ps.IsInfected || ps.IsIncapacitated) continue;
                if (ps.gameObject == ActivePlayer.gameObject) continue;

                float dist = Vector3.Distance(ps.transform.position, playerPos);
                if (dist <= infectedDangerRadius)
                {
                    ClosePuzzle(true, $"Infected detected nearby ({dist:F1}m)");
                    break;
                }
            }
        }

        private void HandleTileClicked(int cellIndex)
        {
            if (_isLockedForVictory || !IsOpen || Grid == null) return;

            var currentCell = Grid.GetCell(cellIndex);

            if (currentCell.Type == CellType.Empty)
            {
                if (pieceTrayUI != null && pieceTrayUI.GetSelectedPiece(out var piece, out int slotIndex)
                    && _remainingInventoryCounts.TryGetValue(slotIndex, out int count) && count > 0)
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

            if (currentCell.IsRotatable && Grid.RotateCellCW(cellIndex))
            {
                PlaySound(clickSound);
                EvaluateAndUpdateVisuals();
            }
        }

        private void HandleTileRightClicked(int cellIndex)
        {
            if (_isLockedForVictory || !IsOpen || Grid == null) return;

            if (_placedPieceSourceSlot.TryGetValue(cellIndex, out int slotIndex))
            {
                Grid.SetCell(cellIndex, CircuitCellData.CreateEmpty());
                _placedPieceSourceSlot.Remove(cellIndex);

                _remainingInventoryCounts[slotIndex] = _remainingInventoryCounts.TryGetValue(slotIndex, out int count) ? count + 1 : 1;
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

            if (boardUI != null) boardUI.RefreshVisuals(Grid, result);
            if (voltageGaugeUI != null) voltageGaugeUI.UpdateGauge(result);

            if (result.IsSuccess && !IsCompleted && !_isLockedForVictory)
                StartCoroutine(VictorySequenceRoutine());
        }

        private IEnumerator VictorySequenceRoutine()
        {
            _isLockedForVictory = true;
            PlaySound(successSound);

            if (_activeStages != null && _currentStageIndex + 1 < _activeStages.Count)
            {
                ItemToastNotificationUI.ShowNotification($"⚡ ROUND {_currentStageIndex + 1} / {_activeStages.Count} COMPLETE! LOADING NEXT ROUND...", Color.cyan);
                yield return new WaitForSecondsRealtime(1.0f);

                _currentStageIndex++;
                _isLockedForVictory = false;
                StartStageInternal(ActivePlayer, _activeStages[_currentStageIndex]);
                yield break;
            }

            IsCompleted = true;
            ItemToastNotificationUI.ShowNotification($"⚡ ALL {_activeStages?.Count ?? 1} ROUNDS BALANCED! SECONDARY REGULATOR RESTORED!", Color.green);
            yield return new WaitForSecondsRealtime(1.2f);

            var cb = _minigameResultCallback;
            _minigameResultCallback = null;
            cb?.Invoke(MinigameResult.Success);

            _onCompleteCallback?.Invoke();
            _onCompleteCallback = null;

            ClosePuzzle(false, "Voltage calibration completed!");
        }

        private void SetPlayerControlsLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;

            if (ActivePlayer == null)
            {
#if UNITY_2023_1_OR_NEWER
                foreach (var p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
#else
                foreach (var p in FindObjectsOfType<PlayerController>())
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

            if (!locked) PlayerInputLockScope.ForceUnlockPlayer(ActivePlayer);
        }

        private void PlaySound(AudioClip clip)
        {
            if (clip != null && audioSource != null)
                audioSource.PlayOneShot(clip);
        }
    }
}
