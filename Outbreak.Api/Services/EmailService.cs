using System.Net;
using System.Net.Http.Json;

namespace Outbreak.Api.Services;

public class EmailService : IEmailService
{
    private const string BrevoEndpoint = "https://api.brevo.com/v3/smtp/email";
    private const string DefaultSenderName = "OUTBREAK";
    private const string DefaultSenderEmail = "outbreak.securi@gmail.com";

    private readonly IConfiguration _config;
    private readonly IHostEnvironment _env;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<EmailService> _logger;

    public EmailService(
        IConfiguration config,
        IHostEnvironment env,
        IHttpClientFactory httpClientFactory,
        ILogger<EmailService> logger)
    {
        _config            = config;
        _env               = env;
        _httpClientFactory = httpClientFactory;
        _logger            = logger;
    }

    public async Task<bool> SendOtpEmailAsync(
        string toEmail,
        string otp,
        OtpPurpose purpose = OtpPurpose.Register,
        string? username = null)
    {
        string displayName = string.IsNullOrWhiteSpace(username) ? "Chiến Binh OUTBREAK" : username.Trim();
        string purposeLabel = purpose == OtpPurpose.ResetPassword ? "RESET PASSWORD" : "REGISTER";

        if (_env.IsDevelopment())
        {
            _logger.LogInformation(
                "\n==================================================" +
                $"\n[OUTBREAK OTP VERIFICATION - {purposeLabel}]" +
                $"\nTo: {toEmail}" +
                $"\nUser: {displayName}" +
                $"\nMã OTP: >>> {otp} <<< (Có hiệu lực trong {AuthSecurityHelper.OtpExpiryMinutes} phút)" +
                "\n==================================================");
        }
        else
        {
            _logger.LogInformation("[EmailService] Preparing {Purpose} OTP email for {ToEmail}", purpose, toEmail);
        }

        string? apiKey = _config["EmailSettings:BrevoApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            apiKey = Environment.GetEnvironmentVariable("BREVO_API_KEY");

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            if (_env.IsDevelopment())
            {
                _logger.LogWarning("[EmailService] BrevoApiKey chưa được cấu hình. Mã OTP đã được in ra console (Development).");
                return true;
            }

            _logger.LogError("[EmailService] BrevoApiKey chưa được cấu hình trong môi trường non-Development. Không thể gửi OTP tới {ToEmail}.", toEmail);
            return false;
        }

        string senderName = _config["EmailSettings:SenderName"] ?? "";
        if (string.IsNullOrWhiteSpace(senderName))
            senderName = DefaultSenderName;

        string senderEmail = _config["EmailSettings:SenderEmail"] ?? "";
        if (string.IsNullOrWhiteSpace(senderEmail))
            senderEmail = DefaultSenderEmail;

        try
        {
            var client = _httpClientFactory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, BrevoEndpoint);
            request.Headers.Add("api-key", apiKey.Trim());
            request.Content = JsonContent.Create(new
            {
                sender      = new { name = senderName.Trim(), email = senderEmail.Trim() },
                to          = new[] { new { email = toEmail, name = displayName } },
                subject     = BuildOtpEmailSubject(otp, purpose),
                htmlContent = BuildOtpEmailHtml(displayName, otp, purpose)
            });

            using var response = await client.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                string body = await response.Content.ReadAsStringAsync();
                _logger.LogError(
                    "[EmailService] Brevo API trả về {StatusCode} khi gửi tới {ToEmail}: {Body}",
                    (int)response.StatusCode,
                    toEmail,
                    body);
                return false;
            }

            _logger.LogInformation("[EmailService] Đã gửi email OTP ({Purpose}) qua Brevo tới {ToEmail}", purpose, toEmail);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[EmailService] Gửi email qua Brevo thất bại tới {ToEmail}: {Message}", toEmail, ex.Message);
            return false;
        }
    }

    internal static string BuildOtpEmailSubject(string otp, OtpPurpose purpose) => purpose switch
    {
        OtpPurpose.ResetPassword => $"[{otp}] Mã xác thực đặt lại mật khẩu OUTBREAK",
        _                        => $"[{otp}] Mã xác thực đăng ký tài khoản OUTBREAK"
    };

    internal static string BuildOtpEmailHtml(string displayName, string otp, OtpPurpose purpose = OtpPurpose.Register)
    {
        string safeDisplayName = WebUtility.HtmlEncode(displayName);
        string safeOtp         = WebUtility.HtmlEncode(otp);
        string actionText      = purpose == OtpPurpose.ResetPassword
            ? "Bạn đang thực hiện yêu cầu <strong>đặt lại mật khẩu</strong> cho tài khoản game <strong>OUTBREAK</strong>."
            : "Bạn đang thực hiện <strong>đăng ký tài khoản</strong> cho tựa game sinh tồn bất đối xứng <strong>OUTBREAK</strong>.";

        return $@"
                <div style='font-family: Arial, sans-serif; max-width: 600px; margin: auto; padding: 20px; border: 1px solid #333; background-color: #121212; color: #ffffff; border-radius: 8px;'>
                    <h2 style='color: #E08E45; text-align: center;'> OUTBREAK: CONTAINMENT </h2>
                    <p>Xin chào <strong>{safeDisplayName}</strong>,</p>
                    <p>{actionText}</p>
                    <p>Mã xác thực OTP của bạn là:</p>
                    <div style='text-align: center; margin: 25px 0;'>
                        <span style='font-size: 32px; font-weight: bold; letter-spacing: 8px; color: #2A9D8F; background: #1e1e1e; padding: 12px 24px; border-radius: 6px; border: 1px dashed #2A9D8F;'>{safeOtp}</span>
                    </div>
                    <p style='color: #aaaaaa; font-size: 13px;'>Mã này có hiệu lực trong vòng <strong>{AuthSecurityHelper.OtpExpiryMinutes} phút</strong>. Vui lòng không chia sẻ mã này cho bất kỳ ai.</p>
                    <hr style='border: 0; border-top: 1px solid #333; margin: 20px 0;'>
                    <p style='font-size: 11px; color: #777; text-align: center;'>© 2026 OUTBREAK Project. All rights reserved.</p>
                </div>";
    }
}
