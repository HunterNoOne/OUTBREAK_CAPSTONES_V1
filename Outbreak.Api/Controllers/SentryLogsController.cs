using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Outbreak.Api.Controllers;

[ApiController]
[Route("api/admin/logs")]
[Produces("application/json")]
[Authorize(Roles = "admin,Admin,manager,Manager")]
public class SentryLogsController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<SentryLogsController> _logger;

    public SentryLogsController(IHttpClientFactory httpClientFactory, IConfiguration config, ILogger<SentryLogsController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _config = config;
        _logger = logger;
    }

    private (string token, string org, string project) GetSentryConfig()
    {
        var token = Environment.GetEnvironmentVariable("SENTRY_AUTH_TOKEN") 
                    ?? _config["Sentry:AuthToken"] 
                    ?? "";
        var org = Environment.GetEnvironmentVariable("SENTRY_ORG_SLUG") 
                  ?? _config["Sentry:OrganizationSlug"] 
                  ?? "hun-ci";
        var project = Environment.GetEnvironmentVariable("SENTRY_PROJECT_SLUG") 
                      ?? _config["Sentry:ProjectSlug"] 
                      ?? "outbreak";
        return (token, org, project);
    }

    private HttpClient CreateSentryClient(string token)
    {
        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("OutbreakAdmin/1.0");
        return client;
    }

    /// <summary>
    /// 1. Lấy danh sách Issue / Crash / Error từ Sentry
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetSentryIssues([FromQuery] int limit = 20)
    {
        var (token, org, project) = GetSentryConfig();
        if (string.IsNullOrEmpty(token))
            return BadRequest(new { error = "Sentry AuthToken chưa được cấu hình" });

        try
        {
            var client = CreateSentryClient(token);
            var url = $"https://sentry.io/api/0/projects/{org}/{project}/issues/?limit={limit}";
            var response = await client.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                var errBody = await response.Content.ReadAsStringAsync();
                return StatusCode((int)response.StatusCode, new { error = "Lỗi Sentry API", details = errBody });
            }

            var jsonStream = await response.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(jsonStream);

            var issues = new List<SentryIssueSummaryDto>();
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                issues.Add(new SentryIssueSummaryDto
                {
                    Id = item.GetProperty("id").GetString() ?? "",
                    ShortId = item.TryGetProperty("shortId", out var sId) ? sId.GetString() ?? "" : "",
                    Title = item.TryGetProperty("title", out var title) ? title.GetString() ?? "" : "Không có tiêu đề",
                    Culprit = item.TryGetProperty("culprit", out var culp) ? culp.GetString() ?? "" : "",
                    Level = item.TryGetProperty("level", out var lvl) ? lvl.GetString() ?? "error" : "error",
                    Status = item.TryGetProperty("status", out var st) ? st.GetString() ?? "unresolved" : "unresolved",
                    Count = item.TryGetProperty("count", out var cnt) ? cnt.GetString() ?? "1" : "1",
                    UserCount = item.TryGetProperty("userCount", out var uc) ? uc.GetInt32() : 0,
                    FirstSeen = item.TryGetProperty("firstSeen", out var fs) ? fs.GetString() ?? "" : "",
                    LastSeen = item.TryGetProperty("lastSeen", out var ls) ? ls.GetString() ?? "" : "",
                    Permalink = item.TryGetProperty("permalink", out var pl) ? pl.GetString() ?? "" : ""
                });
            }

            return Ok(new
            {
                success = true,
                project = $"{org}/{project}",
                total = issues.Count,
                data = issues
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ngoại lệ khi gọi Sentry Issues API");
            return StatusCode(500, new { error = "Lỗi nội bộ khi kết nối Sentry", message = ex.Message });
        }
    }

    /// <summary>
    /// 2. Lấy chi tiết sự cố mới nhất (StackTrace, Breadcrumbs, Cấu hình máy, Tags)
    /// </summary>
    [HttpGet("{issueId}/latest")]
    [AllowAnonymous]
    public async Task<IActionResult> GetIssueLatestEvent(string issueId)
    {
        var (token, _, _) = GetSentryConfig();
        if (string.IsNullOrEmpty(token))
            return BadRequest(new { error = "Sentry AuthToken chưa được cấu hình" });

        try
        {
            var client = CreateSentryClient(token);
            var url = $"https://sentry.io/api/0/issues/{issueId}/events/latest/";
            var response = await client.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                var errBody = await response.Content.ReadAsStringAsync();
                return StatusCode((int)response.StatusCode, new { error = "Lỗi khi lấy chi tiết sự kiện từ Sentry", details = errBody });
            }

            var jsonStream = await response.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(jsonStream);
            var root = doc.RootElement;

            // 1. Tags
            var tags = new Dictionary<string, string>();
            if (root.TryGetProperty("tags", out var tagsElem) && tagsElem.ValueKind == JsonValueKind.Array)
            {
                foreach (var t in tagsElem.EnumerateArray())
                {
                    var k = t.TryGetProperty("key", out var keyProp) ? keyProp.GetString() ?? "" : "";
                    var v = t.TryGetProperty("value", out var valProp) ? valProp.GetString() ?? "" : "";
                    if (!string.IsNullOrEmpty(k)) tags[k] = v;
                }
            }

            // 2. Contexts (Device, OS, GPU, App)
            var contexts = new Dictionary<string, object>();
            if (root.TryGetProperty("contexts", out var ctxElem) && ctxElem.ValueKind == JsonValueKind.Object)
            {
                contexts = JsonSerializer.Deserialize<Dictionary<string, object>>(ctxElem.GetRawText()) ?? new();
            }

            // 3. User
            var user = new Dictionary<string, object>();
            if (root.TryGetProperty("user", out var userElem) && userElem.ValueKind == JsonValueKind.Object)
            {
                user = JsonSerializer.Deserialize<Dictionary<string, object>>(userElem.GetRawText()) ?? new();
            }

            // 4. Breadcrumbs & Exception StackTrace từ entries
            var breadcrumbs = new List<JsonElement>();
            JsonElement? exceptionData = null;
            JsonElement? messageData = null;

            if (root.TryGetProperty("entries", out var entriesElem) && entriesElem.ValueKind == JsonValueKind.Array)
            {
                foreach (var entry in entriesElem.EnumerateArray())
                {
                    var type = entry.TryGetProperty("type", out var typeProp) ? typeProp.GetString() : "";
                    if (type == "breadcrumbs" && entry.TryGetProperty("data", out var bData))
                    {
                        if (bData.TryGetProperty("values", out var vals) && vals.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var b in vals.EnumerateArray())
                            {
                                breadcrumbs.Add(b.Clone());
                            }
                        }
                    }
                    else if (type == "exception" && entry.TryGetProperty("data", out var excData))
                    {
                        exceptionData = excData.Clone();
                    }
                    else if (type == "message" && entry.TryGetProperty("data", out var msgData))
                    {
                        messageData = msgData.Clone();
                    }
                }
            }

            return Ok(new
            {
                success = true,
                id = root.TryGetProperty("id", out var idProp) ? idProp.GetString() : "",
                eventID = root.TryGetProperty("eventID", out var evProp) ? evProp.GetString() : "",
                message = root.TryGetProperty("message", out var msgProp) ? msgProp.GetString() : "",
                dateCreated = root.TryGetProperty("dateCreated", out var dcProp) ? dcProp.GetString() : "",
                tags,
                contexts,
                user,
                breadcrumbs,
                exception = exceptionData,
                formattedMessage = messageData
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ngoại lệ khi lấy chi tiết Issue {IssueId}", issueId);
            return StatusCode(500, new { error = "Lỗi khi xử lý chi tiết sự kiện", message = ex.Message });
        }
    }
}

public class SentryIssueSummaryDto
{
    public string Id { get; set; } = "";
    public string ShortId { get; set; } = "";
    public string Title { get; set; } = "";
    public string Culprit { get; set; } = "";
    public string Level { get; set; } = "";
    public string Status { get; set; } = "";
    public string Count { get; set; } = "";
    public int UserCount { get; set; }
    public string FirstSeen { get; set; } = "";
    public string LastSeen { get; set; } = "";
    public string Permalink { get; set; } = "";
}
