using ECommerce.Application.DTOs.Payments;
using ECommerce.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Interfaces
{
    public interface IPaymentService
    {
        bool CardPaymentsEnabled { get; }
        Task<PaymentLinkDto> StartCardPaymentAsync(Guid userId, int orderId, CancellationToken ct = default);
        Task HandleWebhookAsync(string payload, string signatureHeader, CancellationToken ct = default);
        Task CancelPendingPaymentsAsync(Order order, CancellationToken ct = default);
        Task RefundAsync(Order order, CancellationToken ct = default);
        Task<List<int>> GetStaleOrderIdsAsync(int take, CancellationToken ct = default);
        Task ReconcileOrderAsync(int orderId, CancellationToken ct = default);
    }
}
