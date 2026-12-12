using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Infrastructure.Persistence.Configurations
{
    internal class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> b)
        {
            b.ToTable("Payments");
            b.Property(p => p.Provider).HasMaxLength(30).IsRequired();
            b.Property(p => p.ProviderSessionId).HasMaxLength(200).IsRequired();
            b.Property(p => p.ProviderPaymentId).HasMaxLength(200);
            b.Property(p => p.Currency).HasMaxLength(3).IsRequired();
            b.Property(p => p.Amount).HasPrecision(18, 2);
            b.Property(p => p.RowVersion).IsRowVersion();

            b.HasIndex(p => p.ProviderSessionId).IsUnique();
            b.HasIndex(p => new { p.Status, p.ExpiresAtUtc });

            b.HasOne(p => p.Order).WithMany()
             .HasForeignKey(p => p.OrderId).OnDelete(DeleteBehavior.Restrict);

            b.HasQueryFilter(p => !p.Order.IsDeleted);
        }
    }
}
