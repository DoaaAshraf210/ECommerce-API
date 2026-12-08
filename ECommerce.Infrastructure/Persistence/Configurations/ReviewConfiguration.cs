using ECommerce.Domain.Entities;
using ECommerce.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Infrastructure.Persistence.Configurations
{
    internal class ReviewConfiguration : IEntityTypeConfiguration<Review>
    {
        public void Configure(EntityTypeBuilder<Review> builder)
        {
            builder.ToTable("Reviews", t =>
                t.HasCheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5"));

            builder.Property(r => r.ReviewerName).HasMaxLength(100).IsRequired();
            builder.Property(r => r.Comment).HasMaxLength(1000);

            builder.HasIndex(r => new { r.UserId, r.ProductId }).IsUnique();
            builder.HasIndex(r => new { r.ProductId, r.IsHidden });

            builder.HasOne(r => r.Product).WithMany()
                   .HasForeignKey(r => r.ProductId).OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<ApplicationUser>().WithMany()
                   .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);

            builder.HasQueryFilter(r => !r.Product.IsDeleted);
        }
    }
}
