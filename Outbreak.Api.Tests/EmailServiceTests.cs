using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Outbreak.Api.Services;
using Xunit;

namespace Outbreak.Api.Tests;

public class EmailServiceTests
{
    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "Outbreak.Api.Tests";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;
        public HttpRequestMessage? LastRequest { get; private set; }
        public string? LastBody { get; private set; }

        public StubHttpMessageHandler(HttpStatusCode statusCode) => _statusCode = statusCode;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            LastBody = request.Content != null ? await request.Content.ReadAsStringAsync(cancellationToken) : null;
            return new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent("{\"messageId\":\"<msg-123@brevo>\"}")
            };
        }
    }

    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;
        public StubHttpClientFactory(HttpMessageHandler handler) => _handler = handler;
        public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false);
    }

    private static IConfiguration BuildConfig(string apiKey = "", string senderName = "", string senderEmail = "") =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["EmailSettings:BrevoApiKey"] = apiKey,
                ["EmailSettings:SenderName"] = senderName,
                ["EmailSettings:SenderEmail"] = senderEmail
            })
            .Build();

    [Theory]
    [InlineData(OtpPurpose.Register)]
    [InlineData(OtpPurpose.ResetPassword)]
    public async Task SendOtpEmailAsync_DevelopmentWithoutApiKey_ReturnsTrue(OtpPurpose purpose)
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.Created);
        var service = new EmailService(
            BuildConfig(),
            new FakeHostEnvironment { EnvironmentName = Environments.Development },
            new StubHttpClientFactory(handler),
            NullLogger<EmailService>.Instance);

        bool sent = await service.SendOtpEmailAsync("dev@outbreak.local", "123456", purpose, "DevPlayer");
        Assert.True(sent);
        Assert.Null(handler.LastRequest);
    }

    [Theory]
    [InlineData(OtpPurpose.Register)]
    [InlineData(OtpPurpose.ResetPassword)]
    public async Task SendOtpEmailAsync_ProductionWithoutApiKey_ReturnsFalse(OtpPurpose purpose)
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.Created);
        var service = new EmailService(
            BuildConfig(),
            new FakeHostEnvironment { EnvironmentName = Environments.Production },
            new StubHttpClientFactory(handler),
            NullLogger<EmailService>.Instance);

        bool sent = await service.SendOtpEmailAsync("prod@outbreak.local", "123456", purpose, "ProdPlayer");
        Assert.False(sent);
        Assert.Null(handler.LastRequest);
    }

    [Fact]
    public async Task SendOtpEmailAsync_WithBrevoApiKey_PostsToBrevoEndpoint()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.Created);
        var service = new EmailService(
            BuildConfig("xkeysib-test-key", "OUTBREAK", "outbreak.securi@gmail.com"),
            new FakeHostEnvironment { EnvironmentName = Environments.Production },
            new StubHttpClientFactory(handler),
            NullLogger<EmailService>.Instance);

        bool sent = await service.SendOtpEmailAsync("player@gmail.com", "654321", OtpPurpose.Register, "Hunter");

        Assert.True(sent);
        Assert.NotNull(handler.LastRequest);
        Assert.Equal("https://api.brevo.com/v3/smtp/email", handler.LastRequest!.RequestUri!.ToString());
        Assert.True(handler.LastRequest.Headers.TryGetValues("api-key", out var keys));
        Assert.Equal("xkeysib-test-key", keys.Single());
        Assert.Contains("outbreak.securi@gmail.com", handler.LastBody);
        Assert.Contains("654321", handler.LastBody);
    }

    [Fact]
    public async Task SendOtpEmailAsync_WhenBrevoReturnsError_ReturnsFalse()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.Unauthorized);
        var service = new EmailService(
            BuildConfig("xkeysib-bad-key"),
            new FakeHostEnvironment { EnvironmentName = Environments.Production },
            new StubHttpClientFactory(handler),
            NullLogger<EmailService>.Instance);

        bool sent = await service.SendOtpEmailAsync("player@gmail.com", "654321", OtpPurpose.ResetPassword);
        Assert.False(sent);
    }

    [Fact]
    public void BuildOtpEmailSubject_DifferentiatesPurposes()
    {
        string registerSubject = EmailService.BuildOtpEmailSubject("111222", OtpPurpose.Register);
        string resetSubject = EmailService.BuildOtpEmailSubject("333444", OtpPurpose.ResetPassword);

        Assert.Contains("111222", registerSubject);
        Assert.Contains("đăng ký", registerSubject);
        Assert.Contains("333444", resetSubject);
        Assert.Contains("đặt lại mật khẩu", resetSubject);
    }

    [Fact]
    public void BuildOtpEmailHtml_EncodesUserInputAndReflectsPurpose()
    {
        string html = EmailService.BuildOtpEmailHtml("<script>alert(1)</script>", "654321", OtpPurpose.ResetPassword);

        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.Contains("654321", html);
        Assert.Contains("đặt lại mật khẩu", html);
    }
}
