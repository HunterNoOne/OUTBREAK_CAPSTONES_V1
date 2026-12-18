using System.Text.Json;
using Outbreak.Api.Services;
using Xunit;

namespace Outbreak.Api.Tests;

public class PayOsSignatureHelperTests
{
    [Fact]
    public void CreatePaymentRequestSignature_ReturnsDeterministicHexHmac()
    {
        string sig1 = PayOsSignatureHelper.CreatePaymentRequestSignature(
            123456, 10000, "OB 1000 COINS", "https://example.com/cancel", "https://example.com/return", "secret_key");
        string sig2 = PayOsSignatureHelper.CreatePaymentRequestSignature(
            123456, 10000, "OB 1000 COINS", "https://example.com/cancel", "https://example.com/return", "secret_key");

        Assert.Equal(64, sig1.Length);
        Assert.Equal(sig1, sig2);
    }

    [Fact]
    public void VerifyWebhookSignature_AcceptsValidAndRejectsTamperedPayload()
    {
        const string checksumKey = "test_checksum_key_123";
        string json = """{"orderCode":170000123,"amount":10000,"description":"OB 1000 COINS","code":"00"}""";
        var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!;

        string expectedRaw = "amount=10000&code=00&description=OB 1000 COINS&orderCode=170000123";
        string validSig = PayOsSignatureHelper.ComputeHmacSha256Hex(expectedRaw, checksumKey);

        Assert.True(PayOsSignatureHelper.VerifyWebhookSignature(data, validSig, checksumKey));
        Assert.False(PayOsSignatureHelper.VerifyWebhookSignature(data, "invalid_signature", checksumKey));
        Assert.False(PayOsSignatureHelper.VerifyWebhookSignature(data, validSig, "wrong_key"));
    }

    [Fact]
    public void BuildVietQrImageUrl_FormatsAndEscapesParameters()
    {
        string url = PayOsSignatureHelper.BuildVietQrImageUrl("970422", "0123456789", 20000, "OB 2500 COINS", "OUTBREAK STUDIO");

        Assert.Equal(
            "https://img.vietqr.io/image/970422-0123456789-compact2.png?amount=20000&addInfo=OB%202500%20COINS&accountName=OUTBREAK%20STUDIO",
            url);
    }
}
