using ECommerce.Application.Common;
using ECommerce.Application.Common.Caching;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Reviews;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Mappings;
using ECommerce.Domain.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Services
{

    public class ReviewService : IReviewService
    {
        private readonly IUnitOfWork _uow;
        private readonly IUserDirectory _users;
        private readonly ICacheService _cache;
        private readonly ILogger<ReviewService> _logger;

        public ReviewService(IUnitOfWork uow, IUserDirectory users, ICacheService cache,
            ILogger<ReviewService> logger)
        {
            _uow = uow;
            _users = users;
            _cache = cache;
            _logger = logger;
        }

        // ================= القراءة =================

        public async Task<PagedResult<ReviewDto>> GetProductReviewsAsync(int productId, ReviewQueryParams q)
        {
            await EnsureProductAsync(productId);

            var page = await _uow.Reviews.GetByProductAsync(
                productId, q.Sort, Math.Max(1, q.PageNumber), Math.Clamp(q.PageSize, 1, 50));

            return new PagedResult<ReviewDto>(
                page.Items.Select(r => r.ToDto()).ToList(), page.TotalCount, page.PageNumber, page.PageSize);
        }

        public async Task<RatingSummaryDto> GetSummaryAsync(int productId)
        {
            await EnsureProductAsync(productId);
            return await _uow.Reviews.GetSummaryAsync(productId);
        }

        public async Task<ReviewEligibilityDto> GetEligibilityAsync(Guid userId, int productId)
        {
            await EnsureProductAsync(productId);

            var existing = await _uow.Reviews.FindByUserAndProductAsync(userId, productId);
            if (existing is not null)
                return new ReviewEligibilityDto(false, "already_reviewed", existing.Id);

            return await _uow.Reviews.HasPurchasedAsync(userId, productId)
                ? new ReviewEligibilityDto(true, null, null)
                : new ReviewEligibilityDto(false, "not_purchased", null);
        }

        public async Task<PagedResult<MyReviewDto>> GetMyReviewsAsync(Guid userId, ReviewQueryParams q)
        {
            var page = await _uow.Reviews.GetByUserAsync(
                userId, q.Sort, Math.Max(1, q.PageNumber), Math.Clamp(q.PageSize, 1, 50));

            return new PagedResult<MyReviewDto>(
                page.Items.Select(r => r.ToMyDto()).ToList(), page.TotalCount, page.PageNumber, page.PageSize);
        }

        // ================= العميل =================

        public async Task<ReviewDto> CreateAsync(Guid userId, int productId, SaveReviewDto dto)
        {
            var product = await _uow.Products.GetByIdAsync(productId)
                ?? throw new NotFoundException("Product", productId);

            if (await _uow.Reviews.FindByUserAndProductAsync(userId, productId) is not null)
                throw new ConflictException("You have already reviewed this product. You can edit your review.");

            if (!await _uow.Reviews.HasPurchasedAsync(userId, productId))
                throw new ForbiddenException("Only customers who received this product can review it.");

            var contact = await _users.GetContactAsync(userId)
                ?? throw new NotFoundException("User", userId);

            var review = new Review
            {
                ProductId = product.Id,
                UserId = userId,
                ReviewerName = ReviewerName.Mask(contact.FullName),
                Rating = dto.Rating,
                Comment = CleanComment(dto.Comment)
            };

            await _uow.Reviews.AddAsync(review);
            await _uow.SaveChangesAsync();
            await _cache.RemoveByTagAsync(CacheTags.Products);

            _logger.LogInformation("Review {ReviewId} created for product {ProductId} by {UserId}",
                review.Id, productId, userId);

            return review.ToDto();
        }

        public async Task<ReviewDto> UpdateAsync(Guid userId, int reviewId, SaveReviewDto dto)
        {
            var review = await GetOwnedAsync(userId, reviewId);

            review.Rating = dto.Rating;
            review.Comment = CleanComment(dto.Comment);
            review.UpdatedAt = DateTime.UtcNow;

            await _uow.SaveChangesAsync();
            await _cache.RemoveByTagAsync(CacheTags.Products);

            return review.ToDto();
        }

        public async Task DeleteAsync(Guid userId, int reviewId)
        {
            var review = await GetOwnedAsync(userId, reviewId);

            _uow.Reviews.Remove(review);
            await _uow.SaveChangesAsync();
            await _cache.RemoveByTagAsync(CacheTags.Products);
        }

        // ================= الأدمن =================

        public async Task<PagedResult<AdminReviewDto>> GetForAdminAsync(AdminReviewQueryParams q)
        {
            var page = await _uow.Reviews.GetForAdminAsync(
                Math.Max(1, q.PageNumber), Math.Clamp(q.PageSize, 1, 50),
                q.ProductId, q.IsHidden, q.Rating, q.Search?.Trim());

            return new PagedResult<AdminReviewDto>(
                page.Items.Select(r => r.ToAdminDto()).ToList(), page.TotalCount, page.PageNumber, page.PageSize);
        }

        public async Task SetHiddenAsync(Guid adminId, int reviewId, bool hidden)
        {
            var review = await _uow.Reviews.GetByIdAsync(reviewId)
                ?? throw new NotFoundException("Review", reviewId);

            if (review.IsHidden == hidden) return;                  // Idempotent

            review.IsHidden = hidden;
            await _uow.SaveChangesAsync();
            await _cache.RemoveByTagAsync(CacheTags.Products);

            _logger.LogInformation("Admin {AdminId} set review {ReviewId} hidden={Hidden}",
                adminId, reviewId, hidden);
        }

        public async Task AdminDeleteAsync(Guid adminId, int reviewId)
        {
            var review = await _uow.Reviews.GetByIdAsync(reviewId)
                ?? throw new NotFoundException("Review", reviewId);

            _uow.Reviews.Remove(review);
            await _uow.SaveChangesAsync();
            await _cache.RemoveByTagAsync(CacheTags.Products);

            _logger.LogInformation("Admin {AdminId} deleted review {ReviewId}", adminId, reviewId);
        }

        // ================= helpers =================

        private async Task EnsureProductAsync(int productId)
        {
            if (await _uow.Products.GetByIdAsync(productId) is null)
                throw new NotFoundException("Product", productId);
        }

        private async Task<Review> GetOwnedAsync(Guid userId, int reviewId)
        {
            var review = await _uow.Reviews.GetByIdAsync(reviewId);

            if (review is null || review.UserId != userId)
                throw new NotFoundException("Review", reviewId);

            return review;
        }

        private static string? CleanComment(string? comment)
        {
            var trimmed = comment?.Trim();
            return string.IsNullOrEmpty(trimmed) ? null : trimmed;
        }
    }
}
