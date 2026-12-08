using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Products;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Domain.Entities;
using ECommerce.Domain.Enums;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace ECommerce.Infrastructure.Repositories
{
    public class ProductRepository : GenericRepository<Product>, IProductRepository
    {
        public ProductRepository(ApplicationDbContext context) : base(context)
        {

        }
        public async Task<Product?> GetByIdWithDetailsAsync(int id)
        => await _set
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id);

        public async Task<PagedResult<Product>> GetPagedAsync(ProductFilter f)
        {
            var query = _set
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Include(p => p.Images)
                .AsQueryable();

            if (!f.IncludeInactive)
                query = query.Where(p => p.IsActive);

            if (!string.IsNullOrWhiteSpace(f.Search))
                query = query.Where(p => p.Name.Contains(f.Search) || p.Sku.Contains(f.Search));

            if (f.CategoryId.HasValue) query = query.Where(p => p.CategoryId == f.CategoryId.Value);
            if (f.BrandId.HasValue) query = query.Where(p => p.BrandId == f.BrandId.Value);
            if (f.MinPrice.HasValue) query = query.Where(p => p.Price >= f.MinPrice.Value);
            if (f.MaxPrice.HasValue) query = query.Where(p => p.Price <= f.MaxPrice.Value);
            if (f.InStock == true) query = query.Where(p => p.StockQuantity > 0);

            var totalCount = await query.CountAsync();

            query = f.Sort switch
            {
                ProductSort.PriceAsc => query.OrderBy(p => p.Price).ThenBy(p => p.Id),
                ProductSort.PriceDesc => query.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
                ProductSort.NameAsc => query.OrderBy(p => p.Name).ThenBy(p => p.Id),
                ProductSort.TopRated => query
       .OrderByDescending(p => _context.Set<Review>()
           .Where(r => r.ProductId == p.Id && !r.IsHidden)
           .Average(r => (double?)r.Rating) ?? 0)
       .ThenByDescending(p => _context.Set<Review>().Count(r => r.ProductId == p.Id && !r.IsHidden))
       .ThenBy(p => p.Id),
                _ => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            };

            var items = await query
                .Skip((f.PageNumber - 1) * f.PageSize)
                .Take(f.PageSize)
                .ToListAsync();

            return new PagedResult<Product>(items, totalCount, f.PageNumber, f.PageSize);
        }
        public async Task<bool> SkuExistsAsync(string sku, int? excludeId = null)
        => await _set.AnyAsync(p => p.Sku == sku && (excludeId == null || p.Id != excludeId));
        public async Task<List<Product>> GetByIdsAsync(IReadOnlyCollection<int> ids)
          => await _set.Where(p => ids.Contains(p.Id)).ToListAsync();


        public async Task<List<Product>> GetBestSellersAsync(int days, int take)
        {
            var since = DateTime.UtcNow.AddDays(-days);
            var statuses = new[] { OrderStatus.Paid, OrderStatus.Shipped, OrderStatus.Delivered };

            var topIds = await _context.Orders.AsNoTracking()
                .Where(o => o.CreatedAt >= since && statuses.Contains(o.Status))
                .SelectMany(o => o.Items)
                .GroupBy(i => i.ProductId)
                .Select(g => new { ProductId = g.Key, Qty = g.Sum(i => i.Quantity) })
                .OrderByDescending(x => x.Qty).ThenBy(x => x.ProductId)
                .Take(take * 3)
                .Select(x => x.ProductId)
                .ToListAsync();

            var products = await _set.AsNoTracking()
                .Include(p => p.Category).Include(p => p.Brand).Include(p => p.Images)
                .Where(p => topIds.Contains(p.Id) && p.IsActive)
                .AsSplitQuery()
                .ToListAsync();

            var byId = products.ToDictionary(p => p.Id);

            return topIds
                .Where(byId.ContainsKey)
                .Select(id => byId[id])
                .Take(take)
                .ToList();
        }
    }
}
