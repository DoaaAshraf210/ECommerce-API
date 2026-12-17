using ECommerce.Application.Common;
using ECommerce.Application.Common.Constants;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Notifications;
using ECommerce.Application.DTOs.Orders;
using ECommerce.Application.Emails;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Mappings;
using ECommerce.Domain.Entities;
using ECommerce.Domain.Enums;
using ECommerce.Domain.ValueObjects;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Text;

namespace ECommerce.Application.Services
{
    public class OrderService : IOrderService
    {
        private readonly IUnitOfWork _uow;
        private readonly ILogger<OrderService> _logger;
        private readonly IAdminNotifier _notifier;
        private readonly IUserDirectory _users;
        private readonly IEmailQueue _emails;
        private readonly IAppLinks _links;
        private readonly IPaymentService _payments;
        public OrderService(IUnitOfWork uow, ILogger<OrderService> logger, IAdminNotifier notifier, IUserDirectory users, IEmailQueue emails, IAppLinks links, IPaymentService payments)
        {
            _uow = uow;
            _logger = logger;
            _notifier = notifier;
            _users = users;
            _emails = emails;
            _links = links;
            _payments = payments;
        }

        // ================= Checkout =================

        public async Task<OrderDto> CheckoutAsync(Guid userId, CheckoutDto dto)
        {
            var contact = await _users.GetContactAsync(userId)
    ?? throw new NotFoundException("User", userId);
            if (!contact.EmailConfirmed)
                throw new EmailNotConfirmedException();

            if (dto.PaymentMethod == PaymentMethod.Card && !_payments.CardPaymentsEnabled)
                throw new BadRequestException("Card payments are not available right now.");

            var cart = await _uow.Carts.GetByUserIdWithItemsAsync(userId);
            if (cart is null || cart.Items.Count == 0)
                throw new BadRequestException("Your cart is empty.");
            ShippingAddress shipping;

            if (dto.AddressId is int addressId)
            {
                var saved = (await _uow.Addresses.GetByUserAsync(userId)).FirstOrDefault(a => a.Id == addressId)
                    ?? throw new NotFoundException("Address", addressId);

                shipping = saved.ToShippingAddress();
            }
            else
            {
                shipping = dto.ShippingAddress!.ToEntity();
            }
            var order = new Order
            {
                OrderNumber = GenerateOrderNumber(),
                UserId = userId,
                ShippingAddress = shipping,
                PaymentMethod = dto.PaymentMethod,
                PaymentStatus = dto.PaymentMethod == PaymentMethod.Card
        ? PaymentStatus.Pending
        : PaymentStatus.NotRequired
            };
            order.ChangeStatus(OrderStatus.Pending, OrderActor.Customer, "Order placed");

            var affectedProducts = cart.Items.Select(i => i.Product).ToList();
            foreach (var item in cart.Items)
            {
                var product = item.Product;

                if (!product.IsActive)
                    throw new BadRequestException($"'{product.Name}' is no longer available.");

                if (item.Quantity > product.StockQuantity)
                    throw new ConflictException(
                        $"Only {product.StockQuantity} unit(s) of '{product.Name}' available.");

                product.StockQuantity -= item.Quantity;

                order.Items.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Sku = product.Sku,
                    UnitPrice = product.Price,
                    Quantity = item.Quantity
                });
            }

            order.TotalAmount = order.Items.Sum(i => i.LineTotal);

            await _uow.Orders.AddAsync(order);
            cart.Items.Clear();
            await _uow.SaveChangesAsync();
            _logger.LogInformation(
                 "Order {OrderNumber} created for user {UserId}. Items: {ItemsCount}, Total: {TotalAmount}",
                   order.OrderNumber, userId, order.Items.Count, order.TotalAmount);


            await _notifier.OrderCreatedAsync(new OrderCreatedNotification(
    order.Id,
    order.OrderNumber,
    order.TotalAmount,
    order.Items.Sum(i => i.Quantity),
    order.CreatedAt));

            var lowStock = affectedProducts
                .Where(p => p.StockQuantity <= StockRules.LowStockThreshold)
                .Select(p => new LowStockNotification(p.Id, p.Name, p.Sku, p.StockQuantity))
                .ToList();

