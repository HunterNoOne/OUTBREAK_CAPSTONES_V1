using Fusion;
using UnityEngine;

namespace Outbreak.Game
{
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

        // ── Sơ Tán Networked States ────────────────────────────────────────
        [Networked] public int SelectedHelipadIndex { get; set; } = -1; // 0: Helipad A, 1: Helipad B
        [Networked] public float EvacDefenseProgress { get; set; } = 0f; // 0 -> 100%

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
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReportVaccineCrafted()
        {
            ReportVaccineCrafted();
        }

        // ── Giai đoạn Sơ Tán (Evacuation) ──────────────────────────────────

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
            if (!HasStateAuthority) return;
            SelectedHelipadIndex = index;
            Debug.Log($"[TaskManager] DCA đã chọn bãi đáp trực thăng: {(index == 0 ? "Helipad Alpha" : "Helipad Beta")}");
        }
    }
}
