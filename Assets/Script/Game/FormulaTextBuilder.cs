using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Outbreak.Game
{
    /// <summary>Builds MG4 formula text from a captured snapshot.</summary>
    public static class FormulaTextBuilder
    {
        public struct Snapshot
        {
            public int CapA, CapB, CapC;
            public int CurA, CurB, CurC;
            public int TargetC;
            public int MaxPours, MinPours, SpareVialsLeft, PoursUsed;
            public Vector3Int CurrentTemp, StartTemp, HighVec, MidVec, LowVec;
            public int MaxThermalMoves;
            public bool ReadPage1, ReadPage2, ReadPage3;
            public bool HoldsFragment1, HoldsFragment2, HoldsFragment3;
            public bool HasFormulaUnlocked;
        }

        public static void BuildAssembled(
            Snapshot data,
            out string headerTitle,
            out string sectionHeading,
            out string mainBody,
            out string footerNote)
        {
            string vialStepsText = FormatVialSolution(data.CapA, data.CapB, data.CapC, data.TargetC);
            int searchDepth = Mathf.Max(data.MaxThermalMoves, VaccineSynthesisPuzzle.MaxThermalSearchDepth);
            VaccineSynthesisPuzzle.ThermalSolution thermal = VaccineSynthesisPuzzle.SolveThermal(
                data.StartTemp, data.HighVec, data.MidVec, data.LowVec, searchDepth);
            string thermalStepsText = FormatThermalSolution(thermal, data.MaxThermalMoves);

            headerTitle = "VACCINE SYNTHESIS FORMULA (OFFICIAL)";
            sectionHeading = "All 3 film layers assembled.";
            mainBody =
                $"<b>1. VIAL POURING (A:{data.CapA} / B:{data.CapB} / C:{data.CapC} ml -> Vial C = {data.TargetC} ml)</b>\n" +
                $"{vialStepsText}\n\n" +
                $"<b>2. LOAD VACCINE INTO POD</b>\n" +
                $"- Insert the Near-Stable Vaccine into the thermal pod before calibrating.\n\n" +
                $"<b>3. THERMAL ALIGNMENT ({data.StartTemp.x} / {data.StartTemp.y} / {data.StartTemp.z} C -> 50 / 50 / 50 C)</b>\n" +
                $"{thermalStepsText}";
            footerNote = "Official sheet showing the exact vial pour order and thermal button sequence.";
        }

        private static string FormatVialSolution(int capA, int capB, int capC, int targetC)
        {
            if (!VaccineSynthesisPuzzle.SolveVial(capA, capB, capC, capA, 0, 0, targetC,
                    out List<VaccineSynthesisPuzzle.VialStep> path))
            {
                return "- No valid vial pouring solution found.";
            }

            if (path.Count == 0)
            {
                return "- Vial C already matches the target volume.";
            }

            var sb = new StringBuilder();
            for (int i = 0; i < path.Count; i++)
            {
                VaccineSynthesisPuzzle.VialStep step = path[i];
                sb.Append($"- {i + 1}) <b>{VaccineSynthesisPuzzle.VialName(step.From)} -> {VaccineSynthesisPuzzle.VialName(step.To)}</b> ");
                sb.Append($"({step.AfterA}/{step.AfterB}/{step.AfterC} ml)");
                if (i < path.Count - 1) sb.Append('\n');
            }
            return sb.ToString();
        }

        private static string FormatThermalSolution(VaccineSynthesisPuzzle.ThermalSolution thermal, int maxThermalMoves)
        {
            if (!thermal.Solvable)
            {
                return "- No valid thermal button sequence found.";
            }

            if (thermal.MinSteps == 0 || thermal.ButtonSequence == null || thermal.ButtonSequence.Count == 0)
            {
                return "- All 3 chambers are already at 50 / 50 / 50 C.";
            }

            var sb = new StringBuilder();
            sb.Append("- Sequence: <b>");
            for (int i = 0; i < thermal.ButtonSequence.Count; i++)
            {
                if (i > 0) sb.Append(" -> ");
                sb.Append(ChemicalMixingStation.ButtonName(thermal.ButtonSequence[i]));
            }
            sb.Append("</b>\n");
            sb.Append($"- Total: <b>{thermal.MinSteps}/{maxThermalMoves}</b> steps (HIGH x{thermal.HighPresses} | MID x{thermal.MidPresses} | LOW x{thermal.LowPresses})");
            return sb.ToString();
        }

        public static void BuildSheet(
            Snapshot data,
            int pageNumber,
            out string headerTitle,
            out string sectionHeading,
            out string mainBody,
            out string footerNote)
        {
            if (pageNumber == 1)
            {
                headerTitle = "FRAGMENT 01/03";
                sectionHeading = "Handwritten note. Unsigned.";
                mainBody =
                    "Three vials. No markings.\n\n" +
                    "Pour from one vial to another until one is empty,\n" +
                    "or the other can hold no more.\n\n" +
                    "What you need to keep ends up in the <b>final vial</b>.\n" +
                    "Do not look for numbers on this sheet. There are none.";
                footerNote = "Crumpled edge. The rest is not here.";
            }
            else if (pageNumber == 2)
            {
                headerTitle = "FRAGMENT 02/03";
                sectionHeading = "A scrap of paper with a burned corner.";
                mainBody =
                    "Three buttons. Every press moves <b>all three chambers together</b>.\n\n" +
                    "Faded margin note, nearly erased:\n" +
                    "never let any chamber drop below <b>zero</b>,\n" +
                    "and never let it exceed <b>eighty</b>.\n\n" +
                    "The next line was torn away.";
                footerNote = "The author left no record of each button's exact offset.";
            }
            else
            {
                headerTitle = "FRAGMENT 03/03";
                sectionHeading = "Final line of a lab notebook.";
                mainBody =
                    "All three chambers must meet.\n" +
                    "Same level. <b>Fifty.</b>\n\n" +
                    "First, load the near-stable vial into the pod.\n" +
                    "Only then press the buttons.\n\n" +
                    "No sequence is listed. The author left it out.";
                footerNote = "The three fragments are scattered. Combine them yourself.";
            }
        }

        public static string BuildCompact(Snapshot data)
        {
            string hint1 = (data.ReadPage1 || data.HoldsFragment1)
                ? "<b>[Fragment 1]:</b> Collected. Right-click in bag to read again."
                : "<b>[Fragment 1]:</b> <i>Not found. Clue about vial pouring.</i>";

            string hint2 = (data.ReadPage2 || data.HoldsFragment2)
                ? "<b>[Fragment 2]:</b> Collected. Right-click in bag to read again."
                : "<b>[Fragment 2]:</b> <i>Not found. Clue about thermal buttons.</i>";

            string hint3 = (data.ReadPage3 || data.HoldsFragment3)
                ? "<b>[Fragment 3]:</b> Collected. Right-click in bag to read again."
                : "<b>[Fragment 3]:</b> <color=#B83227>Not found. Clue about target temperature.</color>";

            return $"{hint1}\n{hint2}\n{hint3}";
        }
    }
}
