using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Reviews;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Services
{
    public interface IReviewService
    {
        Task<PagedResult<ReviewDto>> GetProductReviewsAsync(int productId, ReviewQueryParams q);
        Task<RatingSummaryDto> GetSummaryAsync(int productId);
        Task<ReviewEligibilityDto> GetEligibilityAsync(Guid userId, int productId);
        Task<ReviewDto> CreateAsync(Guid userId, int productId, SaveReviewDto dto);
        Task<ReviewDto> UpdateAsync(Guid userId, int reviewId, SaveReviewDto dto);
        Task DeleteAsync(Guid userId, int reviewId);
        Task<PagedResult<MyReviewDto>> GetMyReviewsAsync(Guid userId, ReviewQueryParams q);

        Task<PagedResult<AdminReviewDto>> GetForAdminAsync(AdminReviewQueryParams q);
        Task SetHiddenAsync(Guid adminId, int reviewId, bool hidden);
        Task AdminDeleteAsync(Guid adminId, int reviewId);
    }
}
