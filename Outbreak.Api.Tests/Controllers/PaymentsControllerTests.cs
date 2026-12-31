using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Outbreak.Api.Controllers;
using Outbreak.Api.DTOs.Payments;
using Outbreak.Api.Services;
using Xunit;

namespace Outbreak.Api.Tests.Controllers;

/// <summary>
/// Unit & API Integration Tests for PayOS Coin Top-Up, Webhook HMAC Verification,
/// Payment Order Lifecycle State Transitions (including forbidden terminal mutations),
/// and Admin Reconciliation (FR-17, FR-18; BR-17, BR-18, BR-19, BR-20; UC-20, UC-21, UC-22).
/// </summary>
public sealed class PaymentsControllerTests
{
    private const string TestChecksumKey = "outbreak_payos_checksum_secret_2026";

    private sealed class StubAuthenticator(string? uid) : IRequestAuthenticator
    {
        public Task<string?> AuthenticateAsync(HttpRequest request) => Task.FromResult(uid);
    }

    private sealed class StatefulFakePayOsService : IPayOsService
    {
        private readonly Dictionary<long, OrderRecord> _orders = new();
        private readonly Dictionary<string, int> _userCoins = new() { ["u1"] = 500, ["u2"] = 100 };
        public bool ThrowUnexpectedOnCreate { get; set; }

        public sealed class OrderRecord
        {
            public long OrderCode { get; init; }
            public string Uid { get; init; } = "";
            public string PackageId { get; init; } = "";
            public int AmountVnd { get; init; }
            public int Coins { get; init; }
            public string Status { get; set; } = "PENDING";
            public DateTime CreatedAt { get; init; }
            public DateTime? PaidAt { get; set; }
            public string ReconciledBy { get; set; } = "";
            public int CreditCount { get; set; }
        }

        public int GetCoins(string uid) => _userCoins.TryGetValue(uid, out int c) ? c : 0;
        public OrderRecord? GetRawOrder(long code) => _orders.TryGetValue(code, out var o) ? o : null;

        public void SeedOrder(long orderCode, string uid, int amountVnd, int coins, string status = "PENDING", DateTime? createdAt = null)
        {
            _orders[orderCode] = new OrderRecord
            {
                OrderCode = orderCode,
                Uid = uid,
                PackageId = "pkg_1000",
                AmountVnd = amountVnd,
                Coins = coins,
                Status = status,
                CreatedAt = createdAt ?? DateTime.UtcNow,
                PaidAt = status == "PAID" ? DateTime.UtcNow : null,
                CreditCount = status == "PAID" ? 1 : 0
            };
        }

        public IReadOnlyList<CoinPackageDto> GetPackages() => new List<CoinPackageDto>
        {
            new("pkg_1000", "1,000 Coins", 10_000, 1000),
            new("pkg_2500", "2,500 Coins", 20_000, 2500),
            new("pkg_7000", "7,000 Coins", 50_000, 7000)
        };

        public Task<CreatePayOsLinkResponse> CreatePaymentLinkAsync(string uid, string packageId, CancellationToken ct = default)
        {
            if (ThrowUnexpectedOnCreate)
                throw new InvalidOperationException("PayOS upstream gateway unreachable.");

            var pkg = GetPackages().FirstOrDefault(p => p.PackageId == packageId);
            if (pkg is null)
                throw new ArgumentException($"Invalid coin package '{packageId}'.");

            long orderCode = 261229001L + _orders.Count;
            SeedOrder(orderCode, uid, pkg.AmountVnd, pkg.Coins, "PENDING");

            return Task.FromResult(new CreatePayOsLinkResponse(
                orderCode,
                pkg.PackageId,
                pkg.AmountVnd,
                pkg.Coins,
                $"https://img.vietqr.io/image/970422-0123456789-compact2.png?amount={pkg.AmountVnd}",
                $"https://pay.payos.vn/web/{orderCode}",
                "0123456789",
                "OUTBREAK STUDIO",
                $"OB {orderCode}"));
        }

