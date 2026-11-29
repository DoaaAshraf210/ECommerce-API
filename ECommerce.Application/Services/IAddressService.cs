using ECommerce.Application.DTOs.Addresses;

public interface IAddressService
{
    Task<List<AddressDto>> GetMyAsync(Guid userId);
    Task<AddressDto> AddAsync(Guid userId, SaveAddressDto dto);
    Task<AddressDto> UpdateAsync(Guid userId, int id, SaveAddressDto dto);
    Task DeleteAsync(Guid userId, int id);
    Task SetDefaultAsync(Guid userId, int id);
}