using System;
using System.Collections;
using System.Collections.Generic;
using Fusion;
using UnityEngine;
using OUTBREAK.Game;
using Outbreak.Inventory;

namespace Outbreak.Game
{
    public enum EvacSubState
    {
        None = 0,
        ChoosingHelipad = 1,   // Chờ DCA chọn bãi đáp (30s timeout)
        InboundToHelipad = 2,  // Chờ mang Vaccine tới khu vực bãi đáp
        DefendingZone = 3,     // Đang giữ bãi đáp (120s đếm ngược)
        BoardingWindow = 4,    // Trực thăng hạ cánh (15s để lên máy bay)
        EvacSuccess = 5,       // Sơ tán thành công (Survivor Thắng)
        EvacFailed = 6         // Sơ tán thất bại (Infected Thắng)
    }

    /// <summary>
    /// Quản lý các mục tiêu theo Hồi cốt truyện (Act Narrative Objectives) & Giai đoạn Sơ tán (Evacuation).
    /// Tách biệt từ TaskManager theo nguyên lý Single Responsibility Principle (SRP).
    /// </summary>
    public partial class TaskManager
    {
        // ── Hồi 2 Networked States ─────────────────────────────────────────
        [Networked] public NetworkBool IsColdStorageAnalyzed { get; set; }
        [Networked] public NetworkBool IsFinalDocsCollected { get; set; }

        // ── Hồi 3 Networked State ──────────────────────────────────────────
        [Networked] public NetworkBool IsVaccineCrafted { get; set; }

        // ── Sơ Tán Configuration & Networked States ────────────────────────
        [Header("Evacuation Configurations (GDD 7.0)")]
        [SerializeField] private float evacChoiceDuration = 30f;    // DCA có 30s để chọn bãi đáp
        [SerializeField] private float evacDefenseDuration = 120f;  // 120s phòng thủ giữ bãi đáp
        [SerializeField] private float evacBoardingDuration = 15f;  // 15s trực thăng mở cửa cho người lên

        public float TotalDefenseDuration => evacDefenseDuration;
        public float TotalChoiceDuration => evacChoiceDuration;
        public float TotalBoardingDuration => evacBoardingDuration;

        [Networked] public EvacSubState CurrentEvacState { get; set; } = EvacSubState.None;
        [Networked] public int SelectedHelipadIndex { get; set; } = -1; // -1: Chưa chọn, 0: Alpha (Cổng Tây), 1: Beta (Cổng Đông)
        [Networked] public float EvacDefenseProgress { get; set; } = 0f; // 0 -> 100%
        [Networked] public float EvacChoiceTimer { get; set; } = 30f;
        [Networked] public float EvacDefenseTimer { get; set; } = 120f;
        [Networked] public float EvacBoardingTimer { get; set; } = 15f;
        [Networked] public NetworkBool IsEvacContested { get; set; }
        [Networked] public NetworkBool IsVaccineInZone { get; set; }

        // ── Quiz Tablet Networked Ownership & State ────────────────────────
        [Networked] public NetworkBool HasSpawnedEvacTablet { get; set; }
        [Networked] public PlayerRef QuizTabletHolderPlayerRef { get; set; }
        [Networked] public int EvacQuizTotalAnswered { get; set; }
        [Networked] public int EvacQuizTotalCorrect { get; set; }

        // Pool câu hỏi Evacuation Quiz (preload 30 câu từ Backend trên Host và đồng bộ tới mọi Client)
        private readonly List<QuizQuestionData> _evacQuizPool = new List<QuizQuestionData>();
        private bool _evacQuizPoolReady = false;
        private bool _evacQuizPoolSyncedFromHost = false;
        private Coroutine _broadcastQuizCoroutine;

        public int EvacQuizPoolCount
        {
            get
            {
                EnsureEvacQuizPoolFallback();
                return _evacQuizPool.Count;
            }
        }

        public QuizQuestionData GetEvacQuizQuestion(int submissionIndex)
        {
            EnsureEvacQuizPoolFallback();
            if (_evacQuizPool.Count == 0) return null;

            int safeIndex = ((submissionIndex % _evacQuizPool.Count) + _evacQuizPool.Count) % _evacQuizPool.Count;
            var q = _evacQuizPool[safeIndex];
            if (q != null) return q;

            // Trường hợp hiếm khi Client đang nhận RPC giữa chừng: fallback câu offline tương ứng
            var offline = ApiManager.GetOfflineQuizSession()?.questions;
            if (offline != null && offline.Length > 0)
            {
                return offline[safeIndex % offline.Length];
            }

            return null;
        }