            if (lowStock.Count > 0)
                await _notifier.LowStockAsync(lowStock);
            var (confirmSubject, confirmHtml) = EmailTemplates.OrderConfirmation(
    contact.FullName, order, _links.Order(order.Id));
            _emails.Enqueue(new EmailMessage(contact.Email, confirmSubject, confirmHtml));
            return order.ToDto();
        }

        // ================= client =================

        public async Task<PagedResult<OrderSummaryDto>> GetMyOrdersAsync(Guid userId, OrderQueryParams query)
            => await GetPagedInternalAsync(userId, query);

        public async Task<OrderDto> GetMyOrderAsync(Guid userId, int orderId)
        {
            var order = await GetOwnedOrderAsync(userId, orderId);
            return await WithTimelineAsync(order.ToDto());
        }

        public async Task<OrderDto> CancelMyOrderAsync(Guid userId, int orderId)
        {
            var order = await GetOwnedOrderAsync(userId, orderId);

            if (order.Status != OrderStatus.Pending)
                throw new ConflictException("Only pending orders can be cancelled.");

            await OrderStockRestorer.RestoreAsync(_uow, order);
            await _payments.CancelPendingPaymentsAsync(order);
            order.ChangeStatus(OrderStatus.Cancelled, OrderActor.Customer, "Cancelled by customer");

            await _uow.SaveChangesAsync();

            _logger.LogInformation("Order {OrderNumber}  cancelled by user {UserId}.", order.OrderNumber, userId);
            await QueueStatusEmailAsync(order);
            return await WithTimelineAsync(order.ToDto());
        }

        // ================= admin =================

        public async Task<PagedResult<OrderSummaryDto>> GetAllAsync(OrderQueryParams query)
            => await GetPagedInternalAsync(null, query);

        public async Task<OrderDto> GetByIdAsync(int orderId)
        {
            var order = await _uow.Orders.GetByIdWithItemsAsync(orderId)
                ?? throw new NotFoundException("Order", orderId);

            return await WithTimelineAsync(order.ToDto());
        }

        public async Task<OrderDto> UpdateStatusAsync(int orderId, UpdateOrderStatusDto dto)
        {
            var order = await _uow.Orders.GetByIdWithItemsAsync(orderId)
                ?? throw new NotFoundException("Order", orderId);

            
            if (!order.CanTransitionTo(dto.Status))
                throw new ConflictException(
                    $"Cannot change order status from '{order.Status}' to '{dto.Status}'.");

            if (order.PaymentMethod == PaymentMethod.Card)
            {
                if (dto.Status == OrderStatus.Paid && order.PaymentStatus != PaymentStatus.Paid)
                    throw new ConflictException("Card orders become Paid automatically once the payment is confirmed.");

                if (dto.Status == OrderStatus.Cancelled)
                {
                    if (order.PaymentStatus == PaymentStatus.Paid)
                        await _payments.RefundAsync(order);
                    else
                        await _payments.CancelPendingPaymentsAsync(order);
                }
            }
            var oldStatus = order.Status;

            if (dto.Status == OrderStatus.Cancelled)
                await OrderStockRestorer.RestoreAsync(_uow, order);

            var note = dto.Status == OrderStatus.Cancelled && order.PaymentStatus == PaymentStatus.Refunded
                ? "Cancelled and the payment was refunded"
                : null;

            order.ChangeStatus(dto.Status, OrderActor.Admin, note);

            await _uow.SaveChangesAsync();

            _logger.LogInformation(
                "Order {OrderNumber} status changed from {OldStatus} to {NewStatus}",
                order.OrderNumber, oldStatus, order.Status);

            await QueueStatusEmailAsync(order);
            //return order.ToDto();


            return await WithTimelineAsync(order.ToDto());
        }
        private async Task<OrderDto> WithTimelineAsync(OrderDto dto)
        {
            var history = await _uow.Orders.GetHistoryAsync(dto.Id);

            return dto with
            {
                Timeline = history
                    .Select(h => new OrderTimelineEntryDto(h.Status.ToString(), h.Actor.ToString(), h.Note, h.ChangedAtUtc))
                    .ToList()
            };
        }

        // ================= helpers =================

        private async Task<PagedResult<OrderSummaryDto>> GetPagedInternalAsync(
            Guid? userId, OrderQueryParams q)
        {
            var pageNumber = Math.Max(1, q.PageNumber);
            var pageSize = Math.Clamp(q.PageSize, 1, 50);

            var result = await _uow.Orders.GetPagedAsync(pageNumber, pageSize, userId, q.Status);

            var items = result.Items.Select(o => o.ToSummaryDto()).ToList();
            return new PagedResult<OrderSummaryDto>(items, result.TotalCount, pageNumber, pageSize);
        }

        private async Task<Order> GetOwnedOrderAsync(Guid userId, int orderId)
        {
            var order = await _uow.Orders.GetByIdWithItemsAsync(orderId);

            if (order is null || order.UserId != userId)
                throw new NotFoundException("Order", orderId);

            return order;
        }

        private async Task CancelAndRestoreStockAsync(Order order)
        {
            await OrderStockRestorer.RestoreAsync(_uow, order);
            order.Status = OrderStatus.Cancelled;
        }

        private static string GenerateOrderNumber()
            => $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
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

                _logger.LogWarning(ex, "Could not queue order status email. OrderId: {OrderId}", order.Id);
            }
        }
    
    }
}