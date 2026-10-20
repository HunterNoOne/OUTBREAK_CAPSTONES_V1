using System;
using Fusion;
using UnityEngine;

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
            if (IsColdStorageAnalyzed && IsFinalDocsCollected && CurrentAct == MatchAct.Act2_Labs)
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
            
            OnHelipadSelected?.Invoke(SelectedHelipadIndex);
            OnEvacStateChanged?.Invoke(CurrentEvacState);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SetSelectedHelipad(int index)
        {
            SetSelectedHelipad(index);
        }

        public void TickEvacuationNetwork()
        {
            if (!HasStateAuthority || CurrentAct != MatchAct.Evacuation || IsGameWon || IsGameLost) return;

            float dt = Runner.DeltaTime;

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
                    // Quy tắc 1 & 2: Nếu Vaccine rơi ra khỏi khu vực -> Dừng đồng hồ
                    if (!IsVaccineInZone)
                    {
                        break;
                    }

                    // Nếu có Infected trong vùng -> Bị tranh chấp, tạm dừng đồng hồ
                    if (IsEvacContested)
                    {
                        break;
                    }

                    // An toàn và có Vaccine -> Đồng hồ chạy
                    EvacDefenseTimer -= dt;
                    if (EvacDefenseTimer < 0f) EvacDefenseTimer = 0f;

                    EvacDefenseProgress = Mathf.Clamp01(1f - (EvacDefenseTimer / Mathf.Max(1f, evacDefenseDuration))) * 100f;

                    if (EvacDefenseTimer <= 0f)
                    {
                        CurrentEvacState = EvacSubState.BoardingWindow;
                        EvacBoardingTimer = evacBoardingDuration;
                        Debug.Log("<color=#00FFA3>[TaskManager] === PHÒNG THỦ HOÀN TẤT 120S! === Trực thăng đã hạ cánh! 15s để lên máy bay!</color>");
                        OnEvacStateChanged?.Invoke(CurrentEvacState);
                    }
                    break;

                case EvacSubState.BoardingWindow:
                    EvacBoardingTimer -= dt;
                    if (EvacBoardingTimer < 0f) EvacBoardingTimer = 0f;

                    // Kiểm tra điều kiện thắng: Ít nhất 1 Survivor sống mang Vaccine lên trực thăng
                    if (CheckCanExtractSurvivor())
                    {
                        CurrentEvacState = EvacSubState.EvacSuccess;
                        OnEvacStateChanged?.Invoke(CurrentEvacState);
                        TriggerGameWin();
                        break;
                    }

                    // Hết 15s mà không ai lên trực thăng -> Thua
                    if (EvacBoardingTimer <= 0f)
                    {
                        CurrentEvacState = EvacSubState.EvacFailed;
                        OnEvacStateChanged?.Invoke(CurrentEvacState);
                        TriggerInfectedWin("Hết 15 giây lên máy bay! Trực thăng đã cất cánh rút lui.");
                    }
                    break;
            }
        }

        private bool CheckCanExtractSurvivor()
        {
            // Tìm bãi đáp đang được chọn
            var activeHelipad = EvacuationHelipad.GetHelipad(SelectedHelipadIndex);
            if (activeHelipad != null)
            {
                return activeHelipad.HasExtractableSurvivor();
            }

            // Failsafe quét toàn bộ Helipads nếu chưa gán index
            foreach (var pad in EvacuationHelipad.AllHelipads)
            {
                if (pad != null && pad.HasExtractableSurvivor()) return true;
            }
            return false;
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

