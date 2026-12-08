using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Reviews;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Domain.Entities;
using ECommerce.Domain.Enums;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Infrastructure.Repositories
{
    public class ReviewRepository : IReviewRepository
    {
        private readonly ApplicationDbContext _context;
        public ReviewRepository(ApplicationDbContext context) => _context = context;

        private IQueryable<Review> Reviews => _context.Set<Review>();

        public Task<Review?> GetByIdAsync(int id)
            => Reviews.FirstOrDefaultAsync(r => r.Id == id);

        public Task<Review?> FindByUserAndProductAsync(Guid userId, int productId)
            => Reviews.FirstOrDefaultAsync(r => r.UserId == userId && r.ProductId == productId);

        public Task<bool> HasPurchasedAsync(Guid userId, int productId)
            => _context.Orders.AsNoTracking().AnyAsync(o =>
                o.UserId == userId
                && o.Status == OrderStatus.Delivered
                && o.Items.Any(i => i.ProductId == productId));

        public Task<PagedResult<Review>> GetByProductAsync(int productId, ReviewSort sort, int pageNumber, int pageSize)
            => PageAsync(
                Reviews.AsNoTracking().Where(r => r.ProductId == productId && !r.IsHidden),
                sort, pageNumber, pageSize);

        public Task<PagedResult<Review>> GetByUserAsync(Guid userId, ReviewSort sort, int pageNumber, int pageSize)
            => PageAsync(
                Reviews.AsNoTracking().Where(r => r.UserId == userId)
                    .Include(r => r.Product).ThenInclude(p => p.Images),
                sort, pageNumber, pageSize);

        public Task<PagedResult<Review>> GetForAdminAsync(
            int pageNumber, int pageSize, int? productId, bool? isHidden, int? rating, string? search)
        {
            var query = Reviews.AsNoTracking().Include(r => r.Product).AsQueryable();

            if (productId.HasValue) query = query.Where(r => r.ProductId == productId.Value);
            if (isHidden.HasValue) query = query.Where(r => r.IsHidden == isHidden.Value);
            if (rating.HasValue) query = query.Where(r => r.Rating == rating.Value);

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(r =>
                    r.ReviewerName.Contains(search)
                    || (r.Comment != null && r.Comment.Contains(search))
                    || r.Product.Name.Contains(search));

            return PageAsync(query, ReviewSort.Newest, pageNumber, pageSize);
        }

        public async Task<RatingSummaryDto> GetSummaryAsync(int productId)
        {
            var groups = await Reviews.AsNoTracking()
                .Where(r => r.ProductId == productId && !r.IsHidden)
                .GroupBy(r => r.Rating)
                .Select(g => new { Stars = g.Key, Count = g.Count() })
                .ToListAsync();

            var buckets = Enumerable.Range(1, 5).Reverse()
                .Select(stars => new RatingBucketDto(stars, groups.FirstOrDefault(g => g.Stars == stars)?.Count ?? 0))
                .ToList();

            var count = buckets.Sum(b => b.Count);
            var average = count == 0 ? 0 : Math.Round(buckets.Sum(b => b.Stars * b.Count) / (double)count, 1);

            return new RatingSummaryDto(average, count, buckets);
        }

        public async Task<Dictionary<int, RatingStats>> GetStatsAsync(List<int> productIds)
        {
            if (productIds.Count == 0) return new();

            var rows = await Reviews.AsNoTracking()
                .Where(r => productIds.Contains(r.ProductId) && !r.IsHidden)
                .GroupBy(r => r.ProductId)
                .Select(g => new { ProductId = g.Key, Average = g.Average(r => (double)r.Rating), Count = g.Count() })
                .ToListAsync();

            return rows.ToDictionary(x => x.ProductId, x => new RatingStats(Math.Round(x.Average, 1), x.Count));
        }

        public async Task AddAsync(Review review) => await _context.Set<Review>().AddAsync(review);
        public void Remove(Review review) => _context.Set<Review>().Remove(review);

        private static async Task<PagedResult<Review>> PageAsync(
            IQueryable<Review> query, ReviewSort sort, int pageNumber, int pageSize)
        {
            var total = await query.CountAsync();

            query = sort switch
            {
                ReviewSort.Highest => query.OrderByDescending(r => r.Rating)
                                           .ThenByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id),
                ReviewSort.Lowest => query.OrderBy(r => r.Rating)
                                           .ThenByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id),
                _ => query.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            };

            var items = await query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
            return new PagedResult<Review>(items, total, pageNumber, pageSize);
        }
    }
}