        private void EnsureEvacQuizPoolFallback()
        {
            if (_evacQuizPool.Count > 0) return;

            var offline = ApiManager.GetOfflineQuizSession();
            if (offline?.questions == null) return;

            foreach (var q in offline.questions)
            {
                if (q != null) _evacQuizPool.Add(q);
            }
        }

        private IEnumerator PreloadEvacQuizPoolRoutine()
        {
            QuizSessionData session = null;

            if (ApiManager.Instance != null)
            {
                var task = ApiManager.Instance.GetQuizSessionAsync("", true, 30);
                while (!task.IsCompleted)
                {
                    if (this == null || Object == null || !Object.IsValid) yield break;
                    yield return null;
                }

                if (!task.IsFaulted && !task.IsCanceled)
                {
                    session = task.Result;
                }
                else if (task.Exception != null)
                {
                    Debug.LogWarning($"[TaskManager] Preload Evac Quiz failed: {task.Exception.GetBaseException().Message}");
                }
            }

            if (session == null || session.questions == null || session.questions.Length == 0)
            {
                session = ApiManager.GetOfflineQuizSession();
            }

            _evacQuizPool.Clear();
            if (session?.questions != null)
            {
                foreach (var q in session.questions)
                {
                    if (q != null) _evacQuizPool.Add(q);
                }
            }

            EnsureEvacQuizPoolFallback();
            _evacQuizPoolReady = true;
            Debug.Log($"<color=#00FFA3>[TaskManager] Preloaded {_evacQuizPool.Count} Evacuation Quiz questions (AI={session != null && session.aiGenerated}).</color>");

            StartBroadcastEvacQuizPool();
        }

        private void StartBroadcastEvacQuizPool()
        {
            if (!HasStateAuthority || !_evacQuizPoolReady || Object == null || !Object.IsValid) return;

            if (_broadcastQuizCoroutine != null)
            {
                StopCoroutine(_broadcastQuizCoroutine);
            }
            _broadcastQuizCoroutine = StartCoroutine(BroadcastEvacQuizPoolRoutine());
        }

