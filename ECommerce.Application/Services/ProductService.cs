using ECommerce.Application.Common.Caching;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Products;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Mappings;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Services
{
    public class ProductService : IProductService
    {
        private readonly IUnitOfWork _uow;
        private readonly ICacheService _cache;
        private readonly ILogger<ProductService> _logger;

        public ProductService(IUnitOfWork uow, ICacheService cache, ILogger<ProductService> logger)
        {
            _uow = uow;
            _cache = cache;
            _logger = logger;

        }

        public async Task<PagedResult<ProductDto>> GetPagedAsync(ProductQueryParams q, bool includeInactive = false)
        {
            var filter = new ProductFilter(
                Math.Max(1, q.PageNumber),
                Math.Clamp(q.PageSize, 1, 50),
                q.Search?.Trim().ToLowerInvariant(),
                q.CategoryId,
                q.BrandId,
                q.MinPrice is { } min ? Math.Round(min, 2) : null,
                q.MaxPrice is { } max ? Math.Round(max, 2) : null,
                q.InStock,
                q.Sort,
                includeInactive);

            return await _cache.GetOrCreateAsync(
                CacheKeys.ProductList(filter),
                async ct =>
                {
                    var result = await _uow.Products.GetPagedAsync(filter);
                    var stats = await _uow.Reviews.GetStatsAsync(result.Items.Select(p => p.Id).ToList());
                    var items = result.Items.Select(p => p.ToDto().WithRating(stats)).ToList();

                    return new PagedResult<ProductDto>(items, result.TotalCount, filter.PageNumber, filter.PageSize);
                },
                expiration: TimeSpan.FromMinutes(2),
                tags: new[] { CacheTags.Products });
        }
        public async Task<ProductDto> GetByIdAsync(int id, bool includeInactive = false)
        {
            var dto = await _cache.GetOrCreateAsync(
                CacheKeys.Product(id),
                async ct =>
                {
                    var product = await _uow.Products.GetByIdWithDetailsAsync(id)
                        ?? throw new NotFoundException("Product", id);
                    var stats = await _uow.Reviews.GetStatsAsync(new List<int> { id });
                    return product.ToDto().WithRating(stats);
                },
                expiration: TimeSpan.FromMinutes(5),
                tags: new[] { CacheTags.Products });

            if (!dto.IsActive && !includeInactive)
                throw new NotFoundException("Product", id);

            return dto;
        }
        public async Task<ProductDto> CreateAsync(CreateProductDto dto)
        {
            await EnsureCategoryAndBrandExistAsync(dto.CategoryId, dto.BrandId);

            if (await _uow.Products.SkuExistsAsync(dto.Sku))
                throw new ConflictException($"A product with SKU '{dto.Sku}' already exists.");

            var product = dto.ToEntity();
            await _uow.Products.AddAsync(product);
            await _uow.SaveChangesAsync();
            await _cache.RemoveByTagAsync(CacheTags.Products);

            var created = await _uow.Products.GetByIdWithDetailsAsync(product.Id);
            return created!.ToDto();
        }

        public async Task UpdateAsync(int id, UpdateProductDto dto)
        {
            var product = await _uow.Products.GetByIdAsync(id)
                ?? throw new NotFoundException("Product", id);

            await EnsureCategoryAndBrandExistAsync(dto.CategoryId, dto.BrandId);

            if (await _uow.Products.SkuExistsAsync(dto.Sku, excludeId: id))
                throw new ConflictException($"A product with SKU '{dto.Sku}' already exists.");

            product.UpdateFrom(dto);
            await _uow.SaveChangesAsync();
            await _cache.RemoveByTagAsync(CacheTags.Products);
        }

        public async Task DeleteAsync(int id)
        {
            var product = await _uow.Products.GetByIdAsync(id)
                ?? throw new NotFoundException("Product", id);

            _uow.Products.Delete(product);
            await _uow.SaveChangesAsync();
            await _cache.RemoveByTagAsync(CacheTags.Products);
        }

        private async Task EnsureCategoryAndBrandExistAsync(int categoryId, int brandId)
        {
            if (!await _uow.Categories.ExistsAsync(c => c.Id == categoryId))
                throw new NotFoundException("Category", categoryId);

            if (!await _uow.Brands.ExistsAsync(b => b.Id == brandId))
                throw new NotFoundException("Brand", brandId);

        }
        public Task<List<ProductDto>> GetBestSellersAsync(int days = 30, int take = 8)
        {
            days = Math.Clamp(days, 1, 365);
            take = Math.Clamp(take, 1, 20);

            return _cache.GetOrCreateAsync(
                CacheKeys.BestSellers(days, take),
                async ct =>
                {
                    var products = await _uow.Products.GetBestSellersAsync(days, take);
                    var stats = await _uow.Reviews.GetStatsAsync(products.Select(p => p.Id).ToList());
                    return products.Select(p => p.ToDto().WithRating(stats)).ToList();
                },
                expiration: TimeSpan.FromMinutes(10),
                tags: new[] { CacheTags.Products });
        }
        public async Task<StockAdjustmentResultDto> AdjustStockAsync(Guid adminId, int id, AdjustStockDto dto)
        {
            var product = await _uow.Products.GetByIdAsync(id)
                ?? throw new NotFoundException("Product", id);

            var newQuantity = product.StockQuantity + dto.Delta;

            if (newQuantity < 0)
                throw new ConflictException($"Stock can't go below zero (current stock: {product.StockQuantity}).");

            product.StockQuantity = newQuantity;
            await _uow.SaveChangesAsync();                       // الـ RowVersion بيحمي لو عميل اشترى في نفس اللحظة (409)

            await _cache.RemoveByTagAsync(CacheTags.Products);
            await _cache.RemoveByTagAsync(CacheTags.Dashboard);  // قايمة "المخزون القليل" تتحدث فوراً

            _logger.LogInformation(
                "Admin {AdminId} adjusted stock of product {ProductId} by {Delta}. Reason: {Reason}",
                adminId, id, dto.Delta, dto.Reason);

            return new StockAdjustmentResultDto(product.Id, product.StockQuantity);
        }
    }
}