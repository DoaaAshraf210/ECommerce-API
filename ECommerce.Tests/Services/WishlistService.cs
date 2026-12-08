using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Models;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Services;
using ECommerce.Domain.Entities;
using Moq;
using Xunit;

namespace ECommerce.Tests.Services;

public class WishlistServiceTests
{
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IWishlistRepository> _wishlist = new();
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IReviewRepository> _reviews = new();

    private readonly WishlistService _sut;

    private static readonly Guid UserId = Guid.NewGuid();

    public WishlistServiceTests()
    {
        _uow.Setup(u => u.Wishlist).Returns(_wishlist.Object);
        _uow.Setup(u => u.Products).Returns(_products.Object);
        _uow.Setup(u => u.Reviews).Returns(_reviews.Object);
        _reviews.Setup(r => r.GetStatsAsync(It.IsAny<List<int>>()))
                .ReturnsAsync(new Dictionary<int, RatingStats>());
        _sut = new WishlistService(_uow.Object);
    }

    [Fact]
    public async Task AddAsync_AlreadyExists_SavesOnce()
    {
        _products.Setup(p => p.GetByIdAsync(8))
            .ReturnsAsync(new Product { Id = 8, IsActive = true });

        var existing = new WishlistItem { UserId = UserId, ProductId = 8 };
        _wishlist.Setup(w => w.FindAsync(UserId, 8)).ReturnsAsync(existing);

        await _sut.AddAsync(UserId, 8);

        _wishlist.Verify(w => w.AddAsync(It.IsAny<WishlistItem>()), Times.Never);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddAsync_InactiveProduct_ThrowsNotFound()
    {
        _products.Setup(p => p.GetByIdAsync(8))
            .ReturnsAsync(new Product { Id = 8, IsActive = false });

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.AddAsync(UserId, 8));

        _wishlist.Verify(w => w.AddAsync(It.IsAny<WishlistItem>()), Times.Never);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddAsync_At100Items_ThrowsConflict()
    {
        _products.Setup(p => p.GetByIdAsync(8))
            .ReturnsAsync(new Product { Id = 8, IsActive = true });
        _wishlist.Setup(w => w.FindAsync(UserId, 8)).ReturnsAsync((WishlistItem?)null);
        _wishlist.Setup(w => w.CountAsync(UserId)).ReturnsAsync(100);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.AddAsync(UserId, 8));

        _wishlist.Verify(w => w.AddAsync(It.IsAny<WishlistItem>()), Times.Never);
    }

    [Fact]
    public async Task RemoveAsync_ItemNotInWishlist_DoesNothing()
    {
        _wishlist.Setup(w => w.FindAsync(UserId, 8)).ReturnsAsync((WishlistItem?)null);

        await _sut.RemoveAsync(UserId, 8);

        _wishlist.Verify(w => w.Remove(It.IsAny<WishlistItem>()), Times.Never);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}