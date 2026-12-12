using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Payments;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Infrastructure.Payments
{
    public sealed class DisabledPaymentGateway : IPaymentGateway
    {
        public string Name => "None";
        public bool IsEnabled => false;
        public string Currency => "egp";

        public Task<GatewaySession> CreateCheckoutSessionAsync(GatewaySessionRequest request, CancellationToken ct = default)
            => throw new BadRequestException("Card payments are not configured.");

        public Task ExpireSessionAsync(string sessionId, CancellationToken ct = default)
            => throw new BadRequestException("Card payments are not configured.");

        public Task<GatewaySessionState> GetSessionStateAsync(string sessionId, CancellationToken ct = default)
            => throw new BadRequestException("Card payments are not configured.");

        public Task RefundAsync(string paymentId, CancellationToken ct = default)
            => throw new BadRequestException("Card payments are not configured.");

        public GatewayEvent ParseWebhook(string payload, string signatureHeader)
            => throw new BadRequestException("Card payments are not configured.");
    }
}
