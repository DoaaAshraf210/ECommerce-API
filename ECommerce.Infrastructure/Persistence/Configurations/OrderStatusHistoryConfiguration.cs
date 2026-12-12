using ECommerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Infrastructure.Persistence.Configurations
{
    internal class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
    {
        public void Configure(EntityTypeBuilder<OrderStatusHistory> b)
        {
            b.ToTable("OrderStatusHistory");
            b.Property(h => h.Note).HasMaxLength(200);
            b.HasIndex(h => new { h.OrderId, h.ChangedAtUtc });

            b.HasOne(h => h.Order).WithMany(o => o.History)
             .HasForeignKey(h => h.OrderId).OnDelete(DeleteBehavior.Cascade);

            b.HasQueryFilter(h => !h.Order.IsDeleted);
        }
    }
}
