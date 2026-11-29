namespace ECommerce.Application.DTOs.Addresses;

public record AddressDto(
    int Id, string? Label, string FullName, string Phone,
    string Street, string City, string? PostalCode, bool IsDefault);

public record SaveAddressDto(
    string? Label, string FullName, string Phone,
    string Street, string City, string? PostalCode, bool IsDefault);