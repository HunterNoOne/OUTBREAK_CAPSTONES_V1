using System.Text.Json;
using System.Text.Json.Serialization;

namespace Outbreak.Api.DTOs.Payments;

public record CoinPackageDto(string PackageId, string Name, int AmountVnd, int Coins);

public record CreatePayOsLinkRequest(string PackageId);

public record CreatePayOsLinkResponse(
    long OrderCode,
    string PackageId,
    int AmountVnd,
    int Coins,
    string QrImageUrl,
    string CheckoutUrl,
    string AccountNumber,
    string AccountName,
    string Description);

public record PayOsOrderStatusDto(
    long OrderCode,
    string Status,
    int AmountVnd,
    int Coins,
    int CurrentCoins,
    DateTime CreatedAt,
    DateTime? PaidAt);

public sealed class PayOsWebhookPayload
{
    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("desc")]
    public string Desc { get; set; } = string.Empty;

    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("data")]
    public Dictionary<string, JsonElement>? Data { get; set; }

    [JsonPropertyName("signature")]
    public string Signature { get; set; } = string.Empty;
}

public record AdminPaymentOrderDto(
    long OrderCode,
    string Uid,
    string Username,
    string PackageId,
    int AmountVnd,
    int Coins,
    string Status,
    DateTime CreatedAt,
    DateTime? PaidAt,
    string ReconciledBy = "",
    int? CoinsBefore = null,
    int? CoinsAfter = null);

public record AdminPaymentSummaryDto(
    int TotalOrders,
    int PaidOrders,
    long TotalRevenueVnd,
    List<AdminPaymentOrderDto> Items);

public record ReconcileOrderResultDto(
    long OrderCode,
    string PreviousStatus,
    string CurrentStatus,
    bool Credited,
    string Message);

public record BatchReconcileResultDto(
    int CheckedCount,
    int CreditedCount,
    int ExpiredCount,
    List<ReconcileOrderResultDto> Results);