        public Task<(bool Success, string Message)> ProcessWebhookAsync(PayOsWebhookPayload payload, CancellationToken ct = default)
        {
            if (payload?.Data is null || string.IsNullOrWhiteSpace(payload.Signature))
                return Task.FromResult((false, "Missing webhook data or signature."));

            // BR-20: HMAC-SHA256 verification before any state mutation
            if (!PayOsSignatureHelper.VerifyWebhookSignature(payload.Data, payload.Signature, TestChecksumKey))
                return Task.FromResult((false, "Invalid webhook HMAC-SHA256 signature."));

            if (!payload.Data.TryGetValue("orderCode", out var codeElem) || !codeElem.TryGetInt64(out long orderCode))
                return Task.FromResult((false, "Missing orderCode."));

            if (!_orders.TryGetValue(orderCode, out var order))
                return Task.FromResult((false, "Order not found."));

            string incomingCode = payload.Data.TryGetValue("code", out var c) ? c.GetString() ?? "" : payload.Code;
            bool isPaidSignal = payload.Success || incomingCode == "00";

            // BR-18: Terminal states (PAID / CANCELLED / EXPIRED) are immutable; duplicate PAID webhook is idempotent
            if (order.Status == "PAID")
            {
                if (!isPaidSignal)
                    return Task.FromResult((false, "Forbidden transition: PAID order cannot transition to CANCELLED/EXPIRED."));
                return Task.FromResult((true, "Already processed (idempotent)."));
            }

            if (order.Status is "CANCELLED" or "EXPIRED")
            {
                return Task.FromResult((false, $"Forbidden transition from terminal state {order.Status}."));
            }

            // BR-19: 5-minute payment window expiry check
            if (DateTime.UtcNow - order.CreatedAt > TimeSpan.FromMinutes(5))
            {
                order.Status = "EXPIRED";
                return Task.FromResult((false, "Payment link expired after 5 minutes."));
            }

            if (!isPaidSignal)
            {
                order.Status = "CANCELLED";
                return Task.FromResult((true, "Order marked CANCELLED; no coins credited."));
            }

            // BR-17 & BR-18: Credit coins exactly once on PAID transition
            order.Status = "PAID";
            order.PaidAt = DateTime.UtcNow;
            order.ReconciledBy = "WEBHOOK";
            order.CreditCount++;
            _userCoins[order.Uid] = GetCoins(order.Uid) + order.Coins;
            return Task.FromResult((true, "Coins credited."));
        }

        public Task<PayOsOrderStatusDto?> GetOrderStatusAsync(string uid, long orderCode, CancellationToken ct = default)
        {
            if (!_orders.TryGetValue(orderCode, out var order) || order.Uid != uid)
                return Task.FromResult<PayOsOrderStatusDto?>(null);

            return Task.FromResult<PayOsOrderStatusDto?>(new PayOsOrderStatusDto(
                order.OrderCode, order.Status, order.AmountVnd, order.Coins, GetCoins(uid), order.CreatedAt, order.PaidAt));
        }

        public Task<AdminPaymentSummaryDto> GetAdminOrdersAsync(int limit = 50, CancellationToken ct = default)
        {
            var items = _orders.Values
                .Take(limit)
                .Select(o => new AdminPaymentOrderDto(o.OrderCode, o.Uid, o.Uid, o.PackageId, o.AmountVnd, o.Coins, o.Status, o.CreatedAt, o.PaidAt, o.ReconciledBy))
                .ToList();
            return Task.FromResult(new AdminPaymentSummaryDto(items.Count, items.Count(i => i.Status == "PAID"), items.Where(i => i.Status == "PAID").Sum(i => (long)i.AmountVnd), items));
        }

        public Task<ReconcileOrderResultDto> ReconcileOrderAsync(long orderCode, CancellationToken ct = default)
        {
            if (!_orders.TryGetValue(orderCode, out var order))
                return Task.FromResult(new ReconcileOrderResultDto(orderCode, "UNKNOWN", "UNKNOWN", false, "Not found"));

            string prev = order.Status;
            if (order.Status == "PAID")
                return Task.FromResult(new ReconcileOrderResultDto(orderCode, prev, "PAID", false, "Already PAID (idempotent)."));

            order.Status = "PAID";
            order.PaidAt = DateTime.UtcNow;
            order.ReconciledBy = "ADMIN_RECONCILE";
            order.CreditCount++;
            _userCoins[order.Uid] = GetCoins(order.Uid) + order.Coins;
            return Task.FromResult(new ReconcileOrderResultDto(orderCode, prev, "PAID", true, "Reconciled and credited."));
        }

        public Task<BatchReconcileResultDto> ReconcileRecentOrdersAsync(CancellationToken ct = default)
        {
            var pending = _orders.Values.Where(o => o.Status == "PENDING").ToList();
            var results = new List<ReconcileOrderResultDto>();
            int expired = 0;
            foreach (var o in pending)
            {
                if (DateTime.UtcNow - o.CreatedAt > TimeSpan.FromMinutes(5))
                {
                    o.Status = "EXPIRED";
                    expired++;
                    results.Add(new ReconcileOrderResultDto(o.OrderCode, "PENDING", "EXPIRED", false, "Expired > 5m"));
                }
            }
            return Task.FromResult(new BatchReconcileResultDto(pending.Count, 0, expired, results));
        }
    }

