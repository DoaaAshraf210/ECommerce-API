using System.Linq.Expressions;
using ECommerce.Application.Common.Caching;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.DTOs.Products;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Services;
using ECommerce.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace ECommerce.Tests.Services;

public class ProductServiceStockTests
{
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<ICategoryRepository> _categories = new();
    private readonly Mock<IBrandRepository> _brands = new();
    private readonly Mock<ICacheService> _cache = new();
    private readonly ProductService _sut;

    private static readonly Guid AdminId = Guid.NewGuid();

    public ProductServiceStockTests()
    {
        _uow.Setup(u => u.Products).Returns(_products.Object);
        _uow.Setup(u => u.Categories).Returns(_categories.Object);
        _uow.Setup(u => u.Brands).Returns(_brands.Object);

        _sut = new ProductService(_uow.Object, _cache.Object, NullLogger<ProductService>.Instance);
    }

    private Product SetupProduct(int stock)
    {
        var product = new Product { Id = 1, Name = "Phone", Sku = "PH-1", StockQuantity = stock, IsActive = true };
        _products.Setup(p => p.GetByIdAsync(1)).ReturnsAsync(product);
        return product;
    }

    [Fact]
    public async Task AdjustStock_PositiveDelta_IncreasesStock()
    {
        var product = SetupProduct(stock: 7);

        var result = await _sut.AdjustStockAsync(AdminId, 1, new AdjustStockDto(20, "Supplier delivery"));

        Assert.Equal(27, result.StockQuantity);
        Assert.Equal(27, product.StockQuantity);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AdjustStock_NegativeWithinStock_DecreasesStock()
    {
        var product = SetupProduct(stock: 10);

        var result = await _sut.AdjustStockAsync(AdminId, 1, new AdjustStockDto(-5, "Damaged"));

        Assert.Equal(5, result.StockQuantity);
        Assert.Equal(5, product.StockQuantity);
    }

    [Fact]
    public async Task AdjustStock_NegativeBelowZero_ThrowsConflict()
    {
        var product = SetupProduct(stock: 3);

        await Assert.ThrowsAsync<ConflictException>(
            () => _sut.AdjustStockAsync(AdminId, 1, new AdjustStockDto(-5, "Damaged")));

        Assert.Equal(3, product.StockQuantity);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AdjustStock_ProductMissing_ThrowsNotFound()
    {
        _products.Setup(p => p.GetByIdAsync(9)).ReturnsAsync((Product?)null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.AdjustStockAsync(AdminId, 9, new AdjustStockDto(1, "x")));

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AdjustStock_InvalidatesProductsAndDashboardCache()
    {
        SetupProduct(stock: 7);

        await _sut.AdjustStockAsync(AdminId, 1, new AdjustStockDto(1, "Recount"));

        _cache.Verify(c => c.RemoveByTagAsync(CacheTags.Products, It.IsAny<CancellationToken>()), Times.Once);
        _cache.Verify(c => c.RemoveByTagAsync(CacheTags.Dashboard, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateProduct_DoesNotTouchStock()
    {
        var product = SetupProduct(stock: 7);

        _categories.Setup(c => c.ExistsAsync(It.IsAny<Expression<Func<Category, bool>>>())).ReturnsAsync(true);
        _brands.Setup(b => b.ExistsAsync(It.IsAny<Expression<Func<Brand, bool>>>())).ReturnsAsync(true);

        // لو الأسماء أو الترتيب عندك مختلف، عدّلي السطر ده على UpdateProductDto بتاعك
        var dto = new UpdateProductDto(
            Name: "Renamed phone",
            Description: "desc",
            Sku: "PH-1",
            Price: 150m,
            IsActive: true,
            CategoryId: 1,
            BrandId: 1);

        await _sut.UpdateAsync(1, dto);

        Assert.Equal("Renamed phone", product.Name);
        Assert.Equal(7, product.StockQuantity);
    }
}