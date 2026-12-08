using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.DTOs.Products;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Mappings;
using ECommerce.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Services
{

    public class WishlistService : IWishlistService
    {
        private const int MaxItems = 100;
        private readonly IUnitOfWork _uow;

        public WishlistService(IUnitOfWork uow) => _uow = uow;

        public async Task<List<ProductDto>> GetAsync(Guid userId)
        {
            var items = await _uow.Wishlist.GetByUserWithProductsAsync(userId);

            var stats = await _uow.Reviews.GetStatsAsync(
                items.Select(w => w.ProductId).ToList());

            return items.Select(w => w.Product.ToDto().WithRating(stats)).ToList();
        }
        public Task<List<int>> GetIdsAsync(Guid userId) => _uow.Wishlist.GetProductIdsAsync(userId);

        public async Task AddAsync(Guid userId, int productId)
        {
            var product = await _uow.Products.GetByIdAsync(productId);
            if (product is null || !product.IsActive)
                throw new NotFoundException("Product", productId);

            if (await _uow.Wishlist.FindAsync(userId, productId) is not null)
                return;                                              // Idempotent

            if (await _uow.Wishlist.CountAsync(userId) >= MaxItems)
                throw new ConflictException($"Your wishlist can hold at most {MaxItems} products.");

            await _uow.Wishlist.AddAsync(new WishlistItem { UserId = userId, ProductId = productId });
            await _uow.SaveChangesAsync();
        }

        public async Task RemoveAsync(Guid userId, int productId)
        {
            var item = await _uow.Wishlist.FindAsync(userId, productId);
            if (item is null) return;                                // Idempotent

            _uow.Wishlist.Remove(item);
            await _uow.SaveChangesAsync();
        }
    }
}
