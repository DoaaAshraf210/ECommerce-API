using ECommerce.Application.DTOs.Addresses;
using ECommerce.Domain.Entities;
using ECommerce.Domain.ValueObjects;

public static class AddressMappings
{
    public static AddressDto ToDto(this Address a)
        => new(a.Id, a.Label, a.FullName, a.Phone, a.Street, a.City, a.PostalCode, a.IsDefault);

    public static Address ToEntity(this SaveAddressDto d, Guid userId) => new()
    {
        UserId = userId,
        Label = d.Label?.Trim(),
        FullName = d.FullName.Trim(),
        Phone = d.Phone.Trim(),
        Street = d.Street.Trim(),
        City = d.City.Trim(),
        PostalCode = d.PostalCode?.Trim()
    };

    public static void UpdateFrom(this Address a, SaveAddressDto d)
    {
        a.Label = d.Label?.Trim(); a.FullName = d.FullName.Trim(); a.Phone = d.Phone.Trim();
        a.Street = d.Street.Trim(); a.City = d.City.Trim(); a.PostalCode = d.PostalCode?.Trim();
    }

    public static ShippingAddress ToShippingAddress(this Address a) => new()
    {
        FullName = a.FullName,
        Phone = a.Phone,
        Street = a.Street,
        City = a.City,
        PostalCode = a.PostalCode
    };
}