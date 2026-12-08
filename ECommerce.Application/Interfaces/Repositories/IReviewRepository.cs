using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Reviews;
using ECommerce.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Interfaces.Repositories
{
    public interface IReviewRepository
    {
        Task<Review?> GetByIdAsync(int id);
        Task<Review?> FindByUserAndProductAsync(Guid userId, int productId);
        Task<bool> HasPurchasedAsync(Guid userId, int productId);

        Task<PagedResult<Review>> GetByProductAsync(int productId, ReviewSort sort, int pageNumber, int pageSize);
        Task<PagedResult<Review>> GetByUserAsync(Guid userId, ReviewSort sort, int pageNumber, int pageSize);
        Task<PagedResult<Review>> GetForAdminAsync(
            int pageNumber, int pageSize, int? productId, bool? isHidden, int? rating, string? search);

        Task<RatingSummaryDto> GetSummaryAsync(int productId);
        Task<Dictionary<int, RatingStats>> GetStatsAsync(List<int> productIds);

        Task AddAsync(Review review);
        void Remove(Review review);
    }
}
