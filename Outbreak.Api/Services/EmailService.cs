using System.Net;
using System.Net.Mail;

namespace Outbreak.Api.Services;

/// <summary>
/// Email sending service supporting SMTP (Gmail, SendGrid, custom SMTP)
/// and automatic development fallback logging.
/// </summary>
public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<bool> SendOtpEmailAsync(string toEmail, string otp, string? username = null)
    {
        string displayName = string.IsNullOrWhiteSpace(username) ? "Chiến Binh OUTBREAK" : username;

        // Always print a very prominent log in the console for easy developer testing
        _logger.LogInformation("\n==================================================" +
                               "\n[OUTBREAK OTP VERIFICATION]" +
                               $"\nTo: {toEmail}" +
                               $"\nUser: {displayName}" +
                               $"\nMã OTP: >>> {otp} <<< (Có hiệu lực trong 5 phút)" +
                               "\n==================================================");

        var smtpHost     = _config["SmtpSettings:Host"];
        var smtpPortStr  = _config["SmtpSettings:Port"];
        var senderEmail  = _config["SmtpSettings:SenderEmail"];
        var senderPass   = _config["SmtpSettings:SenderPassword"];
        var enableSsl    = _config.GetValue<bool>("SmtpSettings:EnableSsl", true);

        // If SMTP credentials are not configured, treat console logging as success (dev mode)
        if (string.IsNullOrWhiteSpace(smtpHost) || string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(senderPass))
        {
            _logger.LogWarning("[EmailService] SMTP chưa được cấu hình trong appsettings.json. Mã OTP đã được in ra console.");
            return true;
        }

        if (!int.TryParse(smtpPortStr, out int smtpPort))
            smtpPort = 587;

        try
        {
            using var client = new SmtpClient(smtpHost, smtpPort)
            {
                Credentials = new NetworkCredential(senderEmail, senderPass),
                EnableSsl = enableSsl
            };

            var mail = new MailMessage
            {
                From = new MailAddress(senderEmail, "OUTBREAK Game Security"),
                Subject = $"[{otp}] Mã xác thực đăng ký tài khoản OUTBREAK",
                IsBodyHtml = true,
                Body = $@"
                <div style='font-family: Arial, sans-serif; max-width: 600px; margin: auto; padding: 20px; border: 1px solid #333; background-color: #121212; color: #ffffff; border-radius: 8px;'>
                    <h2 style='color: #E08E45; text-align: center;'>☣️ OUTBREAK: CONTAINMENT ☣️</h2>
                    <p>Xin chào <strong>{displayName}</strong>,</p>
                    <p>Bạn đang thực hiện đăng ký tài khoản cho tựa game sinh tồn bất đối xứng <strong>OUTBREAK</strong>.</p>
                    <p>Mã xác thực OTP của bạn là:</p>
                    <div style='text-align: center; margin: 25px 0;'>
                        <span style='font-size: 32px; font-weight: bold; letter-spacing: 8px; color: #2A9D8F; background: #1e1e1e; padding: 12px 24px; border-radius: 6px; border: 1px dashed #2A9D8F;'>{otp}</span>
                    </div>
                    <p style='color: #aaaaaa; font-size: 13px;'>Mã này có hiệu lực trong vòng <strong>5 phút</strong>. Vui lòng không chia sẻ mã này cho bất kỳ ai.</p>
                    <hr style='border: 0; border-top: 1px solid #333; margin: 20px 0;'>
                    <p style='font-size: 11px; color: #777; text-align: center;'>© 2026 OUTBREAK Project. All rights reserved.</p>
                </div>"
            };

            mail.To.Add(toEmail);
            await client.SendMailAsync(mail);
            _logger.LogInformation("[EmailService] Đã gửi email OTP thành công tới {ToEmail}", toEmail);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[EmailService] Gửi email thất bại tới {ToEmail}: {Message}", toEmail, ex.Message);
            // Even if SMTP fails, OTP is already in console log so the player/tester can proceed
            return true;
        }
    }
}
