using ECommerce.Application.Common.Caching;
using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Products;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Services;
using ECommerce.Domain.Entities;
using Moq;
using Xunit;

namespace ECommerce.Tests.Services;

public class ProductServiceBestSellersTests
{
    [Fact]
    public async Task GetBestSellersAsync_ClampsParameters()
    {
        var uow = new Mock<IUnitOfWork>();
        var products = new Mock<IProductRepository>();
        var cache = new Mock<ICacheService>();
        var logger = new Mock<Microsoft.Extensions.Logging.ILogger<ProductService>>();

        uow.Setup(u => u.Products).Returns(products.Object);
        var reviews = new Mock<IReviewRepository>();
        uow.Setup(u => u.Reviews).Returns(reviews.Object);
        reviews.Setup(r => r.GetStatsAsync(It.IsAny<List<int>>()))
               .ReturnsAsync(new Dictionary<int, RatingStats>());

        cache.Setup(c => c.GetOrCreateAsync(
                It.IsAny<string>(),
                It.IsAny<Func<CancellationToken, Task<List<ProductDto>>>>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, Func<CancellationToken, Task<List<ProductDto>>>, TimeSpan, IEnumerable<string>, CancellationToken>(
                (_, factory, _, _, ct) => factory(ct));

        products.Setup(p => p.GetBestSellersAsync(365, 20))
            .ReturnsAsync(new List<Product>());

        var sut = new ProductService(uow.Object, cache.Object, logger.Object);

        await sut.GetBestSellersAsync(days: 9999, take: 500);

        products.Verify(p => p.GetBestSellersAsync(365, 20), Times.Once);
    }
}