using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Domain.Entities;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Infrastructure.Repositories
{
    public class WishlistRepository : IWishlistRepository
    {
        private readonly ApplicationDbContext _context;
        public WishlistRepository(ApplicationDbContext context) => _context = context;

        public Task<List<WishlistItem>> GetByUserWithProductsAsync(Guid userId)
            => _context.Set<WishlistItem>().AsNoTracking()
                .Where(w => w.UserId == userId && w.Product.IsActive)
                .Include(w => w.Product).ThenInclude(p => p.Category)
                .Include(w => w.Product).ThenInclude(p => p.Brand)
                .Include(w => w.Product).ThenInclude(p => p.Images)
                .OrderByDescending(w => w.AddedAtUtc).ThenByDescending(w => w.Id)
                .AsSplitQuery()
                .ToListAsync();

        public Task<List<int>> GetProductIdsAsync(Guid userId)
            => _context.Set<WishlistItem>().AsNoTracking()
                .Where(w => w.UserId == userId && w.Product.IsActive)
                .OrderByDescending(w => w.AddedAtUtc)
                .Select(w => w.ProductId)
                .ToListAsync();

        public Task<WishlistItem?> FindAsync(Guid userId, int productId)
            => _context.Set<WishlistItem>()
                .FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == productId);

        public Task<int> CountAsync(Guid userId)
            => _context.Set<WishlistItem>().CountAsync(w => w.UserId == userId);

        public async Task AddAsync(WishlistItem item) => await _context.Set<WishlistItem>().AddAsync(item);
        public void Remove(WishlistItem item) => _context.Set<WishlistItem>().Remove(item);
    }
}
