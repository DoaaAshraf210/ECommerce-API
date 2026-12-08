using ECommerce.API.Extensions;
using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Reviews;
using ECommerce.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers
{
    [ApiController]
    [Authorize]
    public class ReviewsController : ControllerBase
    {
        private readonly IReviewService _service;
        public ReviewsController(IReviewService service) => _service = service;

        [HttpGet("~/api/me/reviews")]
        public async Task<ActionResult<PagedResult<MyReviewDto>>> Mine([FromQuery] ReviewQueryParams query)
            => Ok(await _service.GetMyReviewsAsync(User.GetUserId(), query));

        [HttpPut("~/api/reviews/{id:int}")]
        public async Task<ActionResult<ReviewDto>> Update(int id, SaveReviewDto dto)
            => Ok(await _service.UpdateAsync(User.GetUserId(), id, dto));

        [HttpDelete("~/api/reviews/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _service.DeleteAsync(User.GetUserId(), id);
            return NoContent();
        }
    }
}
