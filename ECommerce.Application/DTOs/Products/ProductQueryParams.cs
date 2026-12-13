using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.DTOs.Products
{
    public record ProductDto(
        int Id,
        string Name,
        string? Description,
        string Sku,
        decimal Price,
        int StockQuantity,
        bool IsActive,
        int CategoryId,
        string CategoryName,
        int BrandId,
        string BrandName,
        List<string> ImageUrls,
    double AverageRating = 0, int ReviewCount = 0);

    public record CreateProductDto(
        string Name,
        string? Description,
        string Sku,
        decimal Price,
        int StockQuantity,
        bool IsActive,
        int CategoryId,
        int BrandId);

    public record UpdateProductDto(
        string Name,
        string? Description,
        string Sku,
        decimal Price,
        bool IsActive,
        int CategoryId,
        int BrandId);
    public record AdjustStockDto(int Delta, string Reason);
    public record StockAdjustmentResultDto(int ProductId, int StockQuantity);
    public class ProductQueryParams
    {
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? Search { get; set; }
        public int? CategoryId { get; set; }
        public int? BrandId { get; set; }
        public bool IncludeInactive { get; set; } = false;
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public bool? InStock { get; set; }
        public ProductSort Sort { get; set; } = ProductSort.Newest;
    }


    public enum ProductSort { Newest = 0, PriceAsc = 1, PriceDesc = 2, NameAsc = 3, TopRated = 4 }
}
