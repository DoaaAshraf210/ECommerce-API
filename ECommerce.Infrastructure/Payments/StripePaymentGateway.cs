using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Payments;
using ECommerce.Infrastructure.Payments;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;

public class StripePaymentGateway : IPaymentGateway
{
    private readonly StripeSettings _s;
    private readonly StripeClient _client;
    private readonly ILogger<StripePaymentGateway> _logger;

    public StripePaymentGateway(IOptions<StripeSettings> options, ILogger<StripePaymentGateway> logger)
    {
        _s = options.Value;
        _client = new StripeClient(_s.SecretKey);
        _logger = logger;
    }

    public string Name => "Stripe";
    public bool IsEnabled => true;
    public string Currency => _s.Currency.ToLowerInvariant();

    public async Task<GatewaySession> CreateCheckoutSessionAsync(GatewaySessionRequest r, CancellationToken ct = default)
    {
        var options = new SessionCreateOptions
        {
            Mode = "payment",
            ClientReferenceId = r.OrderId.ToString(),
            CustomerEmail = r.CustomerEmail,
            SuccessUrl = r.SuccessUrl,
            CancelUrl = r.CancelUrl,
            ExpiresAt = r.ExpiresAtUtc,
            Metadata = new Dictionary<string, string>
            {
                ["orderId"] = r.OrderId.ToString(),
                ["orderNumber"] = r.OrderNumber
            },
            LineItems = r.Items.Select(i => new SessionLineItemOptions
            {
                Quantity = i.Quantity,
                PriceData = new SessionLineItemPriceDataOptions
                {
                    Currency = Currency,
                    UnitAmount = i.UnitAmountMinor,
                    ProductData = new SessionLineItemPriceDataProductDataOptions { Name = i.Name }
                }
            }).ToList()
        };

        try
        {
            var session = await new SessionService(_client).CreateAsync(options, cancellationToken: ct);
            return new GatewaySession(session.Id, session.Url);
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Stripe refused to create a checkout session. OrderId: {OrderId}", r.OrderId);
            throw new BadRequestException("Could not start the card payment. Please try again.");
        }
    }

    public async Task ExpireSessionAsync(string sessionId, CancellationToken ct = default)
        => await new SessionService(_client).ExpireAsync(sessionId, cancellationToken: ct);

    public async Task<GatewaySessionState> GetSessionStateAsync(string sessionId, CancellationToken ct = default)
    {
        var session = await new SessionService(_client).GetAsync(sessionId, cancellationToken: ct);

        var status = session.PaymentStatus == "paid" ? GatewaySessionStatus.Paid
                   : session.Status == "expired" ? GatewaySessionStatus.Expired
                   : GatewaySessionStatus.Open;

        return new GatewaySessionState(status, session.PaymentIntentId);
    }

    public async Task RefundAsync(string paymentId, CancellationToken ct = default)
        => await new RefundService(_client).CreateAsync(
            new RefundCreateOptions { PaymentIntent = paymentId },
            new RequestOptions { IdempotencyKey = $"refund-{paymentId}" },
            ct);

    public GatewayEvent ParseWebhook(string payload, string signatureHeader)
    {
        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(
                payload, signatureHeader, _s.WebhookSecret, throwOnApiVersionMismatch: false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Rejected a webhook: {Reason}", ex.Message);
            throw new InvalidWebhookSignatureException();
        }

        if (stripeEvent.Data.Object is not Session session)
            return new GatewayEvent(stripeEvent.Id, GatewayEventType.Ignored, null, null, 0, null);

        return stripeEvent.Type switch
        {
            "checkout.session.completed" or "checkout.session.async_payment_succeeded"
                when session.PaymentStatus == "paid"
                => new GatewayEvent(stripeEvent.Id, GatewayEventType.PaymentSucceeded,
                    session.Id, session.PaymentIntentId, session.AmountTotal ?? 0, session.Currency),

            "checkout.session.expired"
                => new GatewayEvent(stripeEvent.Id, GatewayEventType.SessionExpired, session.Id, null, 0, null),

            _ => new GatewayEvent(stripeEvent.Id, GatewayEventType.Ignored, session.Id, null, 0, null)
        };
    }
}