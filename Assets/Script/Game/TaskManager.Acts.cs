using System;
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
        [Networked] public NetworkId ActiveEvacTabletNetworkId { get; set; }
        [Networked] public PlayerRef QuizTabletHolderPlayerRef { get; set; }
        [Networked] public int QuizAnsweredBitmask { get; set; } // Bitmask lưu các câu đã trả lời (10 câu = bit 0..9)
        [Networked] public int QuizCorrectBitmask { get; set; }  // Bitmask lưu các câu trả lời đúng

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
            ActiveEvacTabletNetworkId = default;
            QuizTabletHolderPlayerRef = PlayerRef.None;
            QuizAnsweredBitmask = 0;
            QuizCorrectBitmask = 0;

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
                    ActiveEvacTabletNetworkId = spawnedObj.Id;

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
                        TriggerInfectedWin("Hết 15 giây lên máy bay! Trực thăng đã cất cánh rút lui.");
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

            // 2. Bắt buộc người đang giữ Quiz Tablet là Survivor còn sống và đang đứng trong vùng sơ tán hình tròn
            if (QuizTabletHolderPlayerRef == PlayerRef.None)
            {
                return false; // Chưa có ai nhặt hoặc người nhặt đã chết/biến đổi
            }

            return activeHelipad.IsPlayerInZone(QuizTabletHolderPlayerRef);
        }

        // Đáp án chuẩn cố định của bộ 10 câu hỏi Offline Fallback (khớp 100% với ApiManager.Quiz.cs)
        private static readonly int[] AuthoritativeOfflineQuizAnswers = new int[10] { 0, 1, 2, 1, 1, 1, 2, 2, 1, 3 };

        /// <summary>
        /// Xử lý câu trả lời Quiz từ Client trên StateAuthority:
        /// - Xác minh người gửi là Survivor còn sống và đang sở hữu Quiz Tablet.
        /// - Chống RPC trùng lặp bằng bitmask.
        /// - Xác minh đáp án dựa trên nguồn chuẩn của StateAuthority (không tin cậy client).
        /// - Điều chỉnh EvacDefenseTimer: Đúng -10s, Sai +10s (chặn âm).
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SubmitQuizAnswer(int questionIndex, int selectedOption, RpcInfo info = default)
        {
            if (!HasStateAuthority || CurrentAct != MatchAct.Evacuation) return;

            // 1. Chỉ chấp nhận RPC trong giai đoạn phòng thủ (DefendingZone)
            if (CurrentEvacState != EvacSubState.DefendingZone)
            {
                Debug.LogWarning($"[TaskManager] Từ chối Quiz RPC: Giai đoạn hiện tại là {CurrentEvacState}, không phải DefendingZone!");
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

            // 3. Xác minh index câu hỏi hợp lệ (0..9)
            if (questionIndex < 0 || questionIndex >= AuthoritativeOfflineQuizAnswers.Length)
            {
                Debug.LogWarning($"[TaskManager] Từ chối Quiz RPC: questionIndex={questionIndex} nằm ngoài phạm vi 0..9!");
                return;
            }

            // 4. Xác minh thứ tự câu hỏi (In-Order Verification):
            // Chỉ chấp nhận câu hỏi đúng lượt tiếp theo theo trạng thái bitmask của StateAuthority.
            // Nếu các câu trước chưa hoàn thành hoặc câu này đã hoàn thành -> Từ chối ngay lập tức.
            int expectedQuestionIndex = 0;
            while (expectedQuestionIndex < AuthoritativeOfflineQuizAnswers.Length && 
                   (QuizAnsweredBitmask & (1 << expectedQuestionIndex)) != 0)
            {
                expectedQuestionIndex++;
            }

            // Nếu toàn bộ 10 câu đã được trả lời, từ chối mọi submission tiếp theo
            if (expectedQuestionIndex >= AuthoritativeOfflineQuizAnswers.Length)
            {
                Debug.LogWarning("[TaskManager] Từ chối Quiz RPC: Toàn bộ 10 câu hỏi của phiên Quiz Sơ Tán đã hoàn thành!");
                return;
            }

            if (questionIndex != expectedQuestionIndex)
            {
                Debug.LogWarning($"[TaskManager] Từ chối Quiz RPC sai thứ tự: StateAuthority đang chờ câu {expectedQuestionIndex}, nhưng client gửi câu {questionIndex}!");
                return;
            }

            // 5. Xác minh selectedOption hợp lệ (-1 là timeout, 0..3 là 4 đáp án A/B/C/D)
            if (selectedOption < -1 || selectedOption > 3)
            {
                Debug.LogWarning($"[TaskManager] Từ chối Quiz RPC: selectedOption={selectedOption} không hợp lệ (-1..3)!");
                return;
            }

            int mask = (1 << questionIndex);
            QuizAnsweredBitmask |= mask;

            // 6. Xác minh đáp án độc lập từ nguồn chuẩn của StateAuthority
            int authoritativeCorrect = AuthoritativeOfflineQuizAnswers[questionIndex];
            bool isCorrect = (selectedOption >= 0 && selectedOption == authoritativeCorrect);
            if (isCorrect)
            {
                QuizCorrectBitmask |= mask;
                EvacDefenseTimer = Mathf.Max(0f, EvacDefenseTimer - 10f);
                Debug.Log($"<color=#00FFA3>[TaskManager] Quiz Câu {questionIndex + 1} ĐÚNG! Giảm 10s thời gian phòng thủ -> Còn {EvacDefenseTimer:F1}s.</color>");
            }
            else
            {
                EvacDefenseTimer += 10f;
                Debug.Log($"<color=#FF5555>[TaskManager] Quiz Câu {questionIndex + 1} SAI (chọn {selectedOption}, chuẩn là {authoritativeCorrect})! Tăng 10s thời gian phòng thủ -> Còn {EvacDefenseTimer:F1}s.</color>");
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