        private IEnumerator BroadcastEvacQuizPoolRoutine()
        {
            if (!HasStateAuthority || Object == null || !Object.IsValid) yield break;

            int total = _evacQuizPool.Count;
            for (int i = 0; i < total; i++)
            {
                if (this == null || Object == null || !Object.IsValid || !HasStateAuthority) yield break;

                var q = _evacQuizPool[i];
                if (q == null) continue;

                string question = q.question ?? string.Empty;
                if (question.Length > 200) question = question.Substring(0, 200);

                string opt0 = (q.options != null && q.options.Length > 0 && q.options[0] != null) ? q.options[0] : string.Empty;
                string opt1 = (q.options != null && q.options.Length > 1 && q.options[1] != null) ? q.options[1] : string.Empty;
                string opt2 = (q.options != null && q.options.Length > 2 && q.options[2] != null) ? q.options[2] : string.Empty;
                string opt3 = (q.options != null && q.options.Length > 3 && q.options[3] != null) ? q.options[3] : string.Empty;
                if (opt0.Length > 80) opt0 = opt0.Substring(0, 80);
                if (opt1.Length > 80) opt1 = opt1.Substring(0, 80);
                if (opt2.Length > 80) opt2 = opt2.Substring(0, 80);
                if (opt3.Length > 80) opt3 = opt3.Substring(0, 80);

                string explanation = q.explanation ?? string.Empty;
                if (explanation.Length > 200) explanation = explanation.Substring(0, 200);

                // Tách nhỏ thành 3 RPC riêng biệt để không bao giờ vượt giới hạn 512 bytes payload của Photon Fusion
                RPC_SyncEvacQuizQuestion(
                    i,
                    total,
                    question,
                    q.correctIndex);

                RPC_SyncEvacQuizOptions(
                    i,
                    opt0,
                    opt1,
                    opt2,
                    opt3);

                RPC_SyncEvacQuizExplanation(
                    i,
                    explanation);

                // Chia nhỏ 1 câu/frame để phân tán tải tick RPC của Fusion mượt mà
                yield return null;
            }

            _broadcastQuizCoroutine = null;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestEvacQuizPoolSync()
        {
            if (!HasStateAuthority) return;
            if (_evacQuizPoolReady)
            {
                StartBroadcastEvacQuizPool();
            }
        }

        private void EnsureEvacPoolSlot(int index, int totalCount)
        {
            if (totalCount <= 0 || index < 0 || index >= totalCount) return;

            if (!_evacQuizPoolSyncedFromHost || _evacQuizPool.Count != totalCount)
            {
                _evacQuizPool.Clear();
                for (int i = 0; i < totalCount; i++)
                {
                    _evacQuizPool.Add(null);
                }
                _evacQuizPoolSyncedFromHost = true;
            }

            if (_evacQuizPool[index] == null)
            {
                _evacQuizPool[index] = new QuizQuestionData
                {
                    contentId = $"evac_{index:D3}",
                    question = string.Empty,
                    options = new string[] { string.Empty, string.Empty, string.Empty, string.Empty },
                    correctIndex = 0,
                    explanation = string.Empty,
                    category = "evacuation"
                };
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SyncEvacQuizQuestion(
            int index,
            int totalCount,
            string question,
            int correctIndex)
        {
            // Host đã có sẵn _evacQuizPool gốc
            if (HasStateAuthority) return;

            EnsureEvacPoolSlot(index, totalCount);
            if (index >= 0 && index < _evacQuizPool.Count && _evacQuizPool[index] != null)
            {
                _evacQuizPool[index].question = question ?? string.Empty;
                _evacQuizPool[index].correctIndex = correctIndex;
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SyncEvacQuizOptions(
            int index,
            string opt0,
            string opt1,
            string opt2,
            string opt3)
        {
            if (HasStateAuthority) return;

            if (index >= 0 && index < _evacQuizPool.Count && _evacQuizPool[index] != null)
            {
                _evacQuizPool[index].options = new[]
                {
                    opt0 ?? string.Empty,
                    opt1 ?? string.Empty,
                    opt2 ?? string.Empty,
                    opt3 ?? string.Empty
                };
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SyncEvacQuizExplanation(
            int index,
            string explanation)
        {
            if (HasStateAuthority) return;

            if (index >= 0 && index < _evacQuizPool.Count && _evacQuizPool[index] != null)
            {
                _evacQuizPool[index].explanation = explanation ?? string.Empty;
            }
        }

        // Static Events để UI / SFX / FX bắt tín hiệu tức thì
        public static event Action<EvacSubState> OnEvacStateChanged;
        public static event Action<int> OnHelipadSelected;
        public static event Action<bool> OnEvacContestedChanged;

        // ── Hồi 2: Báo cáo mục tiêu ────────────────────────────────────────

        public void ReportColdStorageAnalyzed()
        {
            if (!HasStateAuthority)
            {
                RPC_ReportColdStorageAnalyzed();
                return;
            }

            IsColdStorageAnalyzed = true;
            Debug.Log("[TaskManager] Đã hoàn thành Task Phân Tích Mẫu Virus (Phòng Đông Lạnh)!");
            CheckAct2Completion();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReportColdStorageAnalyzed()
        {
            ReportColdStorageAnalyzed();
        }

        public void ReportFinalDocsCollected()
        {
            if (!HasStateAuthority)
            {
                RPC_ReportFinalDocsCollected();
                return;
            }

            IsFinalDocsCollected = true;
            Debug.Log("[TaskManager] Đã thu thập Tài Liệu Cuối & Trang Bị (Phòng Kỹ Thuật)!");
            CheckAct2Completion();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReportFinalDocsCollected()
        {
            ReportFinalDocsCollected();
        }

        private void CheckAct2Completion()
        {
            if (CurrentAct == MatchAct.Act2_Labs && AreAllMandatoryTasksDoneForCurrentAct())
            {
                AdvanceToAct(MatchAct.Act3_Vaccine);
            }
        }

        // ── Hồi 3: Báo cáo chế tạo Vaccine ─────────────────────────────────

        public void ReportVaccineCrafted()
        {
            if (!HasStateAuthority)
            {
                RPC_ReportVaccineCrafted();
                return;
            }

            IsVaccineCrafted = true;
            Debug.Log("[TaskManager] Đã điều chế thành công Mẫu Vaccine Hoàn Chỉnh!");
            AdvanceToAct(MatchAct.Evacuation);
            StartEvacuationPhase();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReportVaccineCrafted()
        {
            ReportVaccineCrafted();
        }

        // ── Giai đoạn Sơ Tán (Evacuation) ──────────────────────────────────

        public void StartEvacuationPhase()
        {
            if (!HasStateAuthority) return;

            CurrentEvacState = EvacSubState.ChoosingHelipad;
            EvacChoiceTimer = evacChoiceDuration;
            EvacDefenseTimer = evacDefenseDuration;
            EvacBoardingTimer = evacBoardingDuration;
            EvacDefenseProgress = 0f;
            IsEvacContested = false;
            IsVaccineInZone = false;
            SelectedHelipadIndex = -1;
            HasSpawnedEvacTablet = false;
            QuizTabletHolderPlayerRef = PlayerRef.None;
            EvacQuizTotalAnswered = 0;
            EvacQuizTotalCorrect = 0;

            if (_evacQuizPoolReady)
            {
                StartBroadcastEvacQuizPool();
            }

            Debug.Log($"<color=#00FFA3>[TaskManager] === BẮT ĐẦU GIAI ĐOẠN SƠ TÁN! === DCA có {evacChoiceDuration}s để chọn bãi đáp Alpha / Beta.</color>");
            OnEvacStateChanged?.Invoke(CurrentEvacState);
        }

        public void AddEvacDefenseProgress(float amount)
        {
            if (!HasStateAuthority) return;

            EvacDefenseProgress = Mathf.Clamp(EvacDefenseProgress + amount, 0f, 100f);
            if (EvacDefenseProgress >= 100f && !IsGameWon)
            {
                TriggerGameWin();
            }
        }

        public void SetSelectedHelipad(int index)
        {
            if (!HasStateAuthority)
            {
                RPC_SetSelectedHelipad(index);
                return;
            }

            if (SelectedHelipadIndex != -1) return; // Đã chọn rồi

            SelectedHelipadIndex = Mathf.Clamp(index, 0, 1);
            CurrentEvacState = EvacSubState.InboundToHelipad;
            Debug.Log($"<color=#00FFA3>[TaskManager] BÃI ĐÁP TRỰC THĂNG ĐÃ CHỌN: {(SelectedHelipadIndex == 0 ? "Helipad Alpha (Cổng Tây)" : "Helipad Beta (Cổng Đông)")}!</color>");
            
            // Spawn Quiz Tablet tại bãi đáp được chọn (chỉ 1 lần duy nhất)
            SpawnEvacuationQuizTablet(SelectedHelipadIndex);

            OnHelipadSelected?.Invoke(SelectedHelipadIndex);
            OnEvacStateChanged?.Invoke(CurrentEvacState);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SetSelectedHelipad(int index)
        {
            SetSelectedHelipad(index);
        }

        private void SpawnEvacuationQuizTablet(int padIndex)
        {
            if (!HasStateAuthority || HasSpawnedEvacTablet || Runner == null || !Runner.IsRunning) return;

            var helipad = EvacuationHelipad.GetHelipad(padIndex);
            Vector3 spawnPos = helipad != null 
                ? helipad.transform.position + new Vector3(0f, 0.45f, 0f)
                : (padIndex == 0 ? new Vector3(-73.98859f, 0.55f, -48.147827f) : new Vector3(-71.75f, 0.55f, 5.61f));

            ItemDatabase itemDb = null;
            var allInvs = FindObjectsByType<InventoryManager>(FindObjectsSortMode.None);
            foreach (var inv in allInvs)
            {
                if (inv != null && inv.itemDatabase != null)
                {
                    itemDb = inv.itemDatabase;
                    break;
                }
            }

            var tabletData = itemDb != null ? itemDb.GetById("item_evac_quiz_tablet") : null;
            if (tabletData == null || tabletData.dropPrefab == null)
            {
                // Fallback nạp qua dropPrefab của item_dca_tablet nếu chưa gán
                var dcaData = itemDb != null ? itemDb.GetById("item_dca_tablet") : null;
                if (dcaData != null)
                {
                    tabletData = dcaData;
                }
            }

            if (tabletData != null && tabletData.dropPrefab != null)
            {
                NetworkObject spawnedObj = Runner.Spawn(
                    tabletData.dropPrefab,
                    spawnPos,
                    Quaternion.identity,
                    inputAuthority: null);

                if (spawnedObj != null)
                {
                    HasSpawnedEvacTablet = true;

                    var pickup = spawnedObj.GetComponent<Outbreak.Interaction.ItemPickupInteractable>();
                    if (pickup != null)
                    {
                        pickup.InitFromInventory("item_evac_quiz_tablet", 1, tabletData, 100);
                    }
                    Debug.Log($"<color=#00FFA3>[TaskManager] Đã spawn Quiz Tablet sơ tán tại bãi {padIndex} (Pos: {spawnPos})!</color>");
                }
            }
            else
            {
                Debug.LogWarning("[TaskManager] Không tìm thấy ItemData hoặc dropPrefab để spawn item_evac_quiz_tablet!");
            }
        }

        public void TickEvacuationNetwork()
        {
            if (!HasStateAuthority || CurrentAct != MatchAct.Evacuation || IsGameWon || IsGameLost) return;

            float dt = Runner.DeltaTime;

            // Định kỳ quét người đang sở hữu Quiz Tablet trong trận
            UpdateQuizTabletHolder();

            switch (CurrentEvacState)
            {
                case EvacSubState.None:
                    StartEvacuationPhase();
                    break;

                case EvacSubState.ChoosingHelipad:
                    EvacChoiceTimer -= dt;
                    if (EvacChoiceTimer <= 0f)
                    {
                        int randomHelipad = UnityEngine.Random.Range(0, 2); // Chọn ngẫu nhiên 0 (Alpha - Cổng Tây) hoặc 1 (Beta - Cổng Đông)
                        Debug.LogWarning($"[TaskManager] Hết 30s DCA không chọn! Host Failsafe: Tự động kích hoạt ngẫu nhiên {(randomHelipad == 0 ? "Helipad Alpha (Cổng Tây)" : "Helipad Beta (Cổng Đông)")}.");
                        SetSelectedHelipad(randomHelipad);
                    }
                    break;

                case EvacSubState.InboundToHelipad:
                    // Chờ đưa Vaccine vào bãi đáp
                    if (IsVaccineInZone)
                    {
                        CurrentEvacState = EvacSubState.DefendingZone;
                        Debug.Log("<color=#00FFA3>[TaskManager] Vaccine đã tới Bãi đáp! Bắt đầu đếm ngược 120s phòng thủ.</color>");
                        OnEvacStateChanged?.Invoke(CurrentEvacState);
                    }
                    break;

                case EvacSubState.DefendingZone:
                    // Quy tắc 1: Nếu Vaccine rời khỏi khu vực -> TẠM DỪNG (Pause) đồng hồ phòng thủ
                    if (!IsVaccineInZone)
                    {
                        break;
                    }

                    // Quy tắc 2: Infected tranh chấp KHÔNG làm dừng đồng hồ phòng thủ nếu Vaccine vẫn trong vùng
                    // (Loại bỏ `if (IsEvacContested) break;` theo phê duyệt gameplay)

                    // Có Vaccine trong vùng -> Đồng hồ phòng thủ tiếp tục chạy
                    EvacDefenseTimer -= dt;
                    if (EvacDefenseTimer < 0f) EvacDefenseTimer = 0f;

                    EvacDefenseProgress = Mathf.Clamp01(1f - (EvacDefenseTimer / Mathf.Max(1f, evacDefenseDuration))) * 100f;

                    if (EvacDefenseTimer <= 0f)
                    {
                        CurrentEvacState = EvacSubState.BoardingWindow;
                        EvacBoardingTimer = evacBoardingDuration;
                        Debug.Log("<color=#00FFA3>[TaskManager] === PHÒNG THỦ HOÀN TẤT! === Trực thăng đã hạ cánh! 15s để lên máy bay!</color>");
                        OnEvacStateChanged?.Invoke(CurrentEvacState);
                    }
                    break;

                case EvacSubState.BoardingWindow:
                    EvacBoardingTimer -= dt;
                    if (EvacBoardingTimer < 0f) EvacBoardingTimer = 0f;

                    // Kiểm tra điều kiện thắng:
                    // 1. Vaccine trong vùng tròn
                    // 2. Người giữ Quiz Tablet là Survivor còn sống và đang đứng trong vùng tròn
                    if (CheckCanExtractSurvivor())
                    {
                        CurrentEvacState = EvacSubState.EvacSuccess;
                        OnEvacStateChanged?.Invoke(CurrentEvacState);
                        TriggerGameWin();
                        break;
                    }

                    // Hết 15s mà không đủ điều kiện lên trực thăng -> Thua
                    if (EvacBoardingTimer <= 0f)
                    {
                        CurrentEvacState = EvacSubState.EvacFailed;
                        OnEvacStateChanged?.Invoke(CurrentEvacState);
                        TriggerInfectedWin("15-second boarding time expired! The helicopter has departed.", Outbreak.Game.MatchEndReason.TimeUp);
                    }
                    break;
            }
        }

        /// <summary>
        /// Cập nhật người chơi hiện đang sở hữu Quiz Tablet trong Inventory.
        /// </summary>
        private void UpdateQuizTabletHolder()
        {
            var allInvs = FindObjectsByType<Outbreak.Inventory.InventoryManager>(FindObjectsSortMode.None);
            PlayerRef currentHolder = PlayerRef.None;

            foreach (var inv in allInvs)
            {
                if (inv != null && inv.Object != null && inv.Object.IsValid)
                {
                    if (inv.HasItem("item_evac_quiz_tablet"))
                    {
                        var ps = inv.GetComponent<PlayerState>() ?? inv.GetComponentInChildren<PlayerState>();
                        // Chỉ Survivor hoặc DCA còn sống mới được tính là người sở hữu hợp lệ
                        if (ps != null && (ps.IsSurvivor || ps.IsDCA) && !ps.IsInfected && !ps.IsIncapacitated)
                        {
                            currentHolder = inv.Object.InputAuthority;
                            break;
                        }
                    }
                }
            }

            if (QuizTabletHolderPlayerRef != currentHolder)
            {
                QuizTabletHolderPlayerRef = currentHolder;
            }
        }

        private bool CheckCanExtractSurvivor()
        {
            // Tìm bãi đáp đang được chọn
            var activeHelipad = EvacuationHelipad.GetHelipad(SelectedHelipadIndex);
            if (activeHelipad == null)
            {
                foreach (var pad in EvacuationHelipad.AllHelipads)
                {
                    if (pad != null) { activeHelipad = pad; break; }
                }
            }

            if (activeHelipad == null) return false;

            // 1. Bắt buộc có Vaccine hợp lệ trong vùng sơ tán
            if (!activeHelipad.HasExtractableSurvivor())
            {
                return false;
            }

            // 2. Chấp nhận Quiz Tablet nếu:
            // (a) Người đang giữ Quiz Tablet là Survivor còn sống và đang đứng trong vùng sơ tán hình tròn, HOẶC
            // (b) Quiz Tablet đang nằm trên mặt đất bên trong vùng sơ tán hình tròn (HasExtractableSurvivor đã xác nhận có Survivor sống trong vùng)
            if (QuizTabletHolderPlayerRef != PlayerRef.None && activeHelipad.IsPlayerInZone(QuizTabletHolderPlayerRef))
            {
                return true;
            }

            var allPickups = FindObjectsByType<Outbreak.Interaction.ItemPickupInteractable>(FindObjectsSortMode.None);
            foreach (var pickup in allPickups)
            {
                if (pickup == null || !pickup.gameObject.activeInHierarchy) continue;
                if (string.Equals(pickup.ItemId, "item_evac_quiz_tablet", StringComparison.OrdinalIgnoreCase) &&
                    activeHelipad.IsPositionInCircularZone(pickup.transform.position))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Xử lý câu trả lời Quiz từ Client trên StateAuthority:
        /// - Xác minh người gửi là Survivor còn sống và đang sở hữu Quiz Tablet.
        /// - Xác minh submissionIndex == EvacQuizTotalAnswered (đúng thứ tự, chống trùng lặp, hỗ trợ lặp vòng vô hạn qua pool 30 câu).
        /// - Xác minh đáp án dựa trên pool câu hỏi của StateAuthority (không tin cậy client).
        /// - Điều chỉnh EvacDefenseTimer: Đúng -10s (chặn âm), Sai/Timeout +10s (giới hạn tối đa 1.5x evacDefenseDuration).
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SubmitQuizAnswer(int submissionIndex, int selectedOption, RpcInfo info = default)
        {
            if (!HasStateAuthority || CurrentAct != MatchAct.Evacuation) return;

            // 1. Chỉ chấp nhận RPC trong giai đoạn phòng thủ (DefendingZone)
            if (CurrentEvacState != EvacSubState.DefendingZone)
            {
                Debug.LogWarning($"[TaskManager] Từ chối Quiz RPC: Giai đoạn hiện tại là {CurrentEvacState}, không phải DefendingZone!");
                return;
            }

            if (!IsVaccineInZone)
            {
                Debug.LogWarning("[TaskManager] Từ chối Quiz RPC: Vaccine và Survivor/DCA không ở trong bãi đáp.");
                return;
            }

            // 2. Xác minh quyền sở hữu: Người gửi RPC phải là người đang sở hữu Quiz Tablet
            // Lưu ý trong Fusion: Khi Host/Server tự gọi RPC trên chính máy mình, info.Source có thể là PlayerRef.None.
            // Trong trường hợp info.Source == PlayerRef.None, người gửi chính là LocalPlayer (Host / Single Player).
            PlayerRef senderPlayer = (info.Source == PlayerRef.None && Runner != null) ? Runner.LocalPlayer : info.Source;
            if (QuizTabletHolderPlayerRef == PlayerRef.None || (senderPlayer != QuizTabletHolderPlayerRef && info.Source != QuizTabletHolderPlayerRef))
            {
                Debug.LogWarning($"[TaskManager] Từ chối Quiz RPC: {info.Source} (Resolved: {senderPlayer}) không phải là người sở hữu Quiz Tablet (Holder: {QuizTabletHolderPlayerRef})!");
                return;
            }

            // 3. Xác minh thứ tự câu hỏi (In-Order Verification, chống trùng lặp, hỗ trợ lặp vòng sau 30 câu)
            if (submissionIndex != EvacQuizTotalAnswered)
            {
                Debug.LogWarning($"[TaskManager] Từ chối Quiz RPC sai thứ tự: StateAuthority đang chờ submissionIndex={EvacQuizTotalAnswered}, nhưng client gửi {submissionIndex}!");
                return;
            }

            // 4. Xác minh selectedOption hợp lệ (-1 là timeout, 0..3 là 4 đáp án A/B/C/D)
            if (selectedOption < -1 || selectedOption > 3)
            {
                Debug.LogWarning($"[TaskManager] Từ chối Quiz RPC: selectedOption={selectedOption} không hợp lệ (-1..3)!");
                return;
            }

            var question = GetEvacQuizQuestion(submissionIndex);
            if (question == null)
            {
                Debug.LogWarning($"[TaskManager] Từ chối Quiz RPC: Không tìm thấy câu hỏi cho submissionIndex={submissionIndex}!");
                return;
            }

            // 5. Ghi nhận lượt trả lời và kiểm tra đáp án độc lập trên StateAuthority
            EvacQuizTotalAnswered++;

            int authoritativeCorrect = question.correctIndex;
            bool isCorrect = (selectedOption >= 0 && selectedOption == authoritativeCorrect);
            MatchStatsTracker.GetOrCreate().RecordQuizAnswer(senderPlayer, isCorrect);
            if (isCorrect)
            {
                EvacQuizTotalCorrect++;
                EvacDefenseTimer = Mathf.Max(0f, EvacDefenseTimer - 10f);
                Debug.Log($"<color=#00FFA3>[TaskManager] Quiz lượt #{submissionIndex + 1} ĐÚNG! Giảm 10s thời gian phòng thủ -> Còn {EvacDefenseTimer:F1}s.</color>");
            }
            else
            {
                EvacDefenseTimer = Mathf.Min(evacDefenseDuration * 1.5f, EvacDefenseTimer + 10f);
                Debug.Log($"<color=#FF5555>[TaskManager] Quiz lượt #{submissionIndex + 1} SAI (chọn {selectedOption}, chuẩn là {authoritativeCorrect})! Tăng 10s thời gian phòng thủ -> Còn {EvacDefenseTimer:F1}s.</color>");
            }

            // Cập nhật lại thanh tiến trình phòng thủ
            EvacDefenseProgress = Mathf.Clamp01(1f - (EvacDefenseTimer / Mathf.Max(1f, evacDefenseDuration))) * 100f;
        }

        public void ReportVaccineInZone(bool inZone)
        {
            if (!HasStateAuthority) return;
            IsVaccineInZone = inZone;
        }

        public void ReportEvacContested(bool isContested)
        {
            if (!HasStateAuthority) return;
            if (IsEvacContested != isContested)
            {
                IsEvacContested = isContested;
                OnEvacContestedChanged?.Invoke(isContested);
            }
        }
    }
}

