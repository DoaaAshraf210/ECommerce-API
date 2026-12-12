using ECommerce.Domain.Common;
using ECommerce.Domain.Enums;
using ECommerce.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Domain.Entities
{
    public class Order : BaseEntity
    {
        public string OrderNumber { get; set; } = null!;
        public Guid UserId { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        public decimal TotalAmount { get; set; }
        public ShippingAddress ShippingAddress { get; set; } = null!;
        public List<OrderItem> Items { get; set; } = new();
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.NotRequired;
        public bool CanTransitionTo(OrderStatus next) => (Status, next) switch
        {
            (OrderStatus.Pending, OrderStatus.Paid) => true,
            (OrderStatus.Pending, OrderStatus.Cancelled) => true,
            (OrderStatus.Paid, OrderStatus.Shipped) => true,
            (OrderStatus.Paid, OrderStatus.Cancelled) => true,
            (OrderStatus.Shipped, OrderStatus.Delivered) => true,
            _ => false
        };
        public ICollection<OrderStatusHistory> History { get; set; } = new List<OrderStatusHistory>();

        public void ChangeStatus(OrderStatus next, OrderActor actor, string? note = null)
        {
            Status = next;
            History.Add(new OrderStatusHistory { Status = next, Actor = actor, Note = note });
        }
    }

  }