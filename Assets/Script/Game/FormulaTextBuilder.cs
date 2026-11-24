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

            headerTitle = "CÔNG THỨC TỔNG HỢP VACCINE (BẢN CHUẨN)";
            sectionHeading = "Tài liệu đã ghép đủ 3 lớp phim.";
            mainBody =
                $"<b>1. ĐONG DUNG DỊCH (3 LỌ A / B / C)</b>\n" +
                $"• Dung tích: A = <b>{data.CapA} ml</b> | B = <b>{data.CapB} ml</b> | C = <b>{data.CapC} ml</b>\n" +
                $"• Mục tiêu Lọ C: <b>{data.TargetC} ml</b> (tối đa <b>{data.MaxPours}</b> lần rót)\n\n" +
                $"<b>2. NẠP MẪU VÀO POD</b>\n" +
                $"• Gắn ống Vaccine gần hoàn thiện vào máy điều nhiệt trước khi chỉnh.\n\n" +
                $"<b>3. ĐIỀU NHIỆT 3 KHOANG → 50 / 50 / 50 °C</b>\n" +
                $"• Nhiệt ban đầu: <b>{data.StartTemp.x} / {data.StartTemp.y} / {data.StartTemp.z} °C</b> (giới hạn <b>{data.MaxThermalMoves}</b> bước, giữ trong 0–80 °C)\n" +
                $"• HIGH: <b>{Fmt(data.HighVec.x)} / {Fmt(data.HighVec.y)} / {Fmt(data.HighVec.z)}</b>\n" +
                $"• MID:  <b>{Fmt(data.MidVec.x)} / {Fmt(data.MidVec.y)} / {Fmt(data.MidVec.z)}</b>\n" +
                $"• LOW:  <b>{Fmt(data.LowVec.x)} / {Fmt(data.LowVec.y)} / {Fmt(data.LowVec.z)}</b>";
            footerNote = "Bản chuẩn đã mở khóa đầy đủ thông số pha chế và điều nhiệt.";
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
                headerTitle = "MẢNH 01/03";
                sectionHeading = "Ghi chú tay. Không ký tên.";
                mainBody =
                    "Ba bình. Không vạch.\n\n" +
                    "Đổ từ bình này sang bình kia cho đến khi một bên cạn,\n" +
                    "hoặc bên kia không nhận thêm được nữa.\n\n" +
                    "Thứ cần giữ lại nằm ở <b>bình cuối</b>.\n" +
                    "Đừng tìm con số trên tờ này. Không có.";
                footerNote = "Mép giấy bị nhàu. Phần còn lại không nằm ở đây.";
            }
            else if (pageNumber == 2)
            {
                headerTitle = "MẢNH 02/03";
                sectionHeading = "Mẩu giấy cháy một góc.";
                mainBody =
                    "Ba nút. Mỗi lần chạm, <b>cả ba khoang cùng động</b>.\n\n" +
                    "Có chữ viết bên lề, gần như bị xóa:\n" +
                    "đừng để khoang nào tụt dưới <b>không</b>,\n" +
                    "cũng đừng để nó vượt quá <b>tám mươi</b>.\n\n" +
                    "Dòng kế tiếp bị xé mất.";
                footerNote = "Người viết không để lại nút nào cộng bao nhiêu.";
            }
            else
            {
                headerTitle = "MẢNH 03/03";
                sectionHeading = "Dòng cuối của một cuốn sổ.";
                mainBody =
                    "Ba khoang phải gặp nhau.\n" +
                    "Cùng một mức. <b>Năm mươi.</b>\n\n" +
                    "Trước đó, đặt thứ gần xong vào máy.\n" +
                    "Rồi mới chạm vào nút.\n\n" +
                    "Không có thứ tự. Người viết đã bỏ đi.";
                footerNote = "Ba mảnh không nằm cạnh nhau. Tự ghép lấy.";
            }
        }

        public static string BuildVialGuidedHint(Snapshot data, int maxHintSteps)
        {
            if (!VaccineSynthesisPuzzle.SolveVial(data.CapA, data.CapB, data.CapC, data.CapA, 0, 0, data.TargetC,
                    out List<VaccineSynthesisPuzzle.VialStep> path) || path.Count == 0)
            {
                return "   Hãy rót từ Lọ A sang Lọ C, sau đó san qua Lọ B.";
            }

            int count = Mathf.Min(maxHintSteps, path.Count);
            var sb = new StringBuilder();
            for (int i = 0; i < count; i++)
            {
                VaccineSynthesisPuzzle.VialStep step = path[i];
                sb.Append($"   {i + 1}) Rót <b>Lọ {VaccineSynthesisPuzzle.VialName(step.From)} → Lọ {VaccineSynthesisPuzzle.VialName(step.To)}</b> ");
                sb.Append($"<i>(thành {step.AfterA} / {step.AfterB} / {step.AfterC} ml)</i>");
                if (i < count - 1) sb.Append('\n');
            }
            if (path.Count > count)
                sb.Append($"\n   <i>... (còn {path.Count - count} bước nữa là Lọ C đạt đúng {data.TargetC} ml)</i>");
            return sb.ToString();
        }

        public static string BuildCompact(Snapshot data)
        {
            string hint1 = (data.ReadPage1 || data.HoldsFragment1)
                ? "<b>[Mảnh 1]:</b> Đã có. Chuột phải trong túi để đọc lại."
                : "<b>[Mảnh 1]:</b> <i>Chưa nhặt. Gợi ý về cách đong.</i>";

            string hint2 = (data.ReadPage2 || data.HoldsFragment2)
                ? "<b>[Mảnh 2]:</b> Đã có. Chuột phải trong túi để đọc lại."
                : "<b>[Mảnh 2]:</b> <i>Chưa nhặt. Gợi ý về nút nhiệt.</i>";

            string hint3 = (data.ReadPage3 || data.HoldsFragment3)
                ? "<b>[Mảnh 3]:</b> Đã có. Chuột phải trong túi để đọc lại."
                : "<b>[Mảnh 3]:</b> <color=#B83227>Chưa nhặt. Gợi ý về đích nhiệt.</color>";

            return $"{hint1}\n{hint2}\n{hint3}";
        }

        public static string BuildInlineVialHint(Snapshot data)
        {
            if (!VaccineSynthesisPuzzle.SolveVial(data.CapA, data.CapB, data.CapC, data.CurA, data.CurB, data.CurC, data.TargetC,
                    out List<VaccineSynthesisPuzzle.VialStep> fromNow) || fromNow.Count == 0)
            {
                return data.CurC == data.TargetC ? "Đã đạt chuẩn!" : string.Empty;
            }

            int show = Mathf.Min(2, fromNow.Count);
            string steps = "";
            for (int i = 0; i < show; i++)
            {
                if (i > 0) steps += " → ";
                steps += $"{VaccineSynthesisPuzzle.VialName(fromNow[i].From)}→{VaccineSynthesisPuzzle.VialName(fromNow[i].To)}";
            }
            return $"Gợi ý tiếp: <b>{steps}</b> (còn {fromNow.Count} bước)";
        }
    }
}
