using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.API.Controllers
{
    [ApiController]
    [AllowAnonymous]
    [DisableRateLimiting]
    [Route("api/payments/stripe/webhook")]
    public class StripeWebhookController : ControllerBase
    {
        private readonly IPaymentService _payments;
        public StripeWebhookController(IPaymentService payments) => _payments = payments;

        [HttpPost]
        public async Task<IActionResult> Receive(CancellationToken ct)
        {
            using var reader = new StreamReader(Request.Body);
            var payload = await reader.ReadToEndAsync(ct);

            await _payments.HandleWebhookAsync(payload, Request.Headers["Stripe-Signature"].ToString(), ct);
            return Ok();
        }
    }
}
