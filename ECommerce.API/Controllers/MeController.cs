using ECommerce.API.Extensions;
using ECommerce.Application.DTOs.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.API.Controllers
{
    [ApiController]
    [Route("api/me")]
    [Authorize]
    public class MeController : ControllerBase
    {
        private readonly IAccountService _account;
        public MeController(IAccountService account) => _account = account;

        [HttpGet]
        public async Task<ActionResult<ProfileDto>> Get()
            => Ok(await _account.GetProfileAsync(User.GetUserId()));

        [HttpPut]
        public async Task<ActionResult<ProfileDto>> Update(UpdateProfileDto dto)
            => Ok(await _account.UpdateProfileAsync(User.GetUserId(), dto));

        [HttpPost("change-password")]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
        {
            await _account.ChangePasswordAsync(User.GetUserId(), dto);
            return NoContent();
        }
    }
}
