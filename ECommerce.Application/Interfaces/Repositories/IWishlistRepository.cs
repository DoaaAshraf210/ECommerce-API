using ECommerce.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Interfaces.Repositories
{
    public interface IWishlistRepository
    {
        Task<List<WishlistItem>> GetByUserWithProductsAsync(Guid userId);
        Task<List<int>> GetProductIdsAsync(Guid userId);
        Task<WishlistItem?> FindAsync(Guid userId, int productId);
        Task<int> CountAsync(Guid userId);
        Task AddAsync(WishlistItem item);
        void Remove(WishlistItem item);
    }
}
