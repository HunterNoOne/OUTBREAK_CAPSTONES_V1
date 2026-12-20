using Outbreak.Api.DTOs.Payments;

namespace Outbreak.Api.Services;

public interface IPayOsService
{
    IReadOnlyList<CoinPackageDto> GetPackages();
    Task<CreatePayOsLinkResponse> CreatePaymentLinkAsync(string uid, string packageId, CancellationToken ct = default);
    Task<(bool Success, string Message)> ProcessWebhookAsync(PayOsWebhookPayload payload, CancellationToken ct = default);
    Task<PayOsOrderStatusDto?> GetOrderStatusAsync(string uid, long orderCode, CancellationToken ct = default);
    Task<AdminPaymentSummaryDto> GetAdminOrdersAsync(int limit = 50, CancellationToken ct = default);
    Task<ReconcileOrderResultDto> ReconcileOrderAsync(long orderCode, CancellationToken ct = default);
    Task<BatchReconcileResultDto> ReconcileRecentOrdersAsync(CancellationToken ct = default);
}
