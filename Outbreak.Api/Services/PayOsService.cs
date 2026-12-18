using System.Text;
using System.Text.Json;
using Google.Cloud.Firestore;
using Outbreak.Api.DTOs.Payments;

namespace Outbreak.Api.Services;

public sealed class PayOsService : IPayOsService
{
    private const string PayOsCreateLinkEndpoint = "https://api-merchant.payos.vn/v2/payment-requests";
    private const int OrderExpiryMinutes = 5;

    private static readonly IReadOnlyList<CoinPackageDto> CoinPackages = new[]
    {
        new CoinPackageDto("coins_1000", "Starter Pack", 10000, 1000),
        new CoinPackageDto("coins_2500", "Tactical Pack", 20000, 2500),
        new CoinPackageDto("coins_7000", "Commander Pack", 50000, 7000)
    };

    private readonly HttpClient _httpClient;
    private readonly FirestoreDb _db;
    private readonly IConfiguration _config;
    private readonly ILogger<PayOsService> _logger;

    public PayOsService(
        HttpClient httpClient,
        FirestoreDb db,
        IConfiguration config,
        ILogger<PayOsService> logger)
    {
        _httpClient = httpClient;
        _db = db;
        _config = config;
        _logger = logger;
    }

    public IReadOnlyList<CoinPackageDto> GetPackages() => CoinPackages;

    public async Task<CreatePayOsLinkResponse> CreatePaymentLinkAsync(
        string uid,
        string packageId,
        CancellationToken ct = default)
    {
        var package = CoinPackages.FirstOrDefault(p =>
            string.Equals(p.PackageId, packageId, StringComparison.OrdinalIgnoreCase));
        if (package == null)
            throw new ArgumentException($"Invalid packageId: {packageId}");

        string clientId = GetEnvOrConfig("PAYOS_CLIENT_ID");
        string apiKey = GetEnvOrConfig("PAYOS_API_KEY");
        string checksumKey = GetEnvOrConfig("PAYOS_CHECKSUM_KEY");

        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(checksumKey))
            throw new InvalidOperationException("PayOS credentials (PAYOS_CLIENT_ID, PAYOS_API_KEY, PAYOS_CHECKSUM_KEY) are not configured.");

        string returnUrl = GetEnvOrConfig("PAYOS_RETURN_URL", "https://outbreak-api.onrender.com");
        string cancelUrl = GetEnvOrConfig("PAYOS_CANCEL_URL", returnUrl);

        long orderCode = GenerateOrderCode();
        long expiredAtUnix = DateTimeOffset.UtcNow.AddMinutes(OrderExpiryMinutes).ToUnixTimeSeconds();
        string description = $"OB {package.Coins} COINS";
        string signature = PayOsSignatureHelper.CreatePaymentRequestSignature(
            orderCode, package.AmountVnd, description, cancelUrl, returnUrl, checksumKey);

        var bodyObj = new
        {
            orderCode,
            amount = package.AmountVnd,
            description,
            cancelUrl,
            returnUrl,
            expiredAt = expiredAtUnix,
            signature,
            items = new[]
            {
                new { name = package.Name, quantity = 1, price = package.AmountVnd }
            }
        };

        using var httpReq = new HttpRequestMessage(HttpMethod.Post, PayOsCreateLinkEndpoint);
        httpReq.Headers.Add("x-client-id", clientId);
        httpReq.Headers.Add("x-api-key", apiKey);
        httpReq.Content = new StringContent(JsonSerializer.Serialize(bodyObj), Encoding.UTF8, "application/json");

        using var httpRes = await _httpClient.SendAsync(httpReq, ct);
        string responseText = await httpRes.Content.ReadAsStringAsync(ct);

        using var doc = JsonDocument.Parse(responseText);
        var root = doc.RootElement;
        string code = root.TryGetProperty("code", out var c) ? c.GetString() ?? "" : "";