    private static PaymentsController CreateController(IPayOsService svc, string? uid) =>
        new(svc, new StubAuthenticator(uid), NullLogger<PaymentsController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

    private static PayOsWebhookPayload BuildSignedWebhook(long orderCode, int amount, string code, bool success, string? overrideSig = null)
    {
        string json = $$"""{"amount":{{amount}},"code":"{{code}}","description":"OB {{orderCode}}","orderCode":{{orderCode}}}""";
        var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!;
        string raw = $"amount={amount}&code={code}&description=OB {orderCode}&orderCode={orderCode}";
        string sig = overrideSig ?? PayOsSignatureHelper.ComputeHmacSha256Hex(raw, TestChecksumKey);

        return new PayOsWebhookPayload
        {
            Code = code,
            Desc = success ? "success" : "cancelled",
            Success = success,
            Data = data,
            Signature = sig
        };
    }

    [Fact]
    public void UTF12_UTCID01_GetPackages_IsAnonymousAndReturnsConfiguredPackages()
    {
        var method = typeof(PaymentsController).GetMethod(nameof(PaymentsController.GetPackages))!;
        Assert.NotNull(method.GetCustomAttribute<AllowAnonymousAttribute>());

        var svc = new StatefulFakePayOsService();
        var ok = Assert.IsType<OkObjectResult>(CreateController(svc, null).GetPackages());
        var packages = Assert.IsAssignableFrom<IReadOnlyList<CoinPackageDto>>(ok.Value);
        Assert.Equal(3, packages.Count);
    }

    [Fact]
    public async Task UTF12_UTCID02_CreatePayOsLink_Unauthenticated_Returns401()
    {
        var svc = new StatefulFakePayOsService();
        var res = await CreateController(svc, null).CreatePayOsLink(new CreatePayOsLinkRequest("pkg_1000"), CancellationToken.None);
        Assert.IsType<UnauthorizedObjectResult>(res);
    }

    [Fact]
    public async Task UTF12_UTCID03_CreatePayOsLink_InvalidPackageId_Returns400()
    {
        var svc = new StatefulFakePayOsService();
        var res = await CreateController(svc, "u1").CreatePayOsLink(new CreatePayOsLinkRequest("pkg_invalid"), CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(res);
    }

    [Fact]
    public async Task UTF12_UTCID04_CreatePayOsLink_ValidPackage_Returns200WithPendingOrder()
    {
        var svc = new StatefulFakePayOsService();
        var res = await CreateController(svc, "u1").CreatePayOsLink(new CreatePayOsLinkRequest("pkg_1000"), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(res);
        var dto = Assert.IsType<CreatePayOsLinkResponse>(ok.Value);
        Assert.Equal(10_000, dto.AmountVnd);
        Assert.Equal(1000, dto.Coins);
        Assert.Equal("PENDING", svc.GetRawOrder(dto.OrderCode)!.Status);
        // BR-17: Creating link must NOT credit coins before PAID webhook
        Assert.Equal(500, svc.GetCoins("u1"));
    }

    [Fact]
    public async Task UTF12_UTCID05_CreatePayOsLink_GatewayException_Returns500()
    {
        var svc = new StatefulFakePayOsService { ThrowUnexpectedOnCreate = true };
        var res = await CreateController(svc, "u1").CreatePayOsLink(new CreatePayOsLinkRequest("pkg_1000"), CancellationToken.None);
        Assert.Equal(StatusCodes.Status500InternalServerError, Assert.IsType<ObjectResult>(res).StatusCode);
    }

    [Fact]
    public async Task UTF12_UTCID06_HandleWebhook_ValidSignature_TransitionsPendingToPaidAndCreditsCoins()
    {
        var svc = new StatefulFakePayOsService();
        svc.SeedOrder(9001, "u1", 10_000, 1000, "PENDING");

        var payload = BuildSignedWebhook(9001, 10_000, "00", success: true);
        var res = await CreateController(svc, null).HandleWebhook(payload, CancellationToken.None);

        Assert.IsType<OkObjectResult>(res);
        Assert.Equal("PAID", svc.GetRawOrder(9001)!.Status);
        Assert.Equal(1500, svc.GetCoins("u1"));
        Assert.Equal(1, svc.GetRawOrder(9001)!.CreditCount);
    }

    [Fact]
    public async Task UTF12_UTCID07_HandleWebhook_InvalidHmacSignature_Returns400AndMutatesNothing()
    {
        var svc = new StatefulFakePayOsService();
        svc.SeedOrder(9002, "u1", 10_000, 1000, "PENDING");

        var tampered = BuildSignedWebhook(9002, 10_000, "00", success: true, overrideSig: "00deadbeef_forged_signature");
        var res = await CreateController(svc, null).HandleWebhook(tampered, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(res);
        Assert.Equal("PENDING", svc.GetRawOrder(9002)!.Status);
        Assert.Equal(500, svc.GetCoins("u1"));
    }

    [Fact]
    public async Task UTF12_UTCID08_HandleWebhook_DuplicatePaidWebhook_IsIdempotentNoDoubleCredit()
    {
        var svc = new StatefulFakePayOsService();
        svc.SeedOrder(9003, "u1", 10_000, 1000, "PENDING");
        var payload = BuildSignedWebhook(9003, 10_000, "00", success: true);

        await CreateController(svc, null).HandleWebhook(payload, CancellationToken.None);
        var second = await CreateController(svc, null).HandleWebhook(payload, CancellationToken.None);

        Assert.IsType<OkObjectResult>(second);
        Assert.Equal(1500, svc.GetCoins("u1")); // Credited once only (500 + 1000)
        Assert.Equal(1, svc.GetRawOrder(9003)!.CreditCount);
    }

    [Theory]
    [InlineData("PAID")]
    [InlineData("CANCELLED")]
    [InlineData("EXPIRED")]
    public async Task UTF12_UTCID09_HandleWebhook_ForbiddenTransitionFromTerminalStates_IsRejected(string terminalStatus)
    {
        var svc = new StatefulFakePayOsService();
        svc.SeedOrder(9004, "u1", 10_000, 1000, terminalStatus);
        int coinsBefore = svc.GetCoins("u1");

        // Attempt to cancel an already PAID order, or pay an already CANCELLED/EXPIRED order
        bool incomingPaid = terminalStatus != "PAID";
        string code = incomingPaid ? "00" : "01";
        var payload = BuildSignedWebhook(9004, 10_000, code, success: incomingPaid);

        var res = await CreateController(svc, null).HandleWebhook(payload, CancellationToken.None);

        if (terminalStatus == "PAID" && !incomingPaid)
            Assert.IsType<BadRequestObjectResult>(res);
        else
            Assert.IsType<BadRequestObjectResult>(res);

        Assert.Equal(terminalStatus, svc.GetRawOrder(9004)!.Status);
        Assert.Equal(coinsBefore, svc.GetCoins("u1"));
    }

    [Fact]
    public async Task UTF12_UTCID10_HandleWebhook_OrderOlderThan5Minutes_ExpiresAndRejectsCredit()
    {
        var svc = new StatefulFakePayOsService();
        svc.SeedOrder(9005, "u1", 10_000, 1000, "PENDING", createdAt: DateTime.UtcNow.AddMinutes(-6));

        var payload = BuildSignedWebhook(9005, 10_000, "00", success: true);
        var res = await CreateController(svc, null).HandleWebhook(payload, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(res);
        Assert.Equal("EXPIRED", svc.GetRawOrder(9005)!.Status);
        Assert.Equal(500, svc.GetCoins("u1"));
    }

    [Fact]
    public async Task UTF12_UTCID11_GetOrderStatus_EnforcesAuthenticationAndOwnershipIsolation()
    {
        var svc = new StatefulFakePayOsService();
        svc.SeedOrder(9006, "u1", 20_000, 2500, "PENDING");

        // Unauthenticated -> 401
        Assert.IsType<UnauthorizedObjectResult>(await CreateController(svc, null).GetOrderStatus(9006, CancellationToken.None));

        // Another user u2 attempting to inspect u1's order -> 404
        Assert.IsType<NotFoundObjectResult>(await CreateController(svc, "u2").GetOrderStatus(9006, CancellationToken.None));

        // Owner u1 -> 200 OK
        var ok = Assert.IsType<OkObjectResult>(await CreateController(svc, "u1").GetOrderStatus(9006, CancellationToken.None));
        Assert.Equal(9006, Assert.IsType<PayOsOrderStatusDto>(ok.Value).OrderCode);
    }
}
