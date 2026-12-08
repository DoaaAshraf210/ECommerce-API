using ECommerce.Application.DTOs.Reviews;
using ECommerce.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Mappings
{
    public static class ReviewMappings
    {
        public static ReviewDto ToDto(this Review r)
            => new(r.Id, r.ProductId, r.Rating, r.Comment, r.ReviewerName, r.CreatedAt, r.UpdatedAt);

        public static MyReviewDto ToMyDto(this Review r) => new(
            r.Id, r.ProductId, r.Product.Name,
            r.Product.Images.OrderByDescending(i => i.IsMain).ThenBy(i => i.Id).Select(i => i.Url).FirstOrDefault(),
            r.Rating, r.Comment, r.IsHidden, r.CreatedAt, r.UpdatedAt);

        public static AdminReviewDto ToAdminDto(this Review r) => new(
            r.Id, r.ProductId, r.Product.Name, r.UserId, r.ReviewerName,
            r.Rating, r.Comment, r.IsHidden, r.CreatedAt, r.UpdatedAt);
    }
}
