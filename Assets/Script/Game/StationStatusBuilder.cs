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
            public int EmptyPhialsInserted;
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
            public int EmptyPhialsInserted;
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
            if (data.IsComplete) return "Master Vaccine Complete";

            if (data.IsInfected)
            {
                if (data.HasTask && !data.TaskActive) return string.Empty;
                if (data.InfectedStunned) return string.Empty;
                if (data.SabotageCoolingDown)
                    return $"Sabotage on cooldown ({data.SabotageCooldownSeconds}s)";
                return "Hold [E] Sabotage Synthesis Station (+15 EXP)";
            }

            if (data.HasTask && !data.TaskActive)
                return "Lab Bench — Act 3 (Vaccine Synthesis) required";

            if (data.ShowEmptyPhialPrompt)
            {
                return data.EmptyPhialsInInventory > 0
                    ? $"[E] Lab Bench — Deposit Empty Phial ({data.EmptyPhialsInserted}/{ChemicalMixingStation.RequiredEmptyPhials})"
                    : $"[E] Lab Bench — Need Empty Phials ({data.EmptyPhialsInserted}/{ChemicalMixingStation.RequiredEmptyPhials} deposited)";
            }

            return data.Stage switch
            {
                ChemicalMixingStation.StageVialMeasuring => $"[E] Lab Bench — Step 1: Measure solution ({data.CurC}/{data.TargetC} ml)",
                ChemicalMixingStation.StageVialReadyToInsert => data.PreparedVialExported
                    ? $"[E] Lab Bench — Retrieved {ChemicalMixingStation.NearStableDisplayName} (take to picpod2)"
                    : $"[E] Lab Bench — Retrieve {ChemicalMixingStation.NearStableDisplayName} (take to picpod2)",
                ChemicalMixingStation.StageThermalControl => "[E] Lab Bench (Sample exported — use picpod2 for thermal control)",
                _ => "[E] Lab Bench — Synthesize Master Vaccine"
            };
        }

        public static string BuildStatus(StatusSnapshot data)
        {
            if (data.IsComplete)
            {
                return data.VaccineInToolbar
                    ? "✅ Master Vaccine added to toolbar! Head to Evacuation Zone."
                    : "✅ Master Vaccine completed! Check toolbar and proceed to Evacuation Zone.";
            }

            if (data.IsCoolingDown)
                return $"⚠ Overheat explosion! Waiting for chamber stabilization ({data.CooldownSeconds}s).";

            if (data.IsSabotaged)
            {
                string chamberNote = data.SabotagedChamberIndex >= 0
                    ? $" (Chamber {data.SabotagedChamberIndex + 1} thermal drift)"
                    : string.Empty;
                return $"⚠ WARNING: Station sabotaged by Infected{chamberNote}! Check temperature or clear warning.";
            }

            if (data.IsThermalSettling)
                return $"Temperatures at 50/50/50 — stabilizing vaccine sample… ({data.SettleSeconds}s)";

            if (!string.IsNullOrEmpty(data.Feedback))
                return data.Feedback;

            if (!data.EmptyPhialsLoaded && data.Stage <= ChemicalMixingStation.StageVialReadyToInsert)
            {
                return data.EmptyPhialsInInventory > 0
                    ? $"Step 0: Deposit Empty Phials ({data.EmptyPhialsInserted}/{ChemicalMixingStation.RequiredEmptyPhials} on bench · {data.EmptyPhialsInInventory} in inventory)."
                    : $"Step 0: Collect Empty Phials and deposit on bench ({data.EmptyPhialsInserted}/{ChemicalMixingStation.RequiredEmptyPhials} deposited).";
            }

            return data.Stage switch
            {
                ChemicalMixingStation.StageVialMeasuring =>
                    $"Step 1/3 (Lab Bench): Measure Vial C to {data.TargetC} ml and retrieve {ChemicalMixingStation.NearStableDisplayName}. (Pours: {data.PoursUsed}/{data.MaxPours} · Spare vials: {data.SpareVialsLeft})",
                ChemicalMixingStation.StageVialReadyToInsert =>
                    $"Measured exactly {data.TargetC} ml. Retrieve {ChemicalMixingStation.NearStableDisplayName} → take to picpod2 to insert (Step 2).",
                ChemicalMixingStation.StageThermalControl =>
                    $"Step 3/3 (picpod2): HIGH / MID / LOW → 50/50/50. (Moves: {data.ThermalMovesUsed}/{data.MaxThermalMoves} · {UnityEngine.Mathf.Max(0, 3 - data.AttemptsUsed)}/3 attempts left)",
                _ => string.Empty
            };
        }
    }
}
