using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Outbreak.Game
{
    /// <summary>Ghép chữ phiếu MG4 từ số liệu đã chụp. Không đọc mạng, không tìm người chơi.</summary>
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
            static string Fmt(int v) => v >= 0 ? $"+{v}" : v.ToString();

            headerTitle = "VACCINE SYNTHESIS FORMULA (OFFICIAL)";
            sectionHeading = "Document assembled from all 3 film layers.";
            mainBody =
                $"<b>1. MEASURE SOLUTION (3 VIALS A / B / C)</b>\n" +
                $"• Capacity: A = <b>{data.CapA} ml</b> | B = <b>{data.CapB} ml</b> | C = <b>{data.CapC} ml</b>\n" +
                $"• Vial C Target: <b>{data.TargetC} ml</b> (max <b>{data.MaxPours}</b> pours)\n\n" +
                $"<b>2. INSERT SAMPLE INTO POD</b>\n" +
                $"• Insert semi-synthesized vaccine into thermal chamber before calibrating.\n\n" +
                $"<b>3. CALIBRATE 3 CHAMBERS → 50 / 50 / 50 °C</b>\n" +
                $"• Initial Temp: <b>{data.StartTemp.x} / {data.StartTemp.y} / {data.StartTemp.z} °C</b> (limit <b>{data.MaxThermalMoves}</b> steps, keep within 0–80 °C)\n" +
                $"• HIGH: <b>{Fmt(data.HighVec.x)} / {Fmt(data.HighVec.y)} / {Fmt(data.HighVec.z)}</b>\n" +
                $"• MID:  <b>{Fmt(data.MidVec.x)} / {Fmt(data.MidVec.y)} / {Fmt(data.MidVec.z)}</b>\n" +
                $"• LOW:  <b>{Fmt(data.LowVec.x)} / {Fmt(data.LowVec.y)} / {Fmt(data.LowVec.z)}</b>";
            footerNote = "Official formula unlocks all mixing and thermal calibration parameters.";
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
                    "Three vials. No scale markings.\n\n" +
                    "Pour from one vial to another until one empties,\n" +
                    "or the other cannot take any more.\n\n" +
                    "What you need to keep is in the <b>last vial</b>.\n" +
                    "Do not look for numbers on this sheet. None here.";
                footerNote = "Edges crumpled. The rest is elsewhere.";
            }
            else if (pageNumber == 2)
            {
                headerTitle = "FRAGMENT 02/03";
                sectionHeading = "Scrap of paper, corner burned.";
                mainBody =
                    "Three buttons. Each press <b>moves all three chambers</b>.\n\n" +
                    "Marginalia, almost erased:\n" +
                    "do not let any chamber drop below <b>zero</b>,\n" +
                    "nor exceed <b>eighty</b>.\n\n" +
                    "Next line torn away.";
                footerNote = "The author left no numbers on button values.";
            }
            else
            {
                headerTitle = "FRAGMENT 03/03";
                sectionHeading = "Last page of a logbook.";
                mainBody =
                    "All three chambers must meet.\n" +
                    "At the exact same level. <b>Fifty.</b>\n\n" +
                    "Before that, place the semi-synthesized sample into the machine.\n" +
                    "Only then touch the buttons.\n\n" +
                    "No set order. The author has left.";
                footerNote = "Three fragments scattered. Assemble them yourself.";
            }
        }

        public static string BuildVialGuidedHint(Snapshot data, int maxHintSteps)
        {
            if (!VaccineSynthesisPuzzle.SolveVial(data.CapA, data.CapB, data.CapC, data.CapA, 0, 0, data.TargetC,
                    out List<VaccineSynthesisPuzzle.VialStep> path) || path.Count == 0)
            {
                return "   Pour from Vial A into Vial C, then transfer into Vial B.";
            }

            int count = Mathf.Min(maxHintSteps, path.Count);
            var sb = new StringBuilder();
            for (int i = 0; i < count; i++)
            {
                VaccineSynthesisPuzzle.VialStep step = path[i];
                sb.Append($"   {i + 1}) Pour <b>Vial {VaccineSynthesisPuzzle.VialName(step.From)} → Vial {VaccineSynthesisPuzzle.VialName(step.To)}</b> ");
                sb.Append($"<i>(yields {step.AfterA} / {step.AfterB} / {step.AfterC} ml)</i>");
                if (i < count - 1) sb.Append('\n');
            }
            if (path.Count > count)
                sb.Append($"\n   <i>... ({path.Count - count} steps left until Vial C reaches {data.TargetC} ml)</i>");
            return sb.ToString();
        }

        public static string BuildCompact(Snapshot data)
        {
            string hint1 = (data.ReadPage1 || data.HoldsFragment1)
                ? "<b>[Fragment 1]:</b> Collected. Right-click in bag to read."
                : "<b>[Fragment 1]:</b> <i>Not collected. Hints on measuring.</i>";

            string hint2 = (data.ReadPage2 || data.HoldsFragment2)
                ? "<b>[Fragment 2]:</b> Collected. Right-click in bag to read."
                : "<b>[Fragment 2]:</b> <i>Not collected. Hints on thermal buttons.</i>";

            string hint3 = (data.ReadPage3 || data.HoldsFragment3)
                ? "<b>[Fragment 3]:</b> Collected. Right-click in bag to read."
                : "<b>[Fragment 3]:</b> <color=#B83227>Not collected. Hints on thermal target.</color>";

            return $"{hint1}\n{hint2}\n{hint3}";
        }

        public static string BuildInlineVialHint(Snapshot data)
        {
            if (!VaccineSynthesisPuzzle.SolveVial(data.CapA, data.CapB, data.CapC, data.CurA, data.CurB, data.CurC, data.TargetC,
                    out List<VaccineSynthesisPuzzle.VialStep> fromNow) || fromNow.Count == 0)
            {
                return data.CurC == data.TargetC ? "Standard reached!" : string.Empty;
            }

            int show = Mathf.Min(2, fromNow.Count);
            string steps = "";
            for (int i = 0; i < show; i++)
            {
                if (i > 0) steps += " → ";
                steps += $"{VaccineSynthesisPuzzle.VialName(fromNow[i].From)}→{VaccineSynthesisPuzzle.VialName(fromNow[i].To)}";
            }
            return $"Next hint: <b>{steps}</b> ({fromNow.Count} steps left)";
        }
    }
}
