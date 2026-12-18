using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Outbreak.Api.Services;

public static class PayOsSignatureHelper
{
    public static string CreatePaymentRequestSignature(
        long orderCode,
        int amount,
        string description,
        string cancelUrl,
        string returnUrl,
        string checksumKey)
    {
        string raw = $"amount={amount}&cancelUrl={cancelUrl}&description={description}&orderCode={orderCode}&returnUrl={returnUrl}";
        return ComputeHmacSha256Hex(raw, checksumKey);
    }

    public static bool VerifyWebhookSignature(
        IReadOnlyDictionary<string, JsonElement>? data,
        string receivedSignature,
        string checksumKey)
    {
        if (data == null || string.IsNullOrWhiteSpace(receivedSignature) || string.IsNullOrWhiteSpace(checksumKey))
            return false;

        var pairs = data
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => $"{kv.Key}={NormalizeJsonValue(kv.Value)}");

        string raw = string.Join("&", pairs);
        string expected = ComputeHmacSha256Hex(raw, checksumKey);

        byte[] expectedBytes = Encoding.UTF8.GetBytes(expected.ToLowerInvariant());
        byte[] receivedBytes = Encoding.UTF8.GetBytes(receivedSignature.Trim().ToLowerInvariant());
        return expectedBytes.Length == receivedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(expectedBytes, receivedBytes);
    }

    public static string BuildVietQrImageUrl(
        string bin,
        string accountNumber,
        int amount,
        string description,
        string accountName)
    {
        if (string.IsNullOrWhiteSpace(bin) || string.IsNullOrWhiteSpace(accountNumber))
            return string.Empty;

        string encodedDesc = Uri.EscapeDataString(description ?? string.Empty);
        string encodedName = Uri.EscapeDataString(accountName ?? string.Empty);
        return $"https://img.vietqr.io/image/{bin.Trim()}-{accountNumber.Trim()}-compact2.png?amount={amount}&addInfo={encodedDesc}&accountName={encodedName}";
    }

    public static string ComputeHmacSha256Hex(string data, string key)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key));
        byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string NormalizeJsonValue(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,
            JsonValueKind.String => element.GetString() ?? string.Empty,
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Number => element.GetRawText(),
            _ => element.GetRawText()
        };
    }
}