        if (!httpRes.IsSuccessStatusCode || code != "00" || !root.TryGetProperty("data", out var data))
        {
            string desc = root.TryGetProperty("desc", out var d) ? d.GetString() ?? responseText : responseText;
            _logger.LogError("[PayOS] Create link failed: status={Status} code={Code} desc={Desc}", httpRes.StatusCode, code, desc);
            throw new InvalidOperationException($"PayOS error: {desc}");
        }

        string checkoutUrl = ReadJsonString(data, "checkoutUrl");
        string bin = ReadJsonString(data, "bin");
        string accountNumber = ReadJsonString(data, "accountNumber");
        string accountName = ReadJsonString(data, "accountName");
        string qrCode = ReadJsonString(data, "qrCode");
        string qrImageUrl = !string.IsNullOrWhiteSpace(qrCode)
            ? $"https://api.qrserver.com/v1/create-qr-code/?size=300x300&format=png&margin=10&data={Uri.EscapeDataString(qrCode)}"
            : PayOsSignatureHelper.BuildVietQrImageUrl(bin, accountNumber, package.AmountVnd, description, accountName);

        string username = await ResolveUsernameAsync(uid, ct);
        var now = Timestamp.GetCurrentTimestamp();

        await _db.Collection("payment_orders").Document(orderCode.ToString()).SetAsync(new Dictionary<string, object>
        {
            ["orderCode"] = orderCode,
            ["uid"] = uid,
            ["username"] = username,
            ["packageId"] = package.PackageId,
            ["amountVnd"] = package.AmountVnd,
            ["coins"] = package.Coins,
            ["status"] = "PENDING",
            ["checkoutUrl"] = checkoutUrl,
            ["qrImageUrl"] = qrImageUrl,
            ["createdAt"] = now
        }, cancellationToken: ct);

