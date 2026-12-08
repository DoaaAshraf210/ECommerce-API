using ECommerce.Application.DTOs.Products;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Services
{
    public interface IWishlistService
    {
        Task<List<ProductDto>> GetAsync(Guid userId);
        Task<List<int>> GetIdsAsync(Guid userId);
        Task AddAsync(Guid userId, int productId);
        Task RemoveAsync(Guid userId, int productId);
    }

}
