using ECommerce.Application.Common.Caching;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Reviews;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Services;
using ECommerce.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace ECommerce.Tests.Services;

public class ReviewServiceTests
{
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IReviewRepository> _reviews = new();
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IUserDirectory> _users = new();
    private readonly Mock<ICacheService> _cache = new();
    private readonly ReviewService _sut;

    private static readonly Guid UserId = Guid.NewGuid();

    public ReviewServiceTests()
    {
        _uow.Setup(u => u.Reviews).Returns(_reviews.Object);
        _uow.Setup(u => u.Products).Returns(_products.Object);

        _products.Setup(p => p.GetByIdAsync(1))
            .ReturnsAsync(new Product { Id = 1, Name = "Phone", IsActive = true });

        _users.Setup(u => u.GetContactAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) =>
                new UserContact(id, "Doaa Ashraf Hassan", "doaa@test.com", true));

        _sut = new ReviewService(
            _uow.Object, _users.Object, _cache.Object, NullLogger<ReviewService>.Instance);
    }

    private static Review NewReview(Guid userId, bool hidden = false) => new()
    {
        Id = 5,
        ProductId = 1,
        UserId = userId,
        ReviewerName = "Doaa H.",
        Rating = 4,
        IsHidden = hidden
    };

    [Fact]
    public async Task Create_NotPurchased_ThrowsForbidden_AndSavesNothing()
    {
        _reviews.Setup(r => r.HasPurchasedAsync(UserId, 1)).ReturnsAsync(false);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _sut.CreateAsync(UserId, 1, new SaveReviewDto(5, "great")));

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_AlreadyReviewed_ThrowsConflict()
    {
        _reviews.Setup(r => r.FindByUserAndProductAsync(UserId, 1))
            .ReturnsAsync(NewReview(UserId));

        await Assert.ThrowsAsync<ConflictException>(
            () => _sut.CreateAsync(UserId, 1, new SaveReviewDto(5, null)));

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_Valid_SavesMaskedName_AndInvalidatesProductsCache()
    {
        Review? saved = null;
        _reviews.Setup(r => r.HasPurchasedAsync(UserId, 1)).ReturnsAsync(true);
        _reviews.Setup(r => r.AddAsync(It.IsAny<Review>()))
            .Callback<Review>(r => saved = r)
            .Returns(Task.CompletedTask);

        await _sut.CreateAsync(UserId, 1, new SaveReviewDto(5, "  great phone  "));

        Assert.NotNull(saved);
        Assert.Equal("Doaa H.", saved!.ReviewerName);
        Assert.Equal("great phone", saved.Comment);
        Assert.Equal(5, saved.Rating);

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _cache.Verify(c => c.RemoveByTagAsync(CacheTags.Products, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Update_AnotherUsersReview_ThrowsNotFound()
    {
        _reviews.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(NewReview(Guid.NewGuid()));

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.UpdateAsync(UserId, 5, new SaveReviewDto(1, null)));

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Delete_OwnReview_RemovesAndInvalidatesCache()
    {
        var review = NewReview(UserId);
        _reviews.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(review);

        await _sut.DeleteAsync(UserId, 5);

        _reviews.Verify(r => r.Remove(review), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _cache.Verify(c => c.RemoveByTagAsync(CacheTags.Products, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetHidden_AlreadyInThatState_DoesNotSave()
    {
        _reviews.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(NewReview(UserId, hidden: true));

        await _sut.SetHiddenAsync(Guid.NewGuid(), 5, true);

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetProductReviews_ClampsPageSize()
    {
        _reviews.Setup(r => r.GetByProductAsync(1, ReviewSort.Newest, 1, 50))
            .ReturnsAsync(new PagedResult<Review>(new List<Review>(), 0, 1, 50));

        await _sut.GetProductReviewsAsync(1, new ReviewQueryParams { PageSize = 500 });

        _reviews.Verify(r => r.GetByProductAsync(1, ReviewSort.Newest, 1, 50), Times.Once);
    }
}