using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Outbreak.Api.DTOs.Payments;
using Outbreak.Api.Services;

namespace Outbreak.Api.Controllers;

[ApiController]
[Route("api/payments")]
[Produces("application/json")]
public class PaymentsController : ControllerBase
{
    private readonly IPayOsService _payOsService;
    private readonly IRequestAuthenticator _authenticator;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(
        IPayOsService payOsService,
        IRequestAuthenticator authenticator,
        ILogger<PaymentsController> logger)
    {
        _payOsService = payOsService;
        _authenticator = authenticator;
        _logger = logger;
    }

    [HttpGet("packages")]
    [AllowAnonymous]
    public IActionResult GetPackages()
    {
        return Ok(_payOsService.GetPackages());
    }

    [HttpPost("payos/create-link")]
    public async Task<IActionResult> CreatePayOsLink([FromBody] CreatePayOsLinkRequest request, CancellationToken ct)
    {
        string? uid = await _authenticator.AuthenticateAsync(Request);
        if (string.IsNullOrEmpty(uid))
            return Unauthorized(new { error = "Invalid or expired session/token." });

        try
        {
            var result = await _payOsService.CreatePaymentLinkAsync(uid, request.PackageId, ct);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Payments] Failed to create PayOS link for uid={Uid}", uid);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Failed to create payment link." });
        }
    }

    [HttpGet("payos/{orderCode:long}/status")]
    public async Task<IActionResult> GetOrderStatus(long orderCode, CancellationToken ct)
    {
        string? uid = await _authenticator.AuthenticateAsync(Request);
        if (string.IsNullOrEmpty(uid))
            return Unauthorized(new { error = "Invalid or expired session/token." });

        var status = await _payOsService.GetOrderStatusAsync(uid, orderCode, ct);
        if (status == null)
            return NotFound(new { error = "Order not found." });

        return Ok(status);
    }

    [HttpPost("payos/webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> HandleWebhook([FromBody] PayOsWebhookPayload payload, CancellationToken ct)
    {
        var (success, message) = await _payOsService.ProcessWebhookAsync(payload, ct);
        if (!success)
            return BadRequest(new { error = message });

        return Ok(new { success = true, message });
    }
}
