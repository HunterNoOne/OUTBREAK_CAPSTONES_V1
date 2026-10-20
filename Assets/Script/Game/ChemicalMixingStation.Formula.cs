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
    /// MG4 — phiếu 3 mảnh, nội dung phiếu, mở khóa điều nhiệt.
    /// </summary>
    public partial class ChemicalMixingStation
    {
        /// <summary>
        /// True after fragment 3 was taken from the world (prop hides).
        /// Safe before NetworkObject spawn.
        /// </summary>
        public bool HasCollectedMissingPage
        {
            get
            {
                if (!IsNetworkValid) return _offlineFormulaPage3Taken || _offlineCollectedMissingPage;
                return FormulaPage3Taken || HasMissingPage;
            }
        }

        /// <summary>Thermal unlocked: assembled official document (team flag) or local player holds it.</summary>
        public bool HasFormulaUnlocked =>
            HasMissingPage || LocalPlayerHasAssembledFormula();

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

        public const string MissingFormulaStationMessage = "Không tìm thấy bàn pha chế để đọc phiếu.";

        /// <summary>Tìm bàn và đóng túi trước khi mở phiếu. Không thấy bàn thì báo một câu.</summary>
        public static bool TryPrepareFormulaRead(out ChemicalMixingStation station)
        {
            station = UnityEngine.Object.FindFirstObjectByType<ChemicalMixingStation>();
            if (station == null)
            {
                Outbreak.UI.ItemToastNotificationUI.ShowNotification(MissingFormulaStationMessage);
                return false;
            }

            Outbreak.UI.InventoryUIManager bag = Outbreak.UI.InventoryUIManager.EnsureInstanceInScene();
            if (bag != null && Outbreak.UI.InventoryUIManager.IsBagOpen)
                bag.CloseBag();
            return true;
        }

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

            RenderFormulaPageToUI();
            InteractionUI.Instance?.Hide();
            return true;
        }

        private int _formulaTextStamp;
        private bool _formulaTextReady;

        private void RenderFormulaPageToUI()
        {
            if (_chemicalTaskUI == null) return;
            int stamp = FormulaTextStamp();
            if (_formulaTextReady && stamp == _formulaTextStamp) return;
            _formulaTextStamp = stamp;
            _formulaTextReady = true;

            if (_openFormulaPage == 0)
            {
                BuildAssembledFormulaTexts(out string title, out string subtitle, out string body, out string footer);
                _chemicalTaskUI.ShowFormula(this, _openFormulaTexture, title, subtitle, body, footer, false);
                return;
            }

            BuildFormulaSheetTexts(_openFormulaPage, out string title2, out string subtitle2, out string body2, out string footer2);
            _chemicalTaskUI.ShowFormula(this, _openFormulaTexture, title2, subtitle2, body2, footer2, _openFormulaCanCollect);
        }

        private int FormulaTextStamp()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + _openFormulaPage;
                hash = hash * 31 + CapA;
                hash = hash * 31 + CapB;
                hash = hash * 31 + CapC;
                hash = hash * 31 + TargetC;
                hash = hash * 31 + MaxPours;
                hash = hash * 31 + MinPours;
                hash = hash * 31 + SpareVialsLeft;
                hash = hash * 31 + MaxThermalMoves;
                hash = hash * 31 + CurrentTemp.GetHashCode();
                hash = hash * 31 + StartTemp.GetHashCode();
                hash = hash * 31 + HighVec.GetHashCode();
                hash = hash * 31 + MidVec.GetHashCode();
                hash = hash * 31 + LowVec.GetHashCode();
                hash = hash * 31 + (HasFormulaUnlocked ? 1 : 0);
                return hash;
            }
        }

        private Texture2D ResolvePageTexture(int pageNumber)
        {
            foreach (ChemicalFormulaSheet sheet in UnityEngine.Object.FindObjectsByType<ChemicalFormulaSheet>(FindObjectsSortMode.None))
            {
                if (sheet != null && sheet.PageNumber == pageNumber && sheet.PageTexture != null)
                    return sheet.PageTexture;
            }

            if (pageNumber == 3)
            {
                ChemicalFormulaPage page = UnityEngine.Object.FindFirstObjectByType<ChemicalFormulaPage>();
                if (page != null && page.PageTexture != null) return page.PageTexture;
            }

            return _openFormulaTexture;
        }

        public void BuildAssembledFormulaTexts(
            out string headerTitle,
            out string sectionHeading,
            out string mainBody,
            out string footerNote)
        {
            BuildFormulaSheetTexts(1, out _, out string s1, out string b1, out _);
            BuildFormulaSheetTexts(2, out _, out string s2, out string b2, out _);
            BuildFormulaSheetTexts(3, out _, out string s3, out string b3, out _);

            headerTitle = "PHIẾU CÔNG THỨC — BẢN CHÍNH THỨC";
            sectionHeading = "ĐÃ KẾT HỢP 3 MẢNH · XEM LẠI TỪ TÚI ĐỒ BẤT CỨ LÚC NÀO";
            mainBody =
                $"<b>═══ PHẦN 1 — ĐONG ═══</b>\n{s1}\n\n{b1}\n\n" +
                $"<b>═══ PHẦN 2 — VECTOR NHIỆT ═══</b>\n{s2}\n\n{b2}\n\n" +
                $"<b>═══ PHẦN 3 — PHÁC ĐỒ ═══</b>\n{s3}\n\n{b3}";
            footerNote = "Gợi ý chỉ có trên phiếu này. Chuột phải / [F] trong túi để xem lại — máy điều chế sẽ không hiện spoiler.";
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

            if (pageNumber == 1)
            {
                headerTitle = "PHIẾU CÔNG THỨC 01/03 — ĐONG DUNG DỊCH";
                sectionHeading = $"MỤC TIÊU: LỌ C CHỨA ĐÚNG {TargetC} ML";

                string hintSteps = BuildVialGuidedHint(3);
                mainBody =
                    $"<b>• Thông số 3 lọ (không có vạch chia):</b>\n" +
                    $"   - <b>Lọ A:</b> {CapA}/{CapA} ml (Đầy ban đầu)\n" +
                    $"   - <b>Lọ B:</b> 0/{CapB} ml (Lọ trung gian)\n" +
                    $"   - <b>Lọ C:</b> 0/{CapC} ml (Cần đong đúng <b><color=#0E5A4A>{TargetC} ml</color></b>)\n\n" +
                    $"<b>• Luật rót:</b> Bấm lọ nguồn → bấm lọ đích. Rót tới khi nguồn cạn hoặc đích đầy.\n" +
                    $"<b>• Giới hạn lượt:</b> Tối đa <b>{MaxPours} lượt</b> (tối thiểu {MinPours} lần rót).\n\n" +
                    $"<b>💡 GỢI Ý 3 BƯỚC RÓT ĐẦU TIÊN:</b>\n{hintSteps}";

                footerNote = "CẢNH BÁO: Bị Infected cắn khi đang đong sẽ làm vỡ Lọ C (còn " + SpareVialsLeft + " lọ dự phòng trên giá).";
            }
            else if (pageNumber == 2)
            {
                headerTitle = "PHIẾU CÔNG THỨC 02/03 — VECTOR ĐIỀU NHIỆT";
                sectionHeading = "BẢNG HIỆU CHUẨN 3 KHOANG (ĐÍCH: 50 / 50 / 50)";

                mainBody =
                    $"<b>• Mỗi nút tác động đồng thời vào cả 3 khoang (Khoang 1 / Khoang 2 / Khoang 3):</b>\n\n" +
                    $"   <color=#B83227><b>[ HIGH ]</b></color>   :   <b>{VaccineSynthesisPuzzle.FormatVector(HighVec)}</b>\n" +
                    $"   <color=#C86D1E><b>[ MID  ]</b></color>   :   <b>{VaccineSynthesisPuzzle.FormatVector(MidVec)}</b>\n" +
                    $"   <color=#16796F><b>[ LOW  ]</b></color>   :   <b>{VaccineSynthesisPuzzle.FormatVector(LowVec)}</b>\n\n" +
                    $"<b>• Ngưỡng an toàn:</b> Mọi khoang phải nằm trong <b>[0 .. 80]</b> ở mọi bước.\n" +
                    $"   Nếu bất kỳ khoang nào <b>< 0</b> hoặc <b>> 80</b> → Hỏng mẫu, về nhiệt độ đầu, mất 1 lần thử (tối đa 3 lần).\n\n" +
                    $"<b>• Lưu ý:</b> Nhặt <b>3 lọ rỗng</b> → lắp vào bàn → đong xong lấy <b>{Mg4EmptyPhialItems.NearStableDisplayName}</b> mang sang <b>picpod2</b>. " +
                    $"Cần <b>kết hợp 3 mảnh phiếu trong túi</b> để mở khóa điều nhiệt.";

                footerNote = "LAB3 / MG4 — Bộ nút có định thức ≠ 0; gắn ống tại picpod2 rồi mới điều nhiệt.";
            }
            else
            {
                headerTitle = "PHIẾU CÔNG THỨC 03/03 — PHÁC ĐỒ TỔNG HỢP";
                sectionHeading = "CÔNG THỨC CÂN BẰNG NHIỆT (50 / 50 / 50)";

                VaccineSynthesisPuzzle.ThermalSolution sol = VaccineSynthesisPuzzle.SolveThermal(
                    CurrentTemp, HighVec, MidVec, LowVec);

                string solutionHint;
                if (sol.Solvable && sol.MinSteps > 0)
                {
                    string firstBtn = sol.ButtonSequence.Count > 0 ? ButtonName(sol.ButtonSequence[0]) : "HIGH";
                    solutionHint =
                        $"<b>• Nhiệt độ 3 khoang hiện tại:</b> <b>({CurrentTemp.x}  |  {CurrentTemp.y}  |  {CurrentTemp.z})</b>\n" +
                        $"<b>• Số nhịp cần bấm:</b> Đúng <b>{sol.MinSteps} nhịp</b> (Giới hạn cho phép: {MaxThermalMoves} lượt)\n\n" +
                        $"<b>💡 TỔ HỢP NÚT CẦN BẤM:</b>\n" +
                        $"   - Nút <color=#B83227><b>HIGH</b></color> :  <b>{sol.HighPresses} lần</b>   ({VaccineSynthesisPuzzle.FormatVector(HighVec)})\n" +
                        $"   - Nút <color=#C86D1E><b>MID</b></color>  :  <b>{sol.MidPresses} lần</b>   ({VaccineSynthesisPuzzle.FormatVector(MidVec)})\n" +
                        $"   - Nút <color=#16796F><b>LOW</b></color>  :  <b>{sol.LowPresses} lần</b>   ({VaccineSynthesisPuzzle.FormatVector(LowVec)})\n\n" +
                        $"<b>• Gợi ý nhịp đầu an toàn:</b> Hãy bấm <b>[{firstBtn}]</b> trước tiên để không vượt ngưỡng [0..80].";
                }
                else if (CurrentTemp == new Vector3Int(50, 50, 50))
                {
                    solutionHint = "<b>• Cả 3 khoang đã đạt chuẩn (50 / 50 / 50)!</b>";
                }
                else
                {
                    VaccineSynthesisPuzzle.ThermalSolution baseSol = VaccineSynthesisPuzzle.SolveThermal(
                        StartTemp, HighVec, MidVec, LowVec);
                    solutionHint =
                        $"<b>• Nhiệt độ gốc:</b> ({StartTemp.x} | {StartTemp.y} | {StartTemp.z})\n" +
                        $"<b>• Tổ hợp gốc ({baseSol.MinSteps} nhịp):</b> HIGH × {baseSol.HighPresses} · MID × {baseSol.MidPresses} · LOW × {baseSol.LowPresses}\n" +
                        $"<i>(Khoang hiện tại đã lệch khỏi quỹ đạo, hãy bấm Đặt Lại Nhiệt trên máy rồi áp dụng tổ hợp trên!)</i>";
                }

                mainBody = solutionHint + "\n\n" +
                    "<b>• Lưu ý:</b> Nếu Infected đập máy làm lệch nhiệt (+5°C), phác đồ này sẽ tự động cập nhật lại số nhịp tương ứng.";

                footerNote = HasFormulaUnlocked
                    ? "ĐÃ CÓ BẢN CHÍNH THỨC — Đã mở khóa Bước 3 (Điều nhiệt) tại picpod2."
                    : "Bấm [NHẶT MẢNH PHIẾU] → đủ 3 mảnh trong túi → Tab → KẾT HỢP thành bản chính thức.";
            }
        }

        private string BuildVialGuidedHint(int maxHintSteps)
        {
            if (!VaccineSynthesisPuzzle.SolveVial(CapA, CapB, CapC, CapA, 0, 0, TargetC,
                    out List<VaccineSynthesisPuzzle.VialStep> path) || path.Count == 0)
            {
                return "   Hãy rót từ Lọ A sang Lọ C, sau đó san qua Lọ B.";
            }

            int count = Mathf.Min(maxHintSteps, path.Count);
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < count; i++)
            {
                var step = path[i];
                sb.Append($"   {i + 1}) Rót <b>Lọ {VaccineSynthesisPuzzle.VialName(step.From)} → Lọ {VaccineSynthesisPuzzle.VialName(step.To)}</b> ");
                sb.Append($"<i>(thành {step.AfterA} / {step.AfterB} / {step.AfterC} ml)</i>");
                if (i < count - 1) sb.Append('\n');
            }
            if (path.Count > count)
                sb.Append($"\n   <i>... (còn {path.Count - count} bước nữa là Lọ C đạt đúng {TargetC} ml)</i>");
            return sb.ToString();
        }

        public string BuildCompactHintSummary()
        {
            // Sau khi có bản chính thức: KHÔNG spoil gợi ý trên máy — buộc xem lại trong túi.
            if (HasFormulaUnlocked)
            {
                return
                    "<b>Bản chính thức đã sẵn sàng.</b>\n" +
                    "Gợi ý đong / vector / nhịp bấm <b>chỉ nằm trên Phiếu Công Thức trong túi</b>.\n" +
                    "<i>Mở túi (Tab) → chuột phải Phiếu Công Thức để xem lại — hãy ghi nhớ rồi quay lại máy.</i>";
            }

            string hint1 = _readFirstPage
                ? $"<b>[Mảnh 1]:</b> Đã nhặt / đọc. Đích Lọ C = <b>{TargetC} ml</b> (xem chi tiết trên mảnh trong túi)."
                : "<b>[Mảnh 1]:</b> <i>Chưa nhặt phiếu đong trên bàn Lab.</i>";

            string hint2 = _readSecondPage
                ? "<b>[Mảnh 2]:</b> Đã nhặt / đọc. Vector HIGH/MID/LOW — xem lại trên mảnh trong túi."
                : "<b>[Mảnh 2]:</b> <i>Chưa nhặt phiếu vector trên bàn Lab.</i>";

            string hint3 = HasCollectedMissingPage
                ? "<b>[Mảnh 3]:</b> Đã nhặt. Mở túi (Tab) → <b>KẾT HỢP</b> 3 mảnh thành bản chính thức."
                : "<b>[Mảnh 3]:</b> <color=#B83227>Chưa nhặt tại SECRET LAB.</color>";

            return $"{hint1}\n{hint2}\n{hint3}";
        }

        public void CollectMissingPage()
        {
            if (!_isOpen || !_isFormulaView || _localPlayer == null) return;
            if (_openFormulaPage != 3 || !_openFormulaCanCollect) return;
            if (!RequestCollectFormulaFragment(_localPlayer, 3)) return;
            _readThirdPage = true;
            CloseLocal();
        }

        public bool RequestCollectFormulaFragment(PlayerController player, int pageNumber)
        {
            if (player == null || !player.HasInputAuthority || pageNumber < 1 || pageNumber > 3)
                return false;
            InventoryManager inventory = player.Inventory;
            string itemId = Mg4FormulaItems.FragmentId(pageNumber);
            if (inventory == null || string.IsNullOrEmpty(itemId)) return false;
            if (Mg4FormulaItems.HoldsFragmentOrComplete(player, pageNumber))
                return true;
            if (!inventory.CanAddItem(itemId, 1))
            {
                Outbreak.UI.ItemToastNotificationUI.ShowNotification("Túi đầy — không thể nhặt mảnh phiếu.");
                return false;
            }

            if (!IsNetworkValid || HasStateAuthority)
            {
                bool collected = TryCollectFormulaFragmentOnAuthority(player, pageNumber);
                if (!collected)
                    Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                        "Không nhặt được mảnh phiếu. Hãy kiểm tra túi và đứng gần tờ giấy.");
                return collected;
            }
            if (player.Object == null) return false;
            RPC_RequestCollectFormulaFragment(player.Object.Id, pageNumber);
            return true;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestCollectFormulaFragment(NetworkId playerId, int pageNumber, RpcInfo info = default)
        {
            if (!TryPlayer(playerId, info, out PlayerController player)) return;
            if (!TryCollectFormulaFragmentOnAuthority(player, pageNumber))
                RPC_NotifyFormulaFragmentCollectFailed(playerId);
        }

        private bool TryCollectFormulaFragmentOnAuthority(PlayerController player, int pageNumber)
        {
            if (player == null || pageNumber < 1 || pageNumber > 3) return false;
            PlayerState state = player.GetComponent<PlayerState>();
            if (state == null || state.IsIncapacitated || (!state.IsSurvivor && !state.IsDCA))
                return false;

            Transform pageTransform = null;
            if (pageNumber == 3)
            {
                if (HasCollectedMissingPage) return false;
                pageTransform = missingPage;
            }
            else
            {
                foreach (ChemicalFormulaSheet sheet in
                         UnityEngine.Object.FindObjectsByType<ChemicalFormulaSheet>(FindObjectsSortMode.None))
                {
                    if (sheet.PageNumber != pageNumber) continue;
                    pageTransform = sheet.transform;
                    break;
                }
            }
            if (pageTransform == null) return false;
            Collider pageCollider = pageTransform.GetComponent<Collider>();
            Vector3 nearest = pageCollider != null && pageCollider.enabled
                ? pageCollider.ClosestPoint(player.transform.position) : pageTransform.position;
            if (Vector3.Distance(player.transform.position, nearest) > (pageNumber == 3 ? 4f : 3.5f))
                return false;

            InventoryManager inventory = player.Inventory;
            string itemId = Mg4FormulaItems.FragmentId(pageNumber);
            if (inventory == null || inventory.HasItem(Mg4FormulaItems.Complete)) return false;
            if (Mg4FormulaItems.HoldsFragmentOrComplete(player, pageNumber)) return true;
            if (!inventory.CanAddItem(itemId, 1)) return false;
            if (!inventory.AddItemToToolbarAndSelect(itemId, 1)
                && !inventory.AddItem(itemId, 1)) return false;
            if (pageNumber == 3)
            {
                if (!IsNetworkValid) _offlineFormulaPage3Taken = true;
                else FormulaPage3Taken = true;

                GameTaskObject page3Task = GameTaskObject.FindOn(missingPage);
                if (page3Task == null)
                    page3Task = GameTaskObject.FindOn(UnityEngine.Object.FindAnyObjectByType<ChemicalFormulaPage>());
                page3Task?.ReportComplete();
            }
            else if (pageNumber <= 2 && pageTransform != null)
            {
                GameTaskObject.FindOn(pageTransform)?.ReportComplete();
            }

            if (IsNetworkValid)
                RPC_NotifyFormulaFragmentCollected(player.Object.Id, pageNumber);
            else
                Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                    $"Đã nhặt {Mg4FormulaItems.FragmentDisplayName(pageNumber)} vào túi.");
            if (player.HasInputAuthority)
            {
                if (pageNumber <= 2) MarkFormulaSheetCollectedLocally(pageNumber);
                else if (pageNumber == 3) MarkFormulaPageCollectedLocally();
            }
            return true;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyFormulaFragmentCollected(NetworkId playerId, int pageNumber)
        {
            if (Runner == null || !Runner.TryFindObject(playerId, out NetworkObject playerObject))
                return;
            PlayerController player = playerObject.GetComponent<PlayerController>();
            if (player == null || !player.HasInputAuthority) return;
            if (pageNumber <= 2) MarkFormulaSheetCollectedLocally(pageNumber);
            else if (pageNumber == 3) MarkFormulaPageCollectedLocally();
            Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                $"Đã nhặt {Mg4FormulaItems.FragmentDisplayName(pageNumber)} vào túi.");
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyFormulaFragmentCollectFailed(NetworkId playerId)
        {
            if (Runner == null || !Runner.TryFindObject(playerId, out NetworkObject playerObject))
                return;
            PlayerController player = playerObject.GetComponent<PlayerController>();
            if (player == null || !player.HasInputAuthority) return;
            Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                "Không nhặt được mảnh phiếu. Hãy kiểm tra túi và đứng gần tờ giấy.");
        }

        private static void MarkFormulaSheetCollectedLocally(int pageNumber)
        {
            foreach (ChemicalFormulaSheet sheet in
                     UnityEngine.Object.FindObjectsByType<ChemicalFormulaSheet>(FindObjectsSortMode.None))
            {
                if (sheet.PageNumber == pageNumber)
                    sheet.MarkCollectedLocally();
            }
        }

        private static void MarkFormulaPageCollectedLocally()
        {
            foreach (ChemicalFormulaPage page in
                     UnityEngine.Object.FindObjectsByType<ChemicalFormulaPage>(FindObjectsSortMode.None))
            {
                GameTaskObject.FindOn(page)?.ReportComplete();
            }
        }

        /// <summary>Called after inventory combine succeeds — unlocks thermal for the match.</summary>
        public void UnlockFormulaThermalFromAssemble()
        {
            if (!IsNetworkValid)
            {
                _offlineCollectedMissingPage = true;
                HasMissingPage = true;
                FormulaPage3Taken = true;
                _offlineFormulaPage3Taken = true;
                return;
            }

            if (HasStateAuthority)
            {
                HasMissingPage = true;
                FormulaPage3Taken = true;
            }
            else if (_localPlayer != null && _localPlayer.Object != null)
            {
                RPC_RequestUnlockFormulaThermal(_localPlayer.Object.Id);
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestUnlockFormulaThermal(NetworkId playerId, RpcInfo info = default)
        {
            if (!TryPlayer(playerId, info, out PlayerController player)) return;
            InventoryManager inv = player.Inventory;
            if (inv == null || !inv.HasItem(Mg4FormulaItems.Complete)) return;
            HasMissingPage = true;
            FormulaPage3Taken = true;
        }

        private bool PlayerHasFormulaAccess(PlayerController player)
        {
            if (HasMissingPage) return true;
            InventoryManager inv = player != null ? player.Inventory : null;
            return inv != null && inv.HasItem(Mg4FormulaItems.Complete);
        }

        public void MarkPageRead(int number)
        {
            if (number == 1) _readFirstPage = true;
            if (number == 2) _readSecondPage = true;
            if (number == 3) _readThirdPage = true;
        }
    }
}
