using ECommerce.Application.Common;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Payments;
using ECommerce.Application.Emails;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Payments;
using ECommerce.Domain.Entities;
using ECommerce.Domain.Enums;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Services
{
    public class PaymentService : IPaymentService
    {
        private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(31);  // Stripe بيشترط 30 دقيقة كحد أدنى
        private static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(45);

        private readonly IUnitOfWork _uow;
        private readonly IPaymentGateway _gateway;
        private readonly IUserDirectory _users;
        private readonly IEmailQueue _emails;
        private readonly IAppLinks _links;
        private readonly ILogger<PaymentService> _logger;

        public PaymentService(IUnitOfWork uow, IPaymentGateway gateway, IUserDirectory users,
            IEmailQueue emails, IAppLinks links, ILogger<PaymentService> logger)
        {
            _uow = uow; _gateway = gateway; _users = users;
            _emails = emails; _links = links; _logger = logger;
        }

        public bool CardPaymentsEnabled => _gateway.IsEnabled;

        // ===== Start Payment =====
        public async Task<PaymentLinkDto> StartCardPaymentAsync(Guid userId, int orderId, CancellationToken ct = default)
        {
            var order = await _uow.Orders.GetForPaymentAsync(orderId);
            if (order is null || order.UserId != userId)
                throw new NotFoundException("Order", orderId);

            if (order.PaymentMethod != PaymentMethod.Card)
                throw new ConflictException("This order is not a card order.");

            if (order.Status != OrderStatus.Pending || order.PaymentStatus == PaymentStatus.Paid)
                throw new ConflictException("This order can no longer be paid.");

            var stale = await _uow.Payments.GetPendingByOrderAsync(orderId);

            foreach (var old in stale)
            {
                var state = await _gateway.GetSessionStateAsync(old.ProviderSessionId, ct);

                if (state.Status == GatewaySessionStatus.Paid)
                    throw new ConflictException("Your payment was received and is being confirmed. Please refresh in a moment.");

                old.Status = PaymentStatus.Cancelled;
            }

            if (stale.Count > 0)
                await _uow.SaveChangesAsync(ct);                

            foreach (var old in stale)
            {
                try { await _gateway.ExpireSessionAsync(old.ProviderSessionId, ct); } 
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    var again = await _gateway.GetSessionStateAsync(old.ProviderSessionId, ct);
                    if (again.Status == GatewaySessionStatus.Paid)
                        throw new ConflictException("Your payment was received and is being confirmed. Please refresh in a moment.");

                    _logger.LogWarning(ex, "Could not expire the previous session. PaymentId: {PaymentId}", old.Id);
                }
            }
            var contact = await _users.GetContactAsync(userId, ct)
                ?? throw new NotFoundException("User", userId);

            var items = order.Items
                .Select(i => new GatewayLineItem(i.ProductName, ToMinor(i.UnitPrice), i.Quantity))
                .ToList();

            if (items.Sum(i => i.UnitAmountMinor * i.Quantity) != ToMinor(order.TotalAmount))
                throw new ConflictException("The order total does not match its items.");

            var expiresAt = DateTime.UtcNow + SessionLifetime;

            var session = await _gateway.CreateCheckoutSessionAsync(new GatewaySessionRequest(
                order.Id, order.OrderNumber, contact.Email, items,
                _links.PaymentSuccess(order.Id), _links.PaymentCancelled(order.Id), expiresAt), ct);

            await _uow.Payments.AddAsync(new Payment
            {
                OrderId = order.Id,
                Provider = _gateway.Name,
                ProviderSessionId = session.SessionId,
                Amount = order.TotalAmount,
                Currency = _gateway.Currency,
                ExpiresAtUtc = expiresAt
            });

            order.PaymentStatus = PaymentStatus.Pending;
            await _uow.SaveChangesAsync(ct);

            _logger.LogInformation("Card payment started. OrderId: {OrderId}", order.Id);
            return new PaymentLinkDto(session.Url, expiresAt);
        }

        // ===== الـ Webhook =====
        public async Task HandleWebhookAsync(string payload, string signatureHeader, CancellationToken ct = default)
        {
            GatewayEvent evt;
            try { evt = _gateway.ParseWebhook(payload, signatureHeader); _logger.LogInformation("Stripe webhook {EventId} parsed as {Type}", evt.EventId, evt.Type); }
            catch (InvalidWebhookSignatureException) { throw new BadRequestException("Invalid webhook signature."); }

            switch (evt.Type)
            {
                case GatewayEventType.PaymentSucceeded: await OnPaymentSucceededAsync(evt, ct); break;
                case GatewayEventType.SessionExpired: await OnSessionExpiredAsync(evt, ct); break;
            }
        }

        private async Task OnPaymentSucceededAsync(GatewayEvent evt, CancellationToken ct)
        {
            var payment = await _uow.Payments.GetBySessionIdAsync(evt.SessionId!);

            if (payment is null)
            {
                _logger.LogError("Webhook for an unknown payment session. EventId: {EventId}", evt.EventId);
                return;
            }

            if (payment.Status == PaymentStatus.Paid)
                return;                                                 

            if (evt.AmountMinor != ToMinor(payment.Amount)
                || !string.Equals(evt.Currency, payment.Currency, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogError("Payment amount/currency mismatch. PaymentId: {PaymentId}, EventId: {EventId}",
                    payment.Id, evt.EventId);
                return;
            }

            ApplyPaid(payment, payment.Order, evt.PaymentId);
            await _uow.SaveChangesAsync(ct);             

            _logger.LogInformation("Payment {PaymentId} confirmed for order {OrderId}", payment.Id, payment.OrderId);
            await QueueStatusEmailAsync(payment.Order);
        }

        private async Task OnSessionExpiredAsync(GatewayEvent evt, CancellationToken ct)
        {
            var payment = await _uow.Payments.GetBySessionIdAsync(evt.SessionId!);
            if (payment is null || payment.Status != PaymentStatus.Pending) return;

            payment.Status = PaymentStatus.Expired;

            if (payment.Order.Status == OrderStatus.Pending && payment.Order.PaymentStatus == PaymentStatus.Pending)
                payment.Order.PaymentStatus = PaymentStatus.Expired;    

            await _uow.SaveChangesAsync(ct);
        }

        // ===== Cancellation and Refund =====
        public async Task CancelPendingPaymentsAsync(Order order, CancellationToken ct = default)
        {
            if (order.PaymentMethod != PaymentMethod.Card || order.PaymentStatus == PaymentStatus.Paid) return;

            foreach (var payment in await _uow.Payments.GetPendingByOrderAsync(order.Id))
            {
                try { await _gateway.ExpireSessionAsync(payment.ProviderSessionId, ct); }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "Could not expire a payment session. PaymentId: {PaymentId}", payment.Id);
                }

                payment.Status = PaymentStatus.Cancelled;
            }

            order.PaymentStatus = PaymentStatus.Cancelled;
        }

        public async Task RefundAsync(Order order, CancellationToken ct = default)
        {
            var payment = await _uow.Payments.GetPaidByOrderAsync(order.Id)
                ?? throw new ConflictException("No confirmed card payment was found for this order.");

            await _gateway.RefundAsync(payment.ProviderPaymentId!, ct);

            payment.Status = PaymentStatus.Refunded;
            order.PaymentStatus = PaymentStatus.Refunded;
            _logger.LogInformation("Order {OrderId} refunded.", order.Id);
        }

        // ===== Matching (triggered by the Job) =====
        public Task<List<int>> GetStaleOrderIdsAsync(int take, CancellationToken ct = default)
        => _uow.Orders.GetStaleUnpaidCardOrderIdsAsync(DateTime.UtcNow - StaleAfter, take);

        public async Task ReconcileOrderAsync(int orderId, CancellationToken ct = default)
        {
            var order = await _uow.Orders.GetForPaymentAsync(orderId);
            if (order is null || order.Status != OrderStatus.Pending || order.PaymentStatus == PaymentStatus.Paid)
                return;

            foreach (var payment in await _uow.Payments.GetPendingByOrderAsync(orderId))
            {
                var state = await _gateway.GetSessionStateAsync(payment.ProviderSessionId, ct);

                if (state.Status == GatewaySessionStatus.Paid)
                {
                    ApplyPaid(payment, order, state.PaymentId);          // الـ Webhook فاتنا
                    await _uow.SaveChangesAsync(ct);
                    _logger.LogWarning("Recovered a payment the webhook missed. OrderId: {OrderId}", orderId);
                    await QueueStatusEmailAsync(order);
                    return;
                }

                if (state.Status == GatewaySessionStatus.Open)
                    await _gateway.ExpireSessionAsync(payment.ProviderSessionId, ct);

                payment.Status = PaymentStatus.Expired;
            }

            order.ChangeStatus(OrderStatus.Cancelled, OrderActor.System, "Payment was not completed in time");
            order.PaymentStatus = PaymentStatus.Expired;
            await OrderStockRestorer.RestoreAsync(_uow, order);
            await _uow.SaveChangesAsync(ct); order.PaymentStatus = PaymentStatus.Expired;
          

            _logger.LogInformation("Unpaid order {OrderId} cancelled and its stock restored.", orderId);
            await QueueStatusEmailAsync(order);
        }

        // ===== helpers =====
        private void ApplyPaid(Payment payment, Order order, string? paymentId)
        {
            payment.Status = PaymentStatus.Paid;
            payment.PaidAtUtc = DateTime.UtcNow;
            payment.ProviderPaymentId = paymentId;

            if (order.Status == OrderStatus.Pending)
            {
                order.ChangeStatus(OrderStatus.Paid, OrderActor.System, "Payment confirmed");
                order.PaymentStatus = PaymentStatus.Paid;
            }
            else
            {
                _logger.LogError(
                    "Payment {PaymentId} received for order {OrderId} in status {Status}. A manual refund is needed.",
                    payment.Id, order.Id, order.Status);
            }
        }

        private async Task QueueStatusEmailAsync(Order order)
        {
            try
            {
                var contact = await _users.GetContactAsync(order.UserId);
                if (contact is null) return;

                var (subject, html) = EmailTemplates.OrderStatusChanged(
                    contact.FullName, order, _links.Order(order.Id));

                _emails.Enqueue(new EmailMessage(contact.Email, subject, html));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not queue payment email. OrderId: {OrderId}", order.Id);
            }
        }

        private static long ToMinor(decimal amount)
            => (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);
    }
}
