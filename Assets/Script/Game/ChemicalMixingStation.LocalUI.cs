using System;
using System.Collections.Generic;
using Fusion;
using Outbreak.Inventory;
using Outbreak.Interaction;
using OUTBREAK.Game;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Outbreak.Game
{
    /// <summary>
    /// MG4 — phiên UI cục bộ, trạng thái hiển thị, tương thích nút cũ.
    /// </summary>
    public partial class ChemicalMixingStation
    {
        private const string VialBrokenToast =
            "Bị tấn công khi đang đong! Lọ C bị vỡ — đã lấy lọ mới trên giá.";

        private static string VialBrokenStatus(int spareLeft) =>
            $"Lọ C bị vỡ! Đã lấy lọ mới từ giá (còn {spareLeft} lọ).";

        public void OpenLocal(PlayerController player)
        {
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
            _playerDamageAtOpen = _localPlayerState != null ? _localPlayerState.DamagePercentage : 0f;
            _feedback = string.Empty;
            _isFormulaView = false;
            _chemicalTaskUI.ShowStation(this, context);
            InteractionUI.Instance?.Hide();
        }

        private bool BeginLocalUI(PlayerController player)
        {
            if (_isOpen || !EnsureChemicalTaskUI()) return false;
            _localPlayer = player;
            _localPlayerState = player.GetComponent<PlayerState>();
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

            PlayerState state = _localPlayerState;
            bool isDca = state != null && state.IsDCA;
            bool isSurvivor = state == null || state.IsSurvivor;

            bool formulaUnlocked = HasFormulaUnlocked;
            string status = BuildStatusLine(isDca, formulaUnlocked);
            string compactHints = BuildCompactHintSummary();

            ui.RefreshSynthesisStation(
                this,
                SynthesisStage,
                isSurvivor && !IsCoolingDown && !IsComplete,
                formulaUnlocked,
                IsSabotaged,
                compactHints,
                status,
                _openUiContext);
        }

        private string BuildStatusLine(bool isDca, bool formulaUnlocked)
        {
            if (IsComplete)
            {
                return VaccineAddedToToolbar
                    ? $"✅ Đã nhận {Mg4EmptyPhialItems.FinalDisplayName} vào thanh công cụ! Hãy tiến ra Điểm Sơ Tán."
                    : $"✅ {Mg4EmptyPhialItems.FinalDisplayName} đã hoàn thành! Kiểm tra toolbar và ra Điểm Sơ Tán.";
            }

            if (isDca)
                return "Chế độ quan sát DCA: Hãy hỗ trợ đọc công thức và khóa cửa phòng đông lạnh bảo vệ Survivor.";

            if (IsCoolingDown)
            {
                float left = RetryTimer.RemainingTime(Runner) ?? 0f;
                return $"⚠ Quá nhiệt phát nổ! Chờ máy ổn định ({Mathf.CeilToInt(left)}s) để thử lại.";
            }

            if (IsSabotaged)
            {
                string chamberNote = SabotagedChamberIndex >= 0
                    ? $" (Khoang {SabotagedChamberIndex + 1} bị lệch nhiệt)"
                    : string.Empty;
                return $"⚠ CẢNH BÁO: Máy vừa bị Infected đập phá{chamberNote}! Hãy kiểm tra lại nhiệt độ hoặc bấm Khôi Phục.";
            }

            if (IsThermalSettling)
            {
                int left = Mathf.CeilToInt(ThermalSettleRemainingSeconds);
                return $"Nhiệt đạt 50/50/50 — đang ổn định mẫu vaccine… ({left}s)";
            }

            if (!string.IsNullOrEmpty(_feedback))
                return _feedback;

            if (!EmptyPhialsLoaded && SynthesisStage <= StageVialReadyToInsert)
            {
                int have = CountEmptyPhialsInInventory(_localPlayer);
                return have >= Mg4EmptyPhialItems.RequiredCount
                    ? "Bước 0: Đã có đủ 3 lọ rỗng — bấm [ĐƯA 3 LỌ RỖNG VÀO BÀN] để bắt đầu đong."
                    : $"Bước 0: Nhặt 3 lọ rỗng cạnh bàn ({have}/{Mg4EmptyPhialItems.RequiredCount}) rồi lắp vào bàn pha chế.";
            }

            return SynthesisStage switch
            {
                StageVialMeasuring =>
                    $"Bước 1/3 (Bàn lab): Đong Lọ C đúng {TargetC} ml rồi lấy {Mg4EmptyPhialItems.NearStableDisplayName}. (Lượt rót: {PoursUsed}/{MaxPours} · Lọ dự phòng: {SpareVialsLeft})",
                StageVialReadyToInsert =>
                    $"Đã đong đúng {TargetC} ml. Lấy {Mg4EmptyPhialItems.NearStableDisplayName} → mang sang picpod2 để gắn (Bước 2).",
                StageThermalControl => formulaUnlocked
                    ? $"Bước 3/3 (picpod2): HIGH / MID / LOW → 50/50/50. (Lượt: {ThermalMovesUsed}/{MaxThermalMoves} · Còn {Mathf.Max(0, 3 - AttemptsUsed)}/3 lần thử)"
                    : $"Đã gắn {Mg4EmptyPhialItems.NearStableDisplayName} trên picpod2 — cần kết hợp 3 mảnh phiếu để mở khóa điều nhiệt!",
                _ => string.Empty
            };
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

            ShowLocalCursor();

            // Offline: hết thời gian ổn định nhiệt → trao vaccine.
            if (!IsNetworkValid && _offlineThermalSettling && Time.time >= _offlineThermalSettleEnd)
            {
                _offlineThermalSettling = false;
                FinishVaccineSynthesisOnAuthority(_localPlayer);
            }

            // Xong mẫu: giữ màn hình, hiện chuột, người chơi click để đóng.
            // Esc để dành cho menu tạm dừng.
            if (_pendingCloseUiAt > 0f)
            {
                if (DismissClickPressed())
                {
                    _pendingCloseUiAt = -1f;
                    CloseLocal();
                    return;
                }
                // Online: Render đã vẽ lại. Offline không có Render.
                if (!IsNetworkValid)
                    RefreshChemicalUI(_chemicalTaskUI);
                return;
            }

            PlayerState state = _localPlayerState;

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

                    Outbreak.UI.ItemToastNotificationUI.ShowNotification(VialBrokenToast);
                    CloseLocal();
                    return;
                }
            }

            // Đang ổn định mẫu: giữ UI mở, thoát khi quá xa hoặc bấm nút đóng.
            if (IsThermalSettling)
            {
                if (_localPlayer == null || state == null || state.IsIncapacitated
                    || GetUiInteractionDistance(_localPlayer) > interactionDistance + 1.25f)
                    CloseLocal();
                else if (!IsNetworkValid)
                    RefreshChemicalUI(_chemicalTaskUI);
                return;
            }

            if (_localPlayer == null || state == null || state.IsIncapacitated || IsComplete
                || GetUiInteractionDistance(_localPlayer) > interactionDistance + 1.25f)
            {
                CloseLocal();
            }
        }

        private static void ShowLocalCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private static bool DismissClickPressed()
        {
            Mouse mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame;
        }

        public override void Render()
        {
            RefreshWorldVialVisuals();
            if (!_isOpen) return;

            if (AttemptsUsed > _lastSeenAttempts)
            {
                _feedback = AttemptsUsed >= 3
                    ? "⚠ Quá nhiệt phát nổ! Survivor bị thương. Thiết bị cần ổn định trước khi thử lại."
                    : $"⚠ Điều nhiệt vượt ngưỡng [0..80]! Hỏng mẫu, còn {3 - AttemptsUsed} lần thử.";
            }
            _lastSeenAttempts = AttemptsUsed;

            if (SpareVialsLeft != _lastSeenSpareVials)
            {
                _lastSeenSpareVials = SpareVialsLeft;
                _feedback = VialBrokenStatus(SpareVialsLeft);
            }

            if (SynthesisStage != _lastSeenStage)
            {
                _lastSeenStage = SynthesisStage;
                _selectedSourceVial = -1;
            }

            if (_isFormulaView)
                RenderFormulaPageToUI();
            else
                RefreshChemicalUI(_chemicalTaskUI);
        }

        public void CloseLocal()
        {
            if (!_isOpen) return;
            _isOpen = false;
            _isFormulaView = false;
            _selectedSourceVial = -1;
            if (_localCamera != null) _localCamera.enabled = _previousCameraEnabled;
            if (_localDetector != null) _localDetector.enabled = _previousDetectorEnabled;
            Cursor.lockState = _previousCursorLockState;
            Cursor.visible = _previousCursorVisible;
            _localPlayer = null;
            _localPlayerState = null;
            _formulaTextReady = false;
            if (_chemicalTaskUI != null) _chemicalTaskUI.gameObject.SetActive(false);
        }

        private void OnDisable() => CloseLocal();
    }
}