        return new CreatePayOsLinkResponse(
            orderCode,
            package.PackageId,
            package.AmountVnd,
            package.Coins,
            qrImageUrl,
            checkoutUrl,
            accountNumber,
            accountName,
            description);
    }

    public async Task<(bool Success, string Message)> ProcessWebhookAsync(
        PayOsWebhookPayload payload,
        CancellationToken ct = default)
    {
        if (payload.Data == null || payload.Data.Count == 0)
            return (false, "Empty webhook data.");

        string checksumKey = GetEnvOrConfig("PAYOS_CHECKSUM_KEY");
        if (!PayOsSignatureHelper.VerifyWebhookSignature(payload.Data, payload.Signature, checksumKey))
        {
            _logger.LogWarning("[PayOS] Rejected webhook with invalid HMAC signature.");
            return (false, "Invalid signature.");
        }

        if (!payload.Data.TryGetValue("orderCode", out var orderCodeEl) || !orderCodeEl.TryGetInt64(out long orderCode))
            return (false, "Missing orderCode.");

        if (payload.Code != "00" || !payload.Success)
            return (true, "Ignored non-success webhook.");

        var result = await CreditOrderIfPendingAsync(orderCode, ct);
        _logger.LogInformation("[PayOS] Webhook order={OrderCode} success={Success} msg={Msg}", orderCode, result.Success, result.Message);
        return result;
    }

    public async Task<PayOsOrderStatusDto?> GetOrderStatusAsync(
        string uid,
        long orderCode,
        CancellationToken ct = default)
    {
        var orderRef = _db.Collection("payment_orders").Document(orderCode.ToString());
        var orderSnap = await orderRef.GetSnapshotAsync(ct);
        if (!orderSnap.Exists) return null;

        string ownerUid = orderSnap.TryGetValue<string>("uid", out var u) ? u : string.Empty;
        if (!string.Equals(ownerUid, uid, StringComparison.Ordinal))
            return null;

        string status = orderSnap.TryGetValue<string>("status", out var st) ? st : "PENDING";
        DateTime createdAt = orderSnap.TryGetValue<Timestamp>("createdAt", out var cTs) ? cTs.ToDateTime() : DateTime.MinValue;

        if (string.Equals(status, "PENDING", StringComparison.OrdinalIgnoreCase))
        {
            bool paidOnPayOs = await CheckPayOsOrderPaidAsync(orderCode, ct);
            if (paidOnPayOs)
            {
                await CreditOrderIfPendingAsync(orderCode, ct);
                orderSnap = await orderRef.GetSnapshotAsync(ct);
                status = orderSnap.TryGetValue<string>("status", out var updatedSt) ? updatedSt : "PAID";
            }
            else if (createdAt != DateTime.MinValue && DateTime.UtcNow - createdAt > TimeSpan.FromMinutes(OrderExpiryMinutes))
            {
                await orderRef.UpdateAsync("status", "EXPIRED", cancellationToken: ct);
                status = "EXPIRED";
            }
        }

        var userSnap = await _db.Collection("users").Document(uid).GetSnapshotAsync(ct);
        int currentCoins = userSnap.Exists ? ReadInt(userSnap, "coins", 0) : 0;

        int amountVnd = ReadInt(orderSnap, "amountVnd", 0);
        int coins = ReadInt(orderSnap, "coins", 0);
        DateTime? paidAt = orderSnap.TryGetValue<Timestamp>("paidAt", out var pTs) ? pTs.ToDateTime() : null;

        return new PayOsOrderStatusDto(orderCode, status, amountVnd, coins, currentCoins, createdAt, paidAt);
    }

    private async Task<bool> CheckPayOsOrderPaidAsync(long orderCode, CancellationToken ct)
    {
        string clientId = GetEnvOrConfig("PAYOS_CLIENT_ID");
        string apiKey = GetEnvOrConfig("PAYOS_API_KEY");
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(apiKey))
            return false;

        try
        {
            using var httpReq = new HttpRequestMessage(HttpMethod.Get, $"{PayOsCreateLinkEndpoint}/{orderCode}");
            httpReq.Headers.Add("x-client-id", clientId);
            httpReq.Headers.Add("x-api-key", apiKey);

            using var httpRes = await _httpClient.SendAsync(httpReq, ct);
            if (!httpRes.IsSuccessStatusCode) return false;

            string text = await httpRes.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            if (!root.TryGetProperty("data", out var data)) return false;

            string payOsStatus = ReadJsonString(data, "status");
            return string.Equals(payOsStatus, "PAID", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[PayOS] Failed to query PayOS order status for {OrderCode}.", orderCode);
            return false;
        }
    }

    private async Task<(bool Success, string Message)> CreditOrderIfPendingAsync(long orderCode, CancellationToken ct)
    {
        DocumentReference orderRef = _db.Collection("payment_orders").Document(orderCode.ToString());

        return await _db.RunTransactionAsync(async transaction =>
        {
            DocumentSnapshot orderSnap = await transaction.GetSnapshotAsync(orderRef, ct);
            if (!orderSnap.Exists)
                return (false, $"Order {orderCode} not found.");

            string currentStatus = orderSnap.TryGetValue<string>("status", out var st) ? st : "PENDING";
            if (string.Equals(currentStatus, "PAID", StringComparison.OrdinalIgnoreCase))
                return (true, "Already processed.");

            string uid = orderSnap.TryGetValue<string>("uid", out var u) ? u : string.Empty;
            int coinsToAdd = ReadInt(orderSnap, "coins", 0);
            if (string.IsNullOrWhiteSpace(uid) || coinsToAdd <= 0)
                return (false, "Invalid order metadata.");

            DocumentReference userRef = _db.Collection("users").Document(uid);
            DocumentSnapshot userSnap = await transaction.GetSnapshotAsync(userRef, ct);
            if (!userSnap.Exists)
                return (false, $"User {uid} not found.");

            int currentCoins = ReadInt(userSnap, "coins", 0);
            int nextCoins = currentCoins + coinsToAdd;
            var now = Timestamp.GetCurrentTimestamp();

            transaction.Update(userRef, new Dictionary<string, object>
            {
                ["coins"] = nextCoins,
                ["lastUpdated"] = now
            });

            transaction.Update(orderRef, new Dictionary<string, object>
            {
                ["status"] = "PAID",
                ["paidAt"] = now
            });

            return (true, $"Credited {coinsToAdd} coins to {uid}.");
        }, cancellationToken: ct);
    }

    public async Task<AdminPaymentSummaryDto> GetAdminOrdersAsync(int limit = 50, CancellationToken ct = default)
    {
        int clampedLimit = Math.Clamp(limit, 1, 200);
        var snap = await _db.Collection("payment_orders").GetSnapshotAsync(ct);

        var nowUtc = DateTime.UtcNow;
        var expiredRefs = new List<DocumentReference>();

        var all = snap.Documents.Select(doc =>
        {
            long orderCode = doc.ContainsField("orderCode")
                ? Convert.ToInt64(doc.GetValue<object>("orderCode"))
                : long.TryParse(doc.Id, out var parsed) ? parsed : 0;
            string uid = doc.TryGetValue<string>("uid", out var u) ? u : string.Empty;
            string username = doc.TryGetValue<string>("username", out var un) ? un : uid;
            string packageId = doc.TryGetValue<string>("packageId", out var pkg) ? pkg : string.Empty;
            int amountVnd = ReadInt(doc, "amountVnd", 0);
            int coins = ReadInt(doc, "coins", 0);
            string status = doc.TryGetValue<string>("status", out var st) ? st : "PENDING";
            DateTime createdAt = doc.TryGetValue<Timestamp>("createdAt", out var cTs) ? cTs.ToDateTime() : DateTime.MinValue;
            DateTime? paidAt = doc.TryGetValue<Timestamp>("paidAt", out var pTs) ? pTs.ToDateTime() : null;

            if (string.Equals(status, "PENDING", StringComparison.OrdinalIgnoreCase) &&
                createdAt != DateTime.MinValue &&
                nowUtc - createdAt > TimeSpan.FromMinutes(OrderExpiryMinutes))
            {
                status = "EXPIRED";
                expiredRefs.Add(doc.Reference);
            }

            return new AdminPaymentOrderDto(orderCode, uid, username, packageId, amountVnd, coins, status, createdAt, paidAt);
        }).ToList();

        if (expiredRefs.Count > 0)
        {
            var batch = _db.StartBatch();
            foreach (var docRef in expiredRefs.Take(400))
                batch.Update(docRef, "status", "EXPIRED");
            await batch.CommitAsync(ct);
        }

        int paidOrders = all.Count(o => string.Equals(o.Status, "PAID", StringComparison.OrdinalIgnoreCase));
        long totalRevenueVnd = all
            .Where(o => string.Equals(o.Status, "PAID", StringComparison.OrdinalIgnoreCase))
            .Sum(o => (long)o.AmountVnd);

        var recent = all.OrderByDescending(o => o.CreatedAt).Take(clampedLimit).ToList();
        return new AdminPaymentSummaryDto(all.Count, paidOrders, totalRevenueVnd, recent);
    }

    private async Task<string> ResolveUsernameAsync(string uid, CancellationToken ct)
    {
        var snap = await _db.Collection("users").Document(uid).GetSnapshotAsync(ct);
        return snap.Exists && snap.TryGetValue<string>("username", out var uname) && !string.IsNullOrWhiteSpace(uname)
            ? uname
            : uid;
    }

    private string GetEnvOrConfig(string key, string fallback = "")
    {
        string? envVal = Environment.GetEnvironmentVariable(key);
        if (!string.IsNullOrWhiteSpace(envVal)) return envVal.Trim();
        string? cfgVal = _config[key];
        return !string.IsNullOrWhiteSpace(cfgVal) ? cfgVal.Trim() : fallback;
    }

    private static long GenerateOrderCode()
    {
        long seconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        int suffix = Random.Shared.Next(100, 999);
        return seconds * 1000 + suffix;
    }

    private static string ReadJsonString(JsonElement obj, string prop)
    {
        return obj.TryGetProperty(prop, out var el) && el.ValueKind == JsonValueKind.String
            ? el.GetString() ?? string.Empty
            : string.Empty;
    }

    private static int ReadInt(DocumentSnapshot doc, string field, int fallback)
    {
        return doc.ContainsField(field) ? Convert.ToInt32(doc.GetValue<object>(field)) : fallback;
    }
}
