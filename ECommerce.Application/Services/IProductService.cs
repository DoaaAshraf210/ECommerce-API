using ECommerce.Application.Common.Caching;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Products;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Services
{
    public interface IProductService
    {
        Task<PagedResult<ProductDto>> GetPagedAsync(ProductQueryParams query, bool includeInactive = false);
        Task<ProductDto> GetByIdAsync(int id, bool includeInactive = false);
        Task<ProductDto> CreateAsync(CreateProductDto dto);
        Task UpdateAsync(int id, UpdateProductDto dto);
        Task DeleteAsync(int id);
        Task<List<ProductDto>> GetBestSellersAsync(int days = 30, int take = 8);
        Task<StockAdjustmentResultDto> AdjustStockAsync(Guid adminId, int id, AdjustStockDto dto);
    }
}
