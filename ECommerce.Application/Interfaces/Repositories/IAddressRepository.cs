using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Domain.Entities;

public interface IAddressRepository : IGenericRepository<Address>
{
    Task<List<Address>> GetByUserAsync(Guid userId);
}

