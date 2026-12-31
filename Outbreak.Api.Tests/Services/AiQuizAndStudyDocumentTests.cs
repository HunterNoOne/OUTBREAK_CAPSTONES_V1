using System.Net;
using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Outbreak.Api.Controllers;
using Outbreak.Api.DTOs.Educational;
using Outbreak.Api.Services;
using Xunit;

namespace Outbreak.Api.Tests.Services;

/// <summary>
/// Unit & Integration Tests for Gemini AI Dynamic Quiz Generation (AI-01 / ADR-05),
/// Study Document Upload Validation & Safety Moderation (BR-23 / UC-28),
/// and Sentry Runtime Error Log Monitoring (UC-24).
/// </summary>
public sealed class AiQuizAndStudyDocumentTests
{
    private sealed class MockHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }

    private sealed class SingleClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class StubAuthenticator(string? uid) : IRequestAuthenticator
    {
        public Task<string?> AuthenticateAsync(HttpRequest request) => Task.FromResult(uid);
    }

    private sealed class StubAiQuizService : IAiQuizService
    {
        public QuizQuestionDto[]? NextQuestions { get; set; }
        public string? NextRejection { get; set; }

        public Task<QuizQuestionDto[]?> GenerateQuestionsAsync(int count = 10, string? category = null, CancellationToken ct = default) =>
            Task.FromResult(NextQuestions);

        public Task<(QuizQuestionDto[]? Questions, string? RejectionReason)> GenerateFromDocumentAsync(
            string? documentText, string? pdfBase64, string subject = "health", int count = 12, CancellationToken ct = default) =>
            Task.FromResult((NextQuestions, NextRejection));
    }

    private static IConfiguration BuildConfig(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private static GeminiAiQuizService CreateGeminiService(Func<HttpRequestMessage, HttpResponseMessage> responder, string? apiKey = "fake_gemini_key")
    {
        var client = new HttpClient(new MockHttpHandler(responder));
        var cfg = BuildConfig(new Dictionary<string, string?>
        {
            ["Gemini:ApiKey"] = apiKey,
            ["Gemini:BaseUrl"] = "https://gemini.mock.local"
        });
        return new GeminiAiQuizService(client, cfg, NullLogger<GeminiAiQuizService>.Instance);
    }

    private static string WrapGeminiTextCandidate(string innerJson) =>
        System.Text.Json.JsonSerializer.Serialize(new
        {
            candidates = new[]
            {
                new { content = new { parts = new[] { new { text = innerJson } } } }
            }
        });

    [Fact]
    public async Task UTF14_UTCID01_GeminiAiQuizService_ParsesMarkdownWrappedJsonAndShuffles4Options()
    {
        string quizArray = """
            ```json
            [
              {
                "contentId": "ai_q_001",
                "question": "Rửa tay bằng xà phòng tối thiểu bao nhiêu giây để diệt khuẩn hiệu quả?",
                "correctAnswer": "Ít nhất 20 đến 30 giây dưới vòi nước sạch",
                "distractors": ["Chỉ cần 3 giây", "Rửa khô không cần nước", "Chỉ rửa đầu ngón tay 5 giây"],
                "explanation": "WHO khuyến nghị rửa tay tối thiểu 20-30 giây với xà phòng.",
                "category": "prevention"
              },
              {
                "contentId": "ai_q_002",
                "question": "Khoảng cách an toàn tối thiểu khi tiếp xúc người nghi nhiễm bệnh hô hấp?",
                "correctAnswer": "Từ 2 mét trở lên và đeo khẩu trang y tế",
                "distractors": ["Đứng sát dưới 0.5 mét", "Không cần giữ khoảng cách", "Chỉ cần nhắm mắt"],
                "explanation": "Khoảng cách 2m giảm nguy cơ giọt bắn đường hô hấp.",
                "category": "quarantine"
              }
            ]
            ```
            """;

        var svc = CreateGeminiService(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(WrapGeminiTextCandidate(quizArray), Encoding.UTF8, "application/json")
        });

        var result = await svc.GenerateQuestionsAsync(count: 2, category: "prevention");

        Assert.NotNull(result);
        Assert.Equal(2, result.Length);
        foreach (var q in result)
        {
            Assert.StartsWith("ai_q_", q.ContentId);
            Assert.Equal(4, q.Options.Length);
            Assert.InRange(q.CorrectIndex, 0, 3);
            Assert.False(string.IsNullOrWhiteSpace(q.Explanation));
        }
        Assert.Equal("Ít nhất 20 đến 30 giây dưới vòi nước sạch", result[0].Options[result[0].CorrectIndex]);
    }

    [Fact]
    public async Task UTF14_UTCID02_GeminiAiQuizService_FiltersMalformedDistractorsAndDeduplicates()
    {
        // 1 valid item, 1 duplicate of item 1, and 1 malformed item with only 2 distractors
        string quizArray = """
            [
              {
                "contentId": "ai_q_1",
                "question": "Vắc-xin hoạt động theo cơ chế nào?",
                "correctAnswer": "Kích thích hệ miễn dịch tạo kháng thể chủ động",
                "distractors": ["Thay thế hoàn toàn bạch cầu", "Gây mất trí nhớ tạm thời", "Làm tăng đường huyết"],
                "explanation": "Vắc-xin huấn luyện hệ miễn dịch nhận diện mầm bệnh.",
                "category": "vaccination"
              },
              {
                "contentId": "ai_q_dup",
                "question": "Vac-xin hoat dong theo co che nao?",
                "correctAnswer": "Kích thích hệ miễn dịch tạo kháng thể chủ động",
                "distractors": ["A", "B", "C"],
                "explanation": "Trùng câu hỏi sau khi chuẩn hóa tiếng Việt.",
                "category": "vaccination"
              },
              {
                "contentId": "ai_q_bad",
                "question": "Câu hỏi thiếu phương án nhiễu?",
                "correctAnswer": "Đúng",
                "distractors": ["Sai 1", "Sai 2"],
                "explanation": "Chỉ có 2 distractors nên phải bị loại.",
                "category": "prevention"
              }
            ]
            """;

        var svc = CreateGeminiService(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(WrapGeminiTextCandidate(quizArray), Encoding.UTF8, "application/json")
        });

        var result = await svc.GenerateQuestionsAsync(count: 2);

        Assert.NotNull(result);
        Assert.Single(result); // Duplicate and 2-distractor items rejected
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, "upstream 503")]
    [InlineData(HttpStatusCode.InternalServerError, "upstream 500")]
    [InlineData(HttpStatusCode.OK, "{broken_json_response")]
    [InlineData(HttpStatusCode.OK, """{"candidates":[]}""")]
    public async Task UTF14_UTCID03_GeminiAiQuizService_UpstreamFailureOrMalformedJson_ReturnsNullGracefully(
        HttpStatusCode status, string rawBody)
    {
        var svc = CreateGeminiService(_ => new HttpResponseMessage(status)
        {
            Content = new StringContent(rawBody, Encoding.UTF8, "application/json")
        });

        var result = await svc.GenerateQuestionsAsync(count: 5);
        Assert.Null(result); // Triggers EducationalService pre-seeded fallback per AI-01
    }

    [Fact]
    public async Task UTF14_UTCID04_GeminiAiQuizService_MissingApiKey_SkipsCallAndReturnsNull()
    {
        bool httpCalled = false;
        var svc = CreateGeminiService(_ =>
        {
            httpCalled = true;
            return new HttpResponseMessage(HttpStatusCode.OK);
        }, apiKey: "");

        Assert.Null(await svc.GenerateQuestionsAsync(5));
        Assert.False(httpCalled);
    }

    [Fact]
    public void UTF14_UTCID06_VietnameseNormalizationAndJaccardSimilarity_DetectNearDuplicates()
    {
        string norm1 = GeminiAiQuizService.NormalizeVietnamese("Đeo khẩu trang Y TẾ đúng cách!");
        string norm2 = GeminiAiQuizService.NormalizeVietnamese("deo khau trang y te dung cach");
        Assert.Equal(norm1, norm2);
        Assert.Equal(GeminiAiQuizService.ComputeSha256(norm1), GeminiAiQuizService.ComputeSha256(norm2));

        double jaccard = GeminiAiQuizService.ComputeJaccard(
            GeminiAiQuizService.Tokenize("rua tay bang xa phong duoi voi nuoc sach"),
            GeminiAiQuizService.Tokenize("rua tay bang xa phong voi nuoc sach"));
        Assert.True(jaccard >= 0.7);
    }

    [Fact]
    public async Task EducationalController_Guards_EnforceAuthAndEmptyAnswers()
    {
        var unauthCtrl = new EducationalController(null!, new StubAuthenticator(null), NullLogger<EducationalController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        Assert.IsType<UnauthorizedObjectResult>(await unauthCtrl.GetUserStats());
        Assert.IsType<UnauthorizedObjectResult>(await unauthCtrl.GetReviewSession(10));

        var authedCtrl = new EducationalController(null!, new StubAuthenticator("u1"), NullLogger<EducationalController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        Assert.IsType<BadRequestObjectResult>(
            await authedCtrl.SubmitQuiz(new QuizSubmitRequest("sess_1", "u1", Array.Empty<QuizAnswerDto>())));
    }

    [Fact]
    public async Task SentryLogsController_ValidatesConfigRoleProtectionAndParsesIssueFeed()
    {
        var auth = typeof(SentryLogsController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(auth);
        Assert.Contains("admin", auth.Roles!, StringComparison.OrdinalIgnoreCase);

        // Missing token -> 400 BadRequest
        var emptyCfg = BuildConfig(new Dictionary<string, string?> { ["Sentry:AuthToken"] = "" });
        var noTokenCtrl = new SentryLogsController(new SingleClientFactory(new HttpClient()), emptyCfg, NullLogger<SentryLogsController>.Instance);
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SENTRY_AUTH_TOKEN")))
        {
            Assert.IsType<BadRequestObjectResult>(await noTokenCtrl.GetSentryIssues(10));
        }

        // Configured token + mocked Sentry JSON array -> 200 OK
        string sentryJson = """
            [{"id":"101","shortId":"OUTBREAK-1","title":"NullReferenceException","culprit":"MatchController","level":"error","status":"unresolved","count":"3","userCount":2,"firstSeen":"2026-12-01T00:00:00Z","lastSeen":"2026-12-28T00:00:00Z","permalink":"https://sentry.io/issues/101"}]
            """;
        var client = new HttpClient(new MockHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(sentryJson, Encoding.UTF8, "application/json")
        }));
        var cfg = BuildConfig(new Dictionary<string, string?>
        {
            ["Sentry:AuthToken"] = "sentry_test_token",
            ["Sentry:OrganizationSlug"] = "outbreak-org",
            ["Sentry:ProjectSlug"] = "outbreak-api"
        });
        var ctrl = new SentryLogsController(new SingleClientFactory(client), cfg, NullLogger<SentryLogsController>.Instance);

        var ok = Assert.IsType<OkObjectResult>(await ctrl.GetSentryIssues(5));
        Assert.NotNull(ok.Value);
        var valType = ok.Value.GetType();
        Assert.Equal(true, valType.GetProperty("success")?.GetValue(ok.Value));
        Assert.Equal(1, valType.GetProperty("total")?.GetValue(ok.Value));
    }
}
