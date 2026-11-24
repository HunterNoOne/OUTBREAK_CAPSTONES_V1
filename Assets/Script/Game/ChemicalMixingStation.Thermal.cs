using Fusion;
using Outbreak.Interaction;
using Outbreak.Inventory;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Game
{
    /// <summary>
    /// MG4 — Phiếu công thức 3 mảnh, mở khóa điều nhiệt, điều nhiệt HIGH/MID/LOW, ổn định mẫu và trao vaccine.
    /// </summary>
    public partial class ChemicalMixingStation
    {
        // ── Phiếu công thức 3 mảnh & Mở khóa điều nhiệt ──────────────────

        /// <summary>Điều nhiệt chỉ mở cho người đang cầm bản chính thức trong túi.</summary>
        public bool HasFormulaUnlocked => LocalPlayerHasAssembledFormula();

        public bool LocalPlayerHasAssembledFormula()
        {
            if (_localPlayer != null && _localPlayer.Inventory != null)
                return _localPlayer.Inventory.HasItem(Mg4FormulaItems.Complete);

            PlayerState local = PlayerState.FindLocalPlayer();
            if (local == null) return false;
            InventoryManager inv = local.GetComponent<InventoryManager>();
            return inv != null && inv.HasItem(Mg4FormulaItems.Complete);
        }

        public bool HasReadPage1 => _readFirstPage;
        public bool HasReadPage2 => _readSecondPage;
        public bool HasReadPage3 => _readThirdPage;

        public void OpenFormulaLocal(PlayerController player, int pageNumber, Texture2D texture, bool canCollectPage)
        {
            EnsureOfflineInitialized();
            if (player == null || !player.HasInputAuthority || pageNumber < 1 || pageNumber > 3) return;
            if (!BeginLocalUI(player)) return;

            _isFormulaView = true;
            _openFormulaPage = pageNumber;
            _openFormulaTexture = texture != null ? texture : ResolvePageTexture(pageNumber);
            _openFormulaCanCollect = canCollectPage;
            MarkPageRead(pageNumber);

            RenderFormulaPageToUI();
            InteractionUI.Instance?.Hide();
        }

        /// <summary>Xem lại mảnh phiếu từ túi đồ (không nhặt).</summary>
        public void OpenFormulaFromInventory(PlayerController player, int pageNumber)
        {
            OpenFormulaLocal(player, pageNumber, ResolvePageTexture(pageNumber), canCollectPage: false);
        }

        /// <summary>Xem bản chính thức (3 phần ghép) từ túi — không tiêu hao.</summary>
        public bool OpenAssembledFormulaFromInventory(PlayerController player)
        {
            EnsureOfflineInitialized();
            if (player == null || !player.HasInputAuthority) return false;
            if (!BeginLocalUI(player)) return false;

            _isFormulaView = true;
            _openFormulaPage = 0; // assembled
            _openFormulaTexture = ResolvePageTexture(1);
            _openFormulaCanCollect = false;
            _readFirstPage = _readSecondPage = _readThirdPage = true;

            if (_chemicalTaskUI != null)
            {
                BuildAssembledFormulaTexts(out string title, out string subtitle, out string body, out string footer);
                _chemicalTaskUI.ShowFormula(this, _openFormulaTexture, title, subtitle, body, footer, false);
            }
            InteractionUI.Instance?.Hide();
            return true;
        }

        private void RenderFormulaPageToUI()
        {
            if (_chemicalTaskUI == null) return;
            if (_openFormulaPage == 0)
            {
                BuildAssembledFormulaTexts(out string title, out string subtitle, out string body, out string footer);
                _chemicalTaskUI.ShowFormula(this, _openFormulaTexture, title, subtitle, body, footer, false);
                return;
            }

            BuildFormulaSheetTexts(_openFormulaPage, out string title2, out string subtitle2, out string body2, out string footer2);
            _chemicalTaskUI.ShowFormula(this, _openFormulaTexture, title2, subtitle2, body2, footer2, _openFormulaCanCollect);
        }

        private Texture2D ResolvePageTexture(int pageNumber)
        {
            return _openFormulaTexture;
        }

        public void BuildAssembledFormulaTexts(
            out string headerTitle,
            out string sectionHeading,
            out string mainBody,
            out string footerNote)
        {
            EnsureOfflineInitialized();
            FormulaTextBuilder.BuildAssembled(CaptureFormulaTextSnapshot(), out headerTitle, out sectionHeading, out mainBody, out footerNote);
        }

        /// <summary>
        /// Tạo nội dung động cho 3 mảnh giấy công thức (Guided Hint) khớp 100% với thông số máy của trận.
        /// </summary>
        public void BuildFormulaSheetTexts(
            int pageNumber,
            out string headerTitle,
            out string sectionHeading,
            out string mainBody,
            out string footerNote)
        {
            EnsureOfflineInitialized();
            FormulaTextBuilder.BuildSheet(CaptureFormulaTextSnapshot(), pageNumber, out headerTitle, out sectionHeading, out mainBody, out footerNote);
        }

        public string BuildCompactHintSummary()
        {
            return FormulaTextBuilder.BuildCompact(CaptureFormulaTextSnapshot());
        }

        private FormulaTextBuilder.Snapshot CaptureFormulaTextSnapshot()
        {
            return new FormulaTextBuilder.Snapshot
            {
                CapA = CapA,
                CapB = CapB,
                CapC = CapC,
                CurA = CurA,
                CurB = CurB,
                CurC = CurC,
                TargetC = TargetC,
                MaxPours = MaxPours,
                MinPours = MinPours,
                SpareVialsLeft = SpareVialsLeft,
                PoursUsed = PoursUsed,
                CurrentTemp = CurrentTemp,
                StartTemp = StartTemp,
                HighVec = HighVec,
                MidVec = MidVec,
                LowVec = LowVec,
                MaxThermalMoves = MaxThermalMoves,
                ReadPage1 = _readFirstPage,
                ReadPage2 = _readSecondPage,
                ReadPage3 = _readThirdPage,
                HoldsFragment1 = LocalPlayerHoldsFragment(1),
                HoldsFragment2 = LocalPlayerHoldsFragment(2),
                HoldsFragment3 = LocalPlayerHoldsFragment(3),
                HasFormulaUnlocked = HasFormulaUnlocked
            };
        }

        /// <summary>Called after inventory combine succeeds.</summary>
        public void UnlockFormulaThermalFromAssemble()
        {
        }

        private static bool LocalPlayerHoldsFragment(int pageNumber)
        {
            PlayerState local = PlayerState.FindLocalPlayer();
            InventoryManager inv = local != null ? local.GetComponent<InventoryManager>() : null;
            if (inv == null) return false;
            return inv.HasItem(Mg4FormulaItems.FragmentId(pageNumber))
                   || inv.HasItem(Mg4FormulaItems.Complete);
        }

        public void MarkPageRead(int number)
        {
            if (number == 1) _readFirstPage = true;
            if (number == 2) _readSecondPage = true;
            if (number == 3) _readThirdPage = true;
        }

        // ── Bước 3: Điều nhiệt 3 khoang (HIGH / MID / LOW) ────────────────

        public void PressThermalButton(int buttonIndex)
        {
            if (!_isOpen || _isFormulaView || buttonIndex < 0 || buttonIndex > 2) return;
            RequestThermalPress(buttonIndex);
        }

        public void ResetThermal()
        {
            if (!_isOpen || _isFormulaView) return;
            RequestResetThermal();
        }

        private void RequestThermalPress(int buttonIndex)
        {
            if (!IsNetworkValid)
            {
                ApplyThermalPressOnAuthority(null, buttonIndex);
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }
            if (_localPlayer != null && _localPlayer.Object != null)
                RPC_RequestThermalPress(_localPlayer.Object.Id, buttonIndex);
        }

        private void RequestResetThermal()
        {
            if (!IsNetworkValid)
            {
                ApplyResetThermalOnAuthority();
                _feedback = "Đã đưa 3 khoang về nhiệt độ khởi điểm.";
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }
            if (_localPlayer != null && _localPlayer.Object != null)
                RPC_RequestResetThermal(_localPlayer.Object.Id);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestThermalPress(NetworkId playerId, int buttonIndex, RpcInfo info = default)
        {
            if (IsComplete || IsCoolingDown) return;
            if (!TrySurvivorAtStation(playerId, info, out PlayerController player)) return;
            ApplyThermalPressOnAuthority(player, buttonIndex);
        }

        private void ApplyThermalPressOnAuthority(PlayerController player, int buttonIndex)
        {
            if (SynthesisStage != StageThermalControl) return;
            if (IsThermalSettling || IsComplete) return;
            if (buttonIndex < 0 || buttonIndex > 2) return;

            Vector3Int delta = buttonIndex == 0 ? HighVec : buttonIndex == 1 ? MidVec : LowVec;
            Vector3Int next = CurrentTemp + delta;
            ThermalMovesUsed++;

            // Kiểm tra vượt biên [0, 80] -> hỏng mẫu, về giá trị đầu, mất 1 lần thử
            if (!VaccineSynthesisPuzzle.IsWithinThermalBounds(next))
            {
                HandleThermalAttemptFailed(player, $"Nhiệt độ vượt ngưỡng an toàn [0..80] ({next.x} / {next.y} / {next.z})! Hỏng mẫu, mất 1 lần thử.");
                return;
            }

            CurrentTemp = next;

            // Đạt đích (50, 50, 50) → phase ổn định trước khi trao vaccine (tránh kết thúc giật).
            if (CurrentTemp.x == VaccineSynthesisPuzzle.ThermalTarget
                && CurrentTemp.y == VaccineSynthesisPuzzle.ThermalTarget
                && CurrentTemp.z == VaccineSynthesisPuzzle.ThermalTarget)
            {
                BeginThermalSettle(player != null ? player : _localPlayer);
                return;
            }

            // Quá số lượt bấm tối đa mà chưa về (50, 50, 50)
            if (ThermalMovesUsed >= MaxThermalMoves)
            {
                HandleThermalAttemptFailed(player, $"Đã hết {MaxThermalMoves} nhịp điều nhiệt mà chưa đạt 50/50/50! Mẫu bị đặt lại, mất 1 lần thử.");
                return;
            }

            _feedback = $"Đã bấm [{ButtonName(buttonIndex)}]: Nhiệt độ 3 khoang hiện tại là {CurrentTemp.x} / {CurrentTemp.y} / {CurrentTemp.z}.";
        }

        private void BeginThermalSettle(PlayerController player)
        {
            float settle = Mathf.Max(0.5f, thermalSettleSeconds);
            _feedback = "Đạt 50/50/50 — mẫu đang ổn định, chuẩn bị xuất Ống Vaccine Gốc…";

            if (!IsNetworkValid)
            {
                _offlineThermalSettling = true;
                _offlineThermalSettleEnd = Time.time + settle;
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }

            ThermalSettling = true;
            ThermalSettlePlayerId = player != null && player.Object != null ? player.Object.Id : default;
            if (Runner != null)
                ThermalSettleTimer = TickTimer.CreateFromSeconds(Runner, settle);
            RPC_NotifyThermalSettling(ThermalSettlePlayerId);
            RefreshChemicalUI(_chemicalTaskUI);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyThermalSettling(NetworkId playerId)
        {
            _feedback = "Đạt 50/50/50 — mẫu đang ổn định, chuẩn bị xuất Ống Vaccine Gốc…";
            RefreshChemicalUI(_chemicalTaskUI);
        }

        private void FinishVaccineSynthesisOnAuthority(PlayerController player)
        {
            CompleteVaccineSynthesis(player);
            _feedback = "Hoàn thành! Ống Vaccine Gốc đã vào tay — mang đi cứu Survivor.";
            if (IsNetworkValid)
                RPC_NotifyVaccineComplete(player != null && player.Object != null ? player.Object.Id : default);
            else
            {
                _pendingCloseUiAt = Time.time + Mathf.Max(0.2f, completeUiHoldSeconds);
                RefreshChemicalUI(_chemicalTaskUI);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyVaccineComplete(NetworkId playerId)
        {
            _feedback = "Hoàn thành! Ống Vaccine Gốc đã vào tay — mang đi cứu Survivor.";
            if (Runner != null && Runner.TryFindObject(playerId, out NetworkObject po))
            {
                PlayerController pc = po.GetComponent<PlayerController>();
                if (pc != null && pc.HasInputAuthority)
                    _pendingCloseUiAt = Time.time + Mathf.Max(0.2f, completeUiHoldSeconds);
            }
            RefreshChemicalUI(_chemicalTaskUI);
        }

        private void HandleThermalAttemptFailed(PlayerController player, string reason)
        {
            CurrentTemp = StartTemp;
            ThermalMovesUsed = 0;
            AttemptsUsed++;
            _feedback = reason;

            if (AttemptsUsed < 3) return;

            // Hết 3 lần thử -> quá nhiệt phát nổ, chờ ổn định
            if (IsNetworkValid && Runner != null)
            {
                RetryTimer = TickTimer.CreateFromSeconds(Runner, retryDelay);
                PlayerState state = player != null ? player.GetComponent<PlayerState>() : null;
                if (state != null) state.ApplyDamageAndDisease(explosionDamage, DiseaseType.None);
                if (player != null) player.ApplyStun(2f);
                RPC_Explosion();
            }
            else
            {
                AttemptsUsed = 0;
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestResetThermal(NetworkId playerId, RpcInfo info = default)
        {
            if (IsComplete || IsCoolingDown) return;
            if (!TrySurvivorAtStation(playerId, info, out _)) return;
            ApplyResetThermalOnAuthority();
        }

        private void ApplyResetThermalOnAuthority()
        {
            if (SynthesisStage != StageThermalControl || IsThermalSettling || IsComplete) return;
            CurrentTemp = StartTemp;
            ThermalMovesUsed = 0;
        }

        private void CompleteVaccineSynthesis(PlayerController player)
        {
            if (IsComplete) return;
            IsComplete = true;
            ThermalSettling = false;
            ThermalSettleTimer = TickTimer.None;
            _offlineThermalSettling = false;
            SynthesisStage = StageCompleted;
            IsSabotaged = false;

            InventoryManager inventory = player != null ? player.Inventory : null;
            bool addedToToolbar = inventory != null && inventory.AddItemToToolbarAndSelect(vaccineItemId);
            VaccineAddedToToolbar = addedToToolbar;

            if (!addedToToolbar && vaccinePickupPrefab != null && IsNetworkValid && Runner != null)
                Runner.Spawn(vaccinePickupPrefab, GetStationTop() + Vector3.up * 0.2f, Quaternion.identity);

            _task?.ReportComplete();
        }

        public static string ButtonName(int buttonIndex)
        {
            return buttonIndex switch
            {
                0 => "HIGH",
                1 => "MID",
                2 => "LOW",
                _ => "?"
            };
        }
    }
}
