using ECommerce.API.Extensions;
using ECommerce.API.Models;
using ECommerce.Application.DTOs.Auth;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.API.Controllers
{

    [Route("api/[controller]")]
    [ApiController]
    [EnableRateLimiting("auth")]
    public class AuthController : ControllerBase
    {

        private readonly IAuthService _auth;

        public AuthController(IAuthService auth) => _auth = auth;

        [HttpPost("register")]
        public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
            => Ok(await _auth.RegisterAsync(dto));

        [HttpPost("login")]
        public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
            => Ok(await _auth.LoginAsync(dto));

        [HttpPost("refresh")]
        public async Task<ActionResult<AuthResponseDto>> Refresh(RefreshTokenDto dto)
        => Ok(await _auth.RefreshAsync(dto));


        [HttpPost("logout")]
        public async Task<IActionResult> Logout(RefreshTokenDto dto)
        {
            await _auth.LogoutAsync(dto);
           return  NoContent();
        }

        [HttpPost("forgot-password")]
        [EnableRateLimiting("email")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
        {
            await _auth.ForgotPasswordAsync(dto);
            return Ok(ApiResponse<object?>.Ok(null,
                "If this email is registered, a password reset link has been sent."));
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordDto dto)
        {
            await _auth.ResetPasswordAsync(dto);
            return NoContent();
        }


        [HttpPost("google")]
        public async Task<ActionResult<AuthResponseDto>> Googel(GoogleLoginDto dto) 
            => await _auth.GoogleLoginAsync(dto);
     
        [HttpPost("confirm-email")]
        public async Task<IActionResult> ConfirmEmail(ConfirmEmailDto dto)
        {
            await _auth.ConfirmEmailAsync(dto);
            return NoContent();
        }

        [HttpPost("resend-confirmation")]
        [Authorize]
        [EnableRateLimiting("email")]
        public async Task<IActionResult> ResendConfirmation()
        {
            await _auth.ResendConfirmationAsync(User.GetUserId());
            return NoContent();
        }


    }
}
