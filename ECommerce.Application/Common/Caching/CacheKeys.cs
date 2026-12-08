using ECommerce.Application.Common.Models;
using ECommerce.Application.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Common.Caching;

public static class CacheTags
{
    public const string Products = "products";
    public const string Categories = "categories";
    public const string Brands = "brands";
    public const string Dashboard = "dashboard";

}

public static class CacheKeys
{
    public const string Categories = "categories:all";
    public const string Brands = "brands:all";

    public static string Product(int id) => $"products:{id}";
    public static string ProductList(ProductFilter f)
        => FormattableString.Invariant(
            $"products:list:{f.PageNumber}:{f.PageSize}:{Uri.EscapeDataString(f.Search ?? "")}:{f.CategoryId}:{f.BrandId}:{f.MinPrice}:{f.MaxPrice}:{f.InStock}:{f.Sort}:{(f.IncludeInactive ? "all" : "active")}");
    public const string DashboardSummary = "dashboard:summary";
    public static string DashboardSales(int days) => $"dashboard:sales:{days}";
    public static string DashboardTopProducts(int days, int take) => $"dashboard:top:{days}:{take}";
    public static string DashboardLowStock(int threshold, int take) => $"dashboard:lowstock:{threshold}:{take}";
    public static string BestSellers(int days, int take) => $"products:best:{days}:{take}";
}