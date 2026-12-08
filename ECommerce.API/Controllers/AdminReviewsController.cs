using ECommerce.API.Extensions;
using ECommerce.Application.Common.Constants;
using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Reviews;
using ECommerce.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers
{
    [ApiController]
    [Route("api/admin/reviews")]
    [Authorize(Roles = Roles.Admin)]
    public class AdminReviewsController : ControllerBase
    {
        private readonly IReviewService _service;
        public AdminReviewsController(IReviewService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<PagedResult<AdminReviewDto>>> GetAll(
            [FromQuery] AdminReviewQueryParams query)
            => Ok(await _service.GetForAdminAsync(query));

        [HttpPut("{id:int}/hide")]
        public async Task<IActionResult> Hide(int id)
        {
            await _service.SetHiddenAsync(User.GetUserId(), id, true);
            return NoContent();
        }

        [HttpPut("{id:int}/show")]
        public async Task<IActionResult> Show(int id)
        {
            await _service.SetHiddenAsync(User.GetUserId(), id, false);
            return NoContent();
        }
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _service.AdminDeleteAsync(User.GetUserId(), id);
            return NoContent();
        }

    }
}
