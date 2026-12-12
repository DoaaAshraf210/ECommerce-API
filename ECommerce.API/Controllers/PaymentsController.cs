using ECommerce.API.Extensions;
using ECommerce.Application.DTOs.Payments;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.API.Controllers
{
    [ApiController]
    [Authorize]
    public class PaymentsController : ControllerBase
    {
        private readonly IPaymentService _payments;
        public PaymentsController(IPaymentService payments) => _payments = payments;

        [HttpPost("api/orders/{orderId:int}/pay")]
        [EnableRateLimiting("auth")]
        public async Task<ActionResult<PaymentLinkDto>> Pay(int orderId, CancellationToken ct)
            => Ok(await _payments.StartCardPaymentAsync(User.GetUserId(), orderId, ct));
    }
}
