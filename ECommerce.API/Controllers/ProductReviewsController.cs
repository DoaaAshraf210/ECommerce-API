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
    [Route("api/products/{productId:int}/reviews")]
    public class ProductReviewsController : ControllerBase
    {
        private readonly IReviewService _service;
        public ProductReviewsController(IReviewService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<PagedResult<ReviewDto>>> GetAll(
            int productId, [FromQuery] ReviewQueryParams query)
            => Ok(await _service.GetProductReviewsAsync(productId, query));

        [HttpGet("summary")]
        public async Task<ActionResult<RatingSummaryDto>> Summary(int productId)
            => Ok(await _service.GetSummaryAsync(productId));

        [HttpGet("eligibility")]
        [Authorize]
        public async Task<ActionResult<ReviewEligibilityDto>> Eligibility(int productId)
            => Ok(await _service.GetEligibilityAsync(User.GetUserId(), productId));

        [HttpPost]
        [Authorize]
        public async Task<ActionResult<ReviewDto>> Create(int productId, SaveReviewDto dto)
            => StatusCode(StatusCodes.Status201Created,
                await _service.CreateAsync(User.GetUserId(), productId, dto));
    }
}
