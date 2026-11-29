using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.DTOs.Addresses;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Domain.Entities;
using Moq;
using Xunit;

public class AddressServiceTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IAddressRepository> _repo = new();

    private AddressService CreateService(List<Address> existing)
    {
        _repo.Setup(r => r.GetByUserAsync(_userId)).ReturnsAsync(existing);
        _uow.Setup(u => u.Addresses).Returns(_repo.Object);
        return new AddressService(_uow.Object);
    }

    private static SaveAddressDto NewDto() =>
        new(null, "Doaa", "01012345678", "Street 1", "Minya", null, false);

    [Fact]
    public async Task AddressService_AddFirstAddress_BecomesDefault()
    {
        var service = CreateService(new List<Address>());

        var result = await service.AddAsync(_userId, NewDto());

        Assert.True(result.IsDefault);
    }

    [Fact]
    public async Task AddressService_DeleteDefault_PromotesOldestRemaining()
    {
        var first = new Address { Id = 1, IsDefault = true };
        var second = new Address { Id = 2 };
        var third = new Address { Id = 3 };
        var service = CreateService(new List<Address> { first, third, second });

        await service.DeleteAsync(_userId, 1);

        Assert.True(second.IsDefault);
        Assert.False(third.IsDefault);
    }

    [Fact]
    public async Task AddressService_Add11thAddress_ThrowsConflict()
    {
        var ten = Enumerable.Range(1, 10).Select(i => new Address { Id = i }).ToList();
        var service = CreateService(ten);

        await Assert.ThrowsAsync<ConflictException>(() => service.AddAsync(_userId, NewDto()));
        _uow.Verify(u => u.SaveChangesAsync(), Times.Never);
    }
}