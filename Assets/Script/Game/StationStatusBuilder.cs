namespace Outbreak.Game
{
    /// <summary>Ghép câu trạng thái và prompt của máy điều chế. Không đọc mạng hay túi đồ.</summary>
    public static class StationStatusBuilder
    {
        public struct PromptSnapshot
        {
            public bool IsComplete;
            public bool IsInfected;
            public bool IsDca;
            public bool HasTask;
            public bool TaskActive;
            public bool InfectedStunned;
            public bool SabotageCoolingDown;
            public int SabotageCooldownSeconds;
            public bool ShowEmptyPhialPrompt;
            public int EmptyPhialsInInventory;
            public int Stage;
            public int CurC;
            public int TargetC;
            public bool PreparedVialExported;
        }

        public struct StatusSnapshot
        {
            public bool IsComplete;
            public bool VaccineInToolbar;
            public bool IsDca;
            public bool IsCoolingDown;
            public int CooldownSeconds;
            public bool IsSabotaged;
            public int SabotagedChamberIndex;
            public bool IsThermalSettling;
            public int SettleSeconds;
            public string Feedback;
            public bool EmptyPhialsLoaded;
            public int Stage;
            public int EmptyPhialsInInventory;
            public int TargetC;
            public int PoursUsed;
            public int MaxPours;
            public int SpareVialsLeft;
            public bool HasFormulaUnlocked;
            public int ThermalMovesUsed;
            public int MaxThermalMoves;
            public int AttemptsUsed;
        }

        public static string BuildPrompt(PromptSnapshot data)
        {
            if (data.IsComplete) return "Ống Vaccine Gốc đã hoàn thành";

            if (data.IsInfected)
            {
                if (data.HasTask && !data.TaskActive) return string.Empty;
                if (data.InfectedStunned) return string.Empty;
                if (data.SabotageCoolingDown)
                    return $"Phá máy đang hồi ({data.SabotageCooldownSeconds}s)";
                return "Giữ [E] Phá máy tổng hợp (+15 EXP)";
            }

            if (data.IsDca && !data.ShowEmptyPhialPrompt)
                return "[E] Quan sát máy tổng hợp vaccine (DCA)";

            if (data.HasTask && !data.TaskActive)
                return "Bàn pha chế — Chưa tới Hồi 3 (Điều chế Vaccine), chưa dùng được";

            if (data.ShowEmptyPhialPrompt)
            {
                return data.EmptyPhialsInInventory > 0
                    ? "[E] Bàn pha chế — Đưa lần lượt từng lọ rỗng vào bàn"
                    : $"[E] Bàn pha chế — Cần nhặt 3 lọ rỗng ({data.EmptyPhialsInInventory}/{ChemicalMixingStation.RequiredEmptyPhials})";
            }

            return data.Stage switch
            {
                ChemicalMixingStation.StageVialMeasuring => $"[E] Bàn pha chế — Bước 1: Đong dung dịch ({data.CurC}/{data.TargetC} ml)",
                ChemicalMixingStation.StageVialReadyToInsert => data.PreparedVialExported
                    ? $"[E] Bàn pha chế — Đã lấy {ChemicalMixingStation.NearStableDisplayName} (mang sang picpod2)"
                    : $"[E] Bàn pha chế — Lấy {ChemicalMixingStation.NearStableDisplayName} (mang sang picpod2)",
                ChemicalMixingStation.StageThermalControl => "[E] Bàn pha chế (Đã xuất ống — dùng máy picpod2 để điều nhiệt)",
                _ => "[E] Bàn pha chế — Pha Chế Ống Vaccine Gốc"
            };
        }

        public static string BuildStatus(StatusSnapshot data)
        {
            if (data.IsComplete)
            {
                return data.VaccineInToolbar
                    ? "✅ Đã nhận Ống Vaccine Gốc vào thanh công cụ! Hãy tiến ra Điểm Sơ Tán."
                    : "✅ Ống Vaccine Gốc đã hoàn thành! Kiểm tra toolbar và ra Điểm Sơ Tán.";
            }

            if (data.IsDca)
                return "Chế độ quan sát DCA: Hãy hỗ trợ đọc công thức và khóa cửa phòng đông lạnh bảo vệ Survivor.";

            if (data.IsCoolingDown)
                return $"⚠ Quá nhiệt phát nổ! Chờ máy ổn định ({data.CooldownSeconds}s) để thử lại.";

            if (data.IsSabotaged)
            {
                string chamberNote = data.SabotagedChamberIndex >= 0
                    ? $" (Khoang {data.SabotagedChamberIndex + 1} bị lệch nhiệt)"
                    : string.Empty;
                return $"⚠ CẢNH BÁO: Máy vừa bị Infected đập phá{chamberNote}! Hãy kiểm tra lại nhiệt độ hoặc bấm Khôi Phục.";
            }

            if (data.IsThermalSettling)
                return $"Nhiệt đạt 50/50/50 — đang ổn định mẫu vaccine… ({data.SettleSeconds}s)";

            if (!string.IsNullOrEmpty(data.Feedback))
                return data.Feedback;

            if (!data.EmptyPhialsLoaded && data.Stage <= ChemicalMixingStation.StageVialReadyToInsert)
            {
                return data.EmptyPhialsInInventory > 0
                    ? "Bước 0: Đưa lần lượt từng lọ rỗng vào bàn. Mỗi lần đưa, lọ đó mất khỏi túi."
                    : $"Bước 0: Nhặt 3 lọ rỗng cạnh bàn ({data.EmptyPhialsInInventory}/{ChemicalMixingStation.RequiredEmptyPhials}) rồi đưa lần lượt vào bàn.";
            }

            return data.Stage switch
            {
                ChemicalMixingStation.StageVialMeasuring =>
                    $"Bước 1/3 (Bàn lab): Đong Lọ C đúng {data.TargetC} ml rồi lấy {ChemicalMixingStation.NearStableDisplayName}. (Lượt rót: {data.PoursUsed}/{data.MaxPours} · Lọ dự phòng: {data.SpareVialsLeft})",
                ChemicalMixingStation.StageVialReadyToInsert =>
                    $"Đã đong đúng {data.TargetC} ml. Lấy {ChemicalMixingStation.NearStableDisplayName} → mang sang picpod2 để gắn (Bước 2).",
                ChemicalMixingStation.StageThermalControl =>
                    $"Bước 3/3 (picpod2): HIGH / MID / LOW → 50/50/50. (Lượt: {data.ThermalMovesUsed}/{data.MaxThermalMoves} · Còn {UnityEngine.Mathf.Max(0, 3 - data.AttemptsUsed)}/3 lần thử)",
                _ => string.Empty
            };
        }
    }
}
