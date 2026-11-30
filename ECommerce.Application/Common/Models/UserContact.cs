namespace ECommerce.Application.Common.Models;

public sealed record UserContact(Guid Id, string FullName, string Email, bool EmailConfirmed);