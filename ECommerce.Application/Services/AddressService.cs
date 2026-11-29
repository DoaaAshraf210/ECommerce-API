using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.DTOs.Addresses;
using ECommerce.Application.Interfaces.Repositories;

public class AddressService : IAddressService
{
    private const int MaxAddresses = 10;
    private readonly IUnitOfWork _uow;

    public AddressService(IUnitOfWork uow) => _uow = uow;

    public async Task<List<AddressDto>> GetMyAsync(Guid userId)
        => (await _uow.Addresses.GetByUserAsync(userId)).Select(a => a.ToDto()).ToList();

    public async Task<AddressDto> AddAsync(Guid userId, SaveAddressDto dto)
    {
        var all = await _uow.Addresses.GetByUserAsync(userId);
        if (all.Count >= MaxAddresses)
            throw new ConflictException($"You can save at most {MaxAddresses} addresses.");

        var address = dto.ToEntity(userId);
        address.IsDefault = dto.IsDefault || all.Count == 0;

        if (address.IsDefault)
            foreach (var a in all) a.IsDefault = false;

        await _uow.Addresses.AddAsync(address);
        await _uow.SaveChangesAsync();
        return address.ToDto();
    }

    public async Task<AddressDto> UpdateAsync(Guid userId, int id, SaveAddressDto dto)
    {
        var all = await _uow.Addresses.GetByUserAsync(userId);
        var address = all.FirstOrDefault(a => a.Id == id) ?? throw new NotFoundException("Address", id);

        address.UpdateFrom(dto);

        if (dto.IsDefault && !address.IsDefault)
            foreach (var a in all) a.IsDefault = a.Id == id;

        await _uow.SaveChangesAsync();
        return address.ToDto();
    }

    public async Task DeleteAsync(Guid userId, int id)
    {
        var all = await _uow.Addresses.GetByUserAsync(userId);
        var address = all.FirstOrDefault(a => a.Id == id) ?? throw new NotFoundException("Address", id);

        _uow.Addresses.Delete(address);                     

        if (address.IsDefault)
        {
            address.IsDefault = false;
            var next = all.Where(a => a.Id != id).OrderBy(a => a.Id).FirstOrDefault();
            if (next is not null) next.IsDefault = true;
        }

        await _uow.SaveChangesAsync();
    }

  
    public async Task SetDefaultAsync(Guid userId, int id)
    {
        var all = await _uow.Addresses.GetByUserAsync(userId);
        var address = all.FirstOrDefault(a => a.Id == id) ?? throw new NotFoundException("Address", id);
        foreach (var a in all) a.IsDefault = a.Id == id;
        await _uow.SaveChangesAsync();
    }
}