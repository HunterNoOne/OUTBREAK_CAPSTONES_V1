using UnityEngine;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Service thuần C# xử lý logic tạo mật mã 4 chữ số và kiểm tra tính hợp lệ của mã PIN.
    /// Giúp tách logic nghiệp vụ tính toán ra khỏi vòng đời NetworkBehaviour của cửa.
    /// </summary>
    public static class DoorCodeService
    {
        /// <summary>
        /// Tạo ngẫu nhiên một mã 4 chữ số (từ 0000 đến 9999), tránh trường hợp 4 số trùng nhau (như 0000, 1111...).
        /// </summary>
        public static int GeneratePinCode()
        {
            int d0 = Random.Range(0, 10);
            int d1 = Random.Range(0, 10);
            int d2 = Random.Range(0, 10);
            int d3 = Random.Range(0, 10);

            while (d0 == d1 && d1 == d2 && d2 == d3)
            {
                d3 = Random.Range(0, 10);
            }

            return d0 * 1000 + d1 * 100 + d2 * 10 + d3;
        }

        /// <summary>Độ dài bắt buộc của mật mã số Bio Door.</summary>
        public const int PinCodeLength = 4;

        /// <summary>
        /// Kiểm tra cú pháp chuỗi nhập vào từ Keypad có hợp lệ là số 4 chữ số hay không.
        /// </summary>
        public static bool TryParsePinCode(string inputCode, out int parsedCode)
        {
            parsedCode = -1;
            if (string.IsNullOrEmpty(inputCode)) return false;

            string trimmed = inputCode.Trim();
            if (trimmed.Length != PinCodeLength) return false;

            if (int.TryParse(trimmed, out int code) && code >= 0)
            {
                parsedCode = code;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Thẩm định mã nhập vào với mã hiện tại của cửa.
        /// Hỗ trợ cả so sánh số nguyên và so sánh chuỗi định dạng 4 chữ số ("D4").
        /// </summary>
        public static bool ValidateCode(int inputCode, int targetCode)
        {
            if (inputCode < 0 || targetCode < 0) return false;
            return inputCode == targetCode;
        }

        /// <summary>
        /// Thẩm định chuỗi nhập thô với mã số hiện tại.
        /// </summary>
        public static bool ValidateCode(string inputCode, int targetCode)
        {
            if (string.IsNullOrEmpty(inputCode) || targetCode < 0) return false;
            string trimmed = inputCode.Trim();
            return trimmed == targetCode.ToString("D4");
        }
    }
}
