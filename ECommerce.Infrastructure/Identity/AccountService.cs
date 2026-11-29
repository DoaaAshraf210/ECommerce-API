using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.DTOs.Account;
using ECommerce.Infrastructure.Identity;
using ECommerce.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

public class AccountService : IAccountService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;
    private readonly ILogger<AccountService> _logger;

    public AccountService(UserManager<ApplicationUser> userManager, ApplicationDbContext db,
        ILogger<AccountService> logger)
    {
        _userManager = userManager;
        _db = db;
        _logger = logger;
    }

    public async Task<ProfileDto> GetProfileAsync(Guid userId)
    {
        var user = await FindAsync(userId);
        var roles = await _userManager.GetRolesAsync(user);
        var logins = await _userManager.GetLoginsAsync(user);

        return new ProfileDto(
            user.Id, user.FullName, user.Email ?? "", user.EmailConfirmed,
            roles.ToList(), await _userManager.HasPasswordAsync(user),
            logins.Select(l => l.LoginProvider).ToList(), user.CreatedAt);
    }

    public async Task<ProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileDto dto)
    {
        var user = await FindAsync(userId);
        user.FullName = dto.FullName.Trim();

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            throw new BadRequestException(string.Join(" ", result.Errors.Select(e => e.Description)));

        return await GetProfileAsync(userId);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordDto dto)
    {
        var user = await FindAsync(userId);

        if (!await _userManager.HasPasswordAsync(user))
            throw new BadRequestException(
                "Your account has no password. Use 'Forgot password' to set one.");

        var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);

        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.PasswordMismatch)))
                throw new BadRequestException("Current password is incorrect.");

            throw new BadRequestException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        await RefreshTokenHelper.RevokeAllAsync(_db, user.Id);
        _logger.LogInformation("Password changed. UserId: {UserId}", user.Id);
    }

    private async Task<ApplicationUser> FindAsync(Guid id)
        => await _userManager.FindByIdAsync(id.ToString()) ?? throw new NotFoundException("User", id);
}