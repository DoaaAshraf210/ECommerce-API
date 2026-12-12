namespace ECommerce.Application.Payments;

public sealed record GatewayLineItem(string Name, long UnitAmountMinor, int Quantity);

public sealed record GatewaySessionRequest(
    int OrderId, string OrderNumber, string CustomerEmail, IReadOnlyList<GatewayLineItem> Items,
    string SuccessUrl, string CancelUrl, DateTime ExpiresAtUtc);

public sealed record GatewaySession(string SessionId, string Url);

public enum GatewaySessionStatus { Open, Paid, Expired }
public sealed record GatewaySessionState(GatewaySessionStatus Status, string? PaymentId);

public enum GatewayEventType { Ignored, PaymentSucceeded, SessionExpired }
public sealed record GatewayEvent(
    string EventId, GatewayEventType Type, string? SessionId, string? PaymentId,
    long AmountMinor, string? Currency);

public interface IPaymentGateway
{
    string Name { get; }
    bool IsEnabled { get; }
    string Currency { get; }

    Task<GatewaySession> CreateCheckoutSessionAsync(GatewaySessionRequest request, CancellationToken ct = default);
    Task ExpireSessionAsync(string sessionId, CancellationToken ct = default);
    Task<GatewaySessionState> GetSessionStateAsync(string sessionId, CancellationToken ct = default);
    Task RefundAsync(string paymentId, CancellationToken ct = default);

    /// بيتحقق من التوقيع ويرمي InvalidWebhookSignatureException لو غلط
    GatewayEvent ParseWebhook(string payload, string signatureHeader);
}