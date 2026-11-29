namespace ECommerce.Application.DTOs.Account;

public record ProfileDto(
    Guid Id, string FullName, string Email, bool EmailConfirmed,
    List<string> Roles, bool HasPassword, List<string> LoginProviders, DateTime CreatedAt);

public record UpdateProfileDto(string FullName);
public record ChangePasswordDto(string CurrentPassword, string NewPassword);