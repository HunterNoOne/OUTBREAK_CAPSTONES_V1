using Fusion;
using Outbreak.Interaction;
using Outbreak.UI;
using OUTBREAK.Game;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Outbreak.Game
{
    /// <summary>
    /// MG4 — phiên UI cục bộ, trạng thái hiển thị, tương thích nút cũ, visual lọ 3D và hiệu ứng nổ.
    /// </summary>
    public partial class ChemicalMixingStation
    {
        private static int _lastClosedFrame = -1;
        public static bool IsAnyLocalUIOpen { get; private set; } = false;
        public static bool BlocksPause => IsAnyLocalUIOpen || Time.frameCount == _lastClosedFrame;

        // ── Phiên UI cục bộ ───────────────────────────────────────────────

        public void OpenLocal(PlayerController player)
        {
            if (AreEmptyPhialsPendingLoad()
                && SynthesisStage == StageVialMeasuring
                && CountEmptyPhialsInInventory(player) == 0
                && emptyPhialGuide != null
                && emptyPhialGuide.HasCrates)
            {
                emptyPhialGuide.ActivateGuide(player, emptyPhialItemId);
                return;
            }

            if (sessionMutex != null)
            {
                PlayerRef localRef = ResolvePlayerRef(player);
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
                    OpenWithContext(player, VaccineSynthesisUiContext.LabBench);
                    if (!_isOpen) ReleaseSessionMutex();
                });
                return;
            }
            OpenWithContext(player, VaccineSynthesisUiContext.LabBench);
        }

        public void OpenThermalLocal(PlayerController player)
        {
            OpenWithContext(player, VaccineSynthesisUiContext.ThermalPod);
        }

        private void OpenWithContext(PlayerController player, VaccineSynthesisUiContext context)
        {
            EnsureOfflineInitialized();
            if (player == null || !player.HasInputAuthority) return;
            if (context == VaccineSynthesisUiContext.LabBench && !CanInteract(player)) return;
            if (!BeginLocalUI(player)) return;

            _openUiContext = context;
            _selectedSourceVial = -1;
            _lastSeenAttempts = AttemptsUsed;
            _lastSeenStage = SynthesisStage;
            _lastSeenSpareVials = SpareVialsLeft;
            _lastSeenEmptyPhialsMask = GetEmptyPhialsMask();
            _lastSeenEmptyPhialsLoaded = GetEmptyPhialsLoaded();
            PlayerState state = player.GetComponent<PlayerState>();
            _playerDamageAtOpen = state != null ? state.DamagePercentage : 0f;
            _feedback = string.Empty;
            _isFormulaView = false;
            _chemicalTaskUI.ShowStation(this, context);
            InteractionUI.Instance?.Hide();
        }

        private bool BeginLocalUI(PlayerController player)
        {
            if (_isOpen || !EnsureChemicalTaskUI()) return false;
            _localPlayer = player;
            _localCamera = player.GetComponent<PlayerCamera>();
            _localDetector = player.GetComponent<PlayerInteractionDetector>();
            _previousCameraEnabled = _localCamera != null && _localCamera.enabled;
            _previousDetectorEnabled = _localDetector != null && _localDetector.enabled;
            _previousCursorLockState = Cursor.lockState;
            _previousCursorVisible = Cursor.visible;
            if (_localCamera != null) _localCamera.enabled = false;
            if (_localDetector != null) _localDetector.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _isOpen = true;
            _localPlayer?.GetComponent<PlayerState>()?.SetRepairingMachine(true);
            IsAnyLocalUIOpen = true;
            EscapeInputCoordinator.RegisterBlocker(this);
            _openedAtTime = Time.time;
            _chemicalTaskUI.gameObject.SetActive(true);
            return true;
        }

        private bool EnsureChemicalTaskUI()
        {
            if (_chemicalTaskUI != null) return true;
            GameObject prefab = Resources.Load<GameObject>("UI/ChemicalTaskUI");
            if (prefab == null)
            {
                Debug.LogError("[ChemicalMixingStation] Missing Resources/UI/ChemicalTaskUI.prefab. Import the prefab before playing.", this);
                return false;
            }

            GameObject instance = Instantiate(prefab);
            _chemicalTaskUI = instance.GetComponent<ChemicalTaskUI>();
            if (_chemicalTaskUI == null)
            {
                Destroy(instance);
                Debug.LogError("[ChemicalMixingStation] ChemicalTaskUI.prefab has no ChemicalTaskUI component.", this);
                return false;
            }

            instance.SetActive(false);
            return true;
        }

        public void RefreshChemicalUI(ChemicalTaskUI ui)
        {
            EnsureOfflineInitialized();
            if (ui == null || _localPlayer == null) return;

            PlayerState state = _localPlayer.GetComponent<PlayerState>();
            bool isDca = state != null && state.IsDCA;
            bool canUseBench = state == null || state.IsSurvivor || state.IsDCA;

            string status = BuildStatusLine(isDca);
            string compactHints = BuildCompactHintSummary();

            ui.RefreshSynthesisStation(
                this,
                SynthesisStage,
                canUseBench && !IsCoolingDown && !IsComplete,
                HasFormulaUnlocked,
                IsSabotaged,
                compactHints,
                status,
                _openUiContext);
        }

        private string BuildStatusLine(bool isDca)
        {
            int cooldownSeconds = 0;
            if (IsCoolingDown)
                cooldownSeconds = Mathf.CeilToInt(RetryTimer.RemainingTime(Runner) ?? 0f);

            bool emptyLoaded = GetEmptyPhialsLoaded();
            bool showEmpty = !emptyLoaded && SynthesisStage <= StageVialReadyToInsert;
            return StationStatusBuilder.BuildStatus(new StationStatusBuilder.StatusSnapshot
            {
                IsComplete = IsComplete,
                VaccineInToolbar = VaccineAddedToToolbar,
                IsDca = isDca,
                IsCoolingDown = IsCoolingDown,
                CooldownSeconds = cooldownSeconds,
                IsSabotaged = IsSabotaged,
                SabotagedChamberIndex = SabotagedChamberIndex,
                IsThermalSettling = IsThermalSettling,
                SettleSeconds = IsThermalSettling ? Mathf.CeilToInt(ThermalSettleRemainingSeconds) : 0,
                Feedback = _feedback,
                EmptyPhialsLoaded = emptyLoaded,
                Stage = SynthesisStage,
                EmptyPhialsInInventory = showEmpty ? CountEmptyPhialsInInventory(_localPlayer) : 0,
                EmptyPhialsInserted = showEmpty ? CountInsertedEmptyPhials() : RequiredEmptyPhials,
                TargetC = TargetC,
                PoursUsed = PoursUsed,
                MaxPours = MaxPours,
                SpareVialsLeft = SpareVialsLeft,
                HasFormulaUnlocked = HasFormulaUnlocked,
                ThermalMovesUsed = ThermalMovesUsed,
                MaxThermalMoves = MaxThermalMoves,
                AttemptsUsed = AttemptsUsed
            });
        }

        // ── Tương thích ngược với các nút UI cũ ──────────────────────────

        public void SelectReagent(int symbol)
        {
            if (SynthesisStage == StageVialMeasuring)
                OnVialClicked(symbol);
            else if (SynthesisStage == StageThermalControl)
                PressThermalButton(symbol);
        }

        public void ClearSelection()
        {
            if (SynthesisStage == StageVialMeasuring || SynthesisStage == StageVialReadyToInsert)
                ResetVials();
            else if (SynthesisStage == StageThermalControl)
                ResetThermal();
        }

        public void SubmitMix()
        {
            if (SynthesisStage == StageVialReadyToInsert || (SynthesisStage == StageVialMeasuring && CurC == TargetC))
                ConfirmInsertVial();
        }

        public void UseRoleAction()
        {
            if (!_isOpen || _isFormulaView || _localPlayer == null) return;
            RequestClearSabotage(_localPlayer);
        }

        private void Update()
        {
            if (!_isOpen) return;

            // Offline: hết thời gian ổn định nhiệt → trao vaccine.
            if (!IsNetworkValid && _offlineThermalSettling && Time.time >= _offlineThermalSettleEnd)
            {
                _offlineThermalSettling = false;
                FinishVaccineSynthesisOnAuthority(_localPlayer);
            }

            if (_pendingCloseUiAt > 0f)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    EscapeInputCoordinator.ConsumeEscapeThisFrame();
                    _pendingCloseUiAt = -1f;
                    CloseLocal();
                    return;
                }
                if (Time.time >= _pendingCloseUiAt)
                {
                    _pendingCloseUiAt = -1f;
                    CloseLocal();
                }
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }

            PlayerState state = _localPlayer != null ? _localPlayer.GetComponent<PlayerState>() : null;

            // Luật MG4: Bị Infected cắn khi đang đong -> lọ C vỡ, lấy lọ khác ở giá
            if (!_isFormulaView && SynthesisStage == StageVialMeasuring && state != null)
            {
                if (state.IsIncapacitated || state.DamagePercentage > _playerDamageAtOpen + 0.5f)
                {
                    _playerDamageAtOpen = state.DamagePercentage;
                    if (IsNetworkValid && _localPlayer != null && _localPlayer.Object != null)
                        RPC_RequestBreakVialOnBite(_localPlayer.Object.Id);
                    else
                        ApplyResetVialsOnAuthority();

                    Outbreak.UI.ItemToastNotificationUI.ShowNotification("Attacked while measuring! Vial C shattered — grabbed a spare from the rack.");
                    CloseLocal();
                    return;
                }
            }

            if (IsThermalSettling)
            {
                bool escPressedWhileSettling = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
                if (_localPlayer == null || state == null || state.IsIncapacitated
                    || GetUiInteractionDistance(_localPlayer) > interactionDistance + 1.25f
                    || escPressedWhileSettling)
                {
                    if (escPressedWhileSettling) EscapeInputCoordinator.ConsumeEscapeThisFrame();
                    CloseLocal();
                }
                else
                    RefreshChemicalUI(_chemicalTaskUI);
                return;
            }

            bool distanceExceeded = !_isFormulaView && (GetUiInteractionDistance(_localPlayer) > interactionDistance + 1.25f);
            bool escPressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            bool ePressedToClose = _isFormulaView && (Time.time - _openedAtTime > 0.4f) && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;

            if (_localPlayer == null || state == null || state.IsIncapacitated
                || (!_isFormulaView && IsComplete)
                || distanceExceeded
                || escPressed
                || ePressedToClose)
            {
                if (escPressed) EscapeInputCoordinator.ConsumeEscapeThisFrame();
                CloseLocal();
            }
        }

        public override void Render()
        {
            RefreshWorldVialVisuals();
            if (!_isOpen) return;

            if (AttemptsUsed > _lastSeenAttempts)
            {
                _feedback = AttemptsUsed >= 3
                    ? "⚠ Overheat explosion! Survivor injured. Equipment needs to stabilize before retrying."
                    : $"⚠ Thermal control exceeded [0..80]! Sample ruined, {3 - AttemptsUsed} attempts left.";
            }
            _lastSeenAttempts = AttemptsUsed;

            if (SpareVialsLeft != _lastSeenSpareVials)
            {
                _lastSeenSpareVials = SpareVialsLeft;
                _feedback = $"Vial C shattered! Grabbed a spare from the rack ({SpareVialsLeft} left).";
            }

            if (SynthesisStage != _lastSeenStage)
            {
                _lastSeenStage = SynthesisStage;
                _selectedSourceVial = -1;
            }

            int currentMask = GetEmptyPhialsMask();
            bool currentLoaded = GetEmptyPhialsLoaded();
            if (currentMask != _lastSeenEmptyPhialsMask || currentLoaded != _lastSeenEmptyPhialsLoaded)
            {
                _lastSeenEmptyPhialsMask = currentMask;
                _lastSeenEmptyPhialsLoaded = currentLoaded;
                _feedback = currentLoaded
                    ? "All 3 empty phials placed on the bench. Begin measuring solution (Step 1)."
                    : $"Placed {EmptyPhialDisplayName} on the bench ({CountInsertedEmptyPhials()}/{RequiredEmptyPhials}).";
            }

            if (_isFormulaView)
                RenderFormulaPageToUI();
            else
                RefreshChemicalUI(_chemicalTaskUI);
        }

        public void CloseLocal()
        {
            if (!_isOpen) return;
            ReleaseSessionMutex();
            _localPlayer?.GetComponent<PlayerState>()?.SetRepairingMachine(false);
            _isOpen = false;
            IsAnyLocalUIOpen = false;
            _lastClosedFrame = Time.frameCount;
            EscapeInputCoordinator.UnregisterBlocker(this);
            _isFormulaView = false;
            _selectedSourceVial = -1;
            if (_localCamera != null) _localCamera.enabled = _previousCameraEnabled;
            if (_localDetector != null) _localDetector.enabled = _previousDetectorEnabled;
            Cursor.lockState = _previousCursorLockState;
            Cursor.visible = _previousCursorVisible;
            _localPlayer = null;
            if (_chemicalTaskUI != null) _chemicalTaskUI.gameObject.SetActive(false);
        }

        // ── World Vial Visuals & Explosion VFX ────────────────────────────

        public void SetThermalPod(Transform pod) => thermalPod = pod;

        public void SetMeasuringVialVisuals(Transform vialA, Transform vialB, Transform vialC)
        {
            measuringVialA = vialA;
            measuringVialB = vialB;
            measuringVialC = vialC;
            RefreshWorldVialVisuals();
        }

        public void SetInsertedVialVisual(Transform visual)
        {
            insertedVialVisual = visual;
            RefreshWorldVialVisuals();
        }

        public void RefreshWorldVialVisuals()
        {
            // Editor installer / pre-Spawned: không đọc [Networked] (Fusion sẽ throw).
            bool showInserted;
            bool loaded;
            int insertedMask;
            bool exported;
            if (CanReadNetworkedState())
            {
                showInserted = SynthesisStage >= StageThermalControl;
                loaded = EmptyPhialsLoaded;
                insertedMask = EmptyPhialsInsertedMask;
                exported = PreparedVialExported || SynthesisStage >= StageThermalControl;
            }
            else
            {
                showInserted = false;
                loaded = _offlineEmptyPhialsLoaded;
                insertedMask = _offlineEmptyPhialsMask;
                exported = false;
            }

            if (measuringVialA != null) measuringVialA.gameObject.SetActive(loaded || (insertedMask & 0b001) != 0);
            if (measuringVialB != null) measuringVialB.gameObject.SetActive(loaded || (insertedMask & 0b010) != 0);
            if (measuringVialC != null) measuringVialC.gameObject.SetActive((loaded || (insertedMask & 0b100) != 0) && !exported);

            if (insertedVialVisual != null)
                insertedVialVisual.gameObject.SetActive(showInserted);
        }

        private Vector3 GetStationTop()
        {
            Transform table = transform.Find("Lab table");
            if (table == null) return transform.position + Vector3.up * 1.5f;
            Renderer[] renderers = table.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return transform.position + Vector3.up * 1.5f;
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_Explosion()
        {
            var burst = new GameObject("NV8_ChemicalBurst");
            burst.transform.position = GetStationTop() + Vector3.up * 0.2f;
            ParticleSystem ps = burst.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.7f;
            main.startLifetime = 0.8f;
            main.startSpeed = 2.5f;
            main.startSize = 0.22f;
            main.startColor = new Color(0.3f, 1f, 0.55f, 0.8f);
            main.loop = false;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });
            ps.Play();
            Destroy(burst, 2f);
        }
    }
}
