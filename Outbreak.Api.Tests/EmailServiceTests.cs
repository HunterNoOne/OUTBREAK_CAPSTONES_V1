using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Outbreak.Api.Services;
using Xunit;

namespace Outbreak.Api.Tests;

public class EmailServiceTests
{
    [Fact]
    public void BuildOtpEmailHtml_HtmlEncodesDisplayNameAndOtp()
    {
        string maliciousName = "<script>alert('xss')</script><a href='https://evil.test'>Click</a>";
        string html = EmailService.BuildOtpEmailHtml(maliciousName, "123456");

        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain("<a href=", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.Contains("123456", html);
    }

    [Fact]
    public async Task SendOtpEmailAsync_WhenSmtpMissingInDevelopment_ReturnsTrueAndLogsOtp()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>()).Build();
        var env    = new FakeHostEnvironment { EnvironmentName = Environments.Development };
        var logger = new CapturingLogger<EmailService>();
        var svc    = new EmailService(config, env, logger);

        bool result = await svc.SendOtpEmailAsync("dev@outbreak.local", "777888", "DevUser");

        Assert.True(result);
        Assert.Contains(logger.Messages, m => m.Contains("777888"));
    }

    [Fact]
    public async Task SendOtpEmailAsync_WhenSmtpMissingInProduction_ReturnsFalseAndDoesNotLogOtp()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>()).Build();
        var env    = new FakeHostEnvironment { EnvironmentName = Environments.Production };
        var logger = new CapturingLogger<EmailService>();
        var svc    = new EmailService(config, env, logger);

        bool result = await svc.SendOtpEmailAsync("prod@outbreak.local", "999111", "ProdUser");

        Assert.False(result);
        Assert.DoesNotContain(logger.Messages, m => m.Contains("999111"));
    }

    [Fact]
    public async Task SendOtpEmailAsync_WhenSmtpFails_ReturnsFalse()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SmtpSettings:Host"]           = "127.0.0.1",
                ["SmtpSettings:Port"]           = "1",
                ["SmtpSettings:SenderEmail"]    = "noreply@outbreak.local",
                ["SmtpSettings:SenderPassword"] = "dummy-password",
                ["SmtpSettings:EnableSsl"]      = "false"
            })
            .Build();
        var env    = new FakeHostEnvironment { EnvironmentName = Environments.Production };
        var logger = new CapturingLogger<EmailService>();
        var svc    = new EmailService(config, env, logger);

        bool result = await svc.SendOtpEmailAsync("user@outbreak.local", "444555", "TestUser");

        Assert.False(result);
        Assert.DoesNotContain(logger.Messages, m => m.Contains("444555"));
    }

    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "Outbreak.Api.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = new();
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Messages.Add(formatter(state, exception));
    }
}
