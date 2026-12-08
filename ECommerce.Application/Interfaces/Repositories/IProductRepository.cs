using ECommerce.Application.Common.Models;
using ECommerce.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Interfaces.Repositories
{
    public interface IProductRepository:IGenericRepository<Product>
    {

        Task<Product?> GetByIdWithDetailsAsync(int id);

        Task<PagedResult<Product>> GetPagedAsync(ProductFilter filter);

        Task<bool> SkuExistsAsync(string sku, int? excludeId = null);

        Task<List<Product>> GetByIdsAsync(IReadOnlyCollection<int> ids);

        Task<List<Product>> GetBestSellersAsync(int days, int take);






    }
}
