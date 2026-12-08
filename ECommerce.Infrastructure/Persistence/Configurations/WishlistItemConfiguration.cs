using ECommerce.Domain.Entities;
using ECommerce.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Infrastructure.Persistence.Configurations
{
    internal class WishlistItemConfiguration : IEntityTypeConfiguration<WishlistItem>
    {
        public void Configure(EntityTypeBuilder<WishlistItem> builder)
        {
            builder.ToTable("WishlistItems");

            builder.HasIndex(w => new { w.UserId, w.ProductId }).IsUnique();

            builder.HasOne<ApplicationUser>().WithMany()
                   .HasForeignKey(w => w.UserId).OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(w => w.Product).WithMany()
                   .HasForeignKey(w => w.ProductId).OnDelete(DeleteBehavior.Restrict);

            builder.HasQueryFilter(w => !w.Product.IsDeleted);   // نفس سبب CartItem
        }
    }
}
