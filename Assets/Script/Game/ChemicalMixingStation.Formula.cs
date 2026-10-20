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

        /// <summary>Mỗi mảnh chỉ có một tờ. True khi đã có người nhặt mảnh đó.</summary>
        public bool IsWorldFormulaFragmentTaken(int pageNumber)
        {
            if (pageNumber == 3) return HasCollectedMissingPage;
            if (!CanReadNetworkedState())
            {
                return pageNumber == 1 ? _offlineFormulaPage1Taken
                    : pageNumber == 2 && _offlineFormulaPage2Taken;
            }

            return pageNumber == 1 ? FormulaPage1Taken
                : pageNumber == 2 && FormulaPage2Taken;
        }

        /// <summary>Điều nhiệt chỉ mở cho người đang cầm bản chính thức trong túi.</summary>
        public bool HasFormulaUnlocked =>
            LocalPlayerHasAssembledFormula() || (!IsNetworkValid && _offlineCollectedMissingPage);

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

        private string BuildVialGuidedHint(int maxHintSteps)
        {
            return FormulaTextBuilder.BuildVialGuidedHint(CaptureFormulaTextSnapshot(), maxHintSteps);
        }

        public string BuildCompactHintSummary()
        {
            return FormulaTextBuilder.BuildCompact(CaptureFormulaTextSnapshot());
        }

        private string BuildInlineVialHint()
        {
            return FormulaTextBuilder.BuildInlineVialHint(CaptureFormulaTextSnapshot());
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
                HoldsFragment1 = LocalPlayerHoldsFragment(1),
                HoldsFragment2 = LocalPlayerHoldsFragment(2),
                HoldsFragment3 = LocalPlayerHoldsFragment(3),
                WorldTaken1 = IsWorldFormulaFragmentTaken(1),
                WorldTaken2 = IsWorldFormulaFragmentTaken(2),
                Page3Collected = HasCollectedMissingPage,
                HasFormulaUnlocked = HasFormulaUnlocked
            };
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
            if (inventory.HasItem(itemId) || inventory.HasItem(Mg4FormulaItems.Complete))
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

            InventoryManager inventory = player.Inventory;
            string itemId = Mg4FormulaItems.FragmentId(pageNumber);
            if (inventory == null || string.IsNullOrEmpty(itemId)) return false;
            bool alreadyHeld = inventory.HasItem(itemId);
            if (IsWorldFormulaFragmentTaken(pageNumber) && !alreadyHeld)
                return false;

            Transform pageTransform = null;
            if (pageNumber == 3)
            {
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

            if (inventory.HasItem(Mg4FormulaItems.Complete)) return false;
            if (alreadyHeld) return true;
            if (!inventory.CanAddItem(itemId, 1)) return false;
            if (!inventory.AddItemToToolbarAndSelect(itemId, 1)
                && !inventory.AddItem(itemId, 1)) return false;
            MarkWorldFormulaFragmentTaken(pageNumber);
            if (pageNumber == 3)
            {
                var page3Task = missingPage != null
                    ? (missingPage.GetComponent<GameTaskObject>() ?? missingPage.GetComponentInParent<GameTaskObject>() ?? missingPage.GetComponentInChildren<GameTaskObject>())
                    : null;
                if (page3Task == null)
                {
                    var formulaPage = UnityEngine.Object.FindAnyObjectByType<ChemicalFormulaPage>();
                    page3Task = formulaPage != null
                        ? (formulaPage.GetComponent<GameTaskObject>() ?? formulaPage.GetComponentInParent<GameTaskObject>() ?? formulaPage.GetComponentInChildren<GameTaskObject>())
                        : null;
                }
                page3Task?.ReportComplete();
            }
            else if (pageNumber <= 2 && pageTransform != null)
            {
                var pageTask = pageTransform.GetComponent<GameTaskObject>() ?? pageTransform.GetComponentInParent<GameTaskObject>() ?? pageTransform.GetComponentInChildren<GameTaskObject>();
                pageTask?.ReportComplete();
            }

            if (IsNetworkValid)
                RPC_NotifyFormulaFragmentCollected(player.Object.Id, pageNumber);
            else
                Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                    $"Đã nhặt {Mg4FormulaItems.FragmentDisplayName(pageNumber)} vào túi.");
            if (player.HasInputAuthority)
                HideCollectedFormulaFragment(pageNumber);
            return true;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyFormulaFragmentCollected(NetworkId playerId, int pageNumber)
        {
            HideCollectedFormulaFragment(pageNumber);

            if (Runner == null || !Runner.TryFindObject(playerId, out NetworkObject playerObject))
                return;
            PlayerController player = playerObject.GetComponent<PlayerController>();
            if (player == null || !player.HasInputAuthority) return;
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

        private static void HideCollectedFormulaFragment(int pageNumber)
        {
            MarkFormulaSheetCollectedLocally(pageNumber);
            if (pageNumber == 3) MarkFormulaPageCollectedLocally();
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
                var taskObj = page.GetComponent<GameTaskObject>() ?? page.GetComponentInParent<GameTaskObject>() ?? page.GetComponentInChildren<GameTaskObject>();
                taskObj?.ReportComplete();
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
            if (player == null)
                return !IsNetworkValid && (LocalPlayerHasAssembledFormula() || _offlineCollectedMissingPage);

            InventoryManager inv = player.Inventory;
            return inv != null && inv.HasItem(Mg4FormulaItems.Complete);
        }

        private void MarkWorldFormulaFragmentTaken(int pageNumber)
        {
            if (!IsNetworkValid)
            {
                if (pageNumber == 1) _offlineFormulaPage1Taken = true;
                else if (pageNumber == 2) _offlineFormulaPage2Taken = true;
                else if (pageNumber == 3) _offlineFormulaPage3Taken = true;
                return;
            }

            if (pageNumber == 1) FormulaPage1Taken = true;
            else if (pageNumber == 2) FormulaPage2Taken = true;
            else if (pageNumber == 3) FormulaPage3Taken = true;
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

        public void RequestMissingPage(PlayerController player)
        {
            // Chỉ đánh dấu đã lấy mảnh 3 khỏi map — chưa mở khóa nhiệt (cần KẾT HỢP trong túi).
            if (!IsNetworkValid)
            {
                _offlineFormulaPage3Taken = true;
                FormulaPage3Taken = true;
                return;
            }
            if (player == null || player.Object == null) return;
            RPC_RequestMissingPage(player.Object.Id);
        }

        // ── RPC & Xử lý trên Host (StateAuthority) ────────────────────────

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestMissingPage(NetworkId playerId, RpcInfo info = default)
        {
            if (FormulaPage3Taken || !TryPlayer(playerId, info, out PlayerController player)) return;
            if (missingPage != null && Vector3.Distance(player.transform.position, missingPage.position) > 4.5f) return;
            FormulaPage3Taken = true;
        }
    }
}
