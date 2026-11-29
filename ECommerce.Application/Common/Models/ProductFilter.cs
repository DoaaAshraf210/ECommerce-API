using ECommerce.Application.DTOs.Products;

namespace ECommerce.Application.Common.Models;

public record ProductFilter(
    int PageNumber, int PageSize, string? Search, int? CategoryId, int? BrandId,
    decimal? MinPrice, decimal? MaxPrice, bool? InStock, ProductSort Sort, bool IncludeInactive);