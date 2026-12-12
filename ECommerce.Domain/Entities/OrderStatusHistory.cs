using ECommerce.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Domain.Entities
{
    public class OrderStatusHistory
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public Order Order { get; set; } = null!;
        public OrderStatus Status { get; set; }
        public OrderActor Actor { get; set; }
        public string? Note { get; set; }
        public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
