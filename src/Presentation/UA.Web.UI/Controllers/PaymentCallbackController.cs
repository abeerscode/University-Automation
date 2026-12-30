using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using UA.Facade.DTO.Finance;
using UA.Facade.Interface.Finance;
using UA.Web.UI.Infrastructure.RateLimiting;

namespace UA.Web.UI.Controllers;

/// <summary>Where a payment gateway reports what became of a payment (SR-19, NFR-INT-01). The signature stands in for a sign-in.</summary>
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[EnableRateLimiting(RateLimits.PerGateway)]
public class PaymentCallbackController(IGatewayCallbackService callbacks) : Controller
{
    private const int MaxBytes = 16 * 1024;

    [HttpPost("/payments/callback/{gateway}")]
    [RequestSizeLimit(MaxBytes)]
    public async Task<IActionResult> Receive(string gateway, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var payload = await reader.ReadToEndAsync(cancellationToken);
        return await callbacks.ReceiveAsync(gateway, payload, Request.Headers["X-Signature"].FirstOrDefault(), cancellationToken) switch
        {
            CallbackResult.Accepted => Ok(),
            CallbackResult.Rejected => BadRequest(),
            _ => NotFound()
        };
    }
}
