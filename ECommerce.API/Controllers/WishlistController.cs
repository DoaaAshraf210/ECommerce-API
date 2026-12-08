using ECommerce.API.Extensions;
using ECommerce.Application.DTOs.Products;
using ECommerce.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers
{
    [ApiController]
    [Route("api/me/wishlist")]
    [Authorize]
    public class WishlistController : ControllerBase
    {
        private readonly IWishlistService _service;
        public WishlistController(IWishlistService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<List<ProductDto>>> Get()
            => Ok(await _service.GetAsync(User.GetUserId()));

        [HttpGet("ids")]
        public async Task<ActionResult<List<int>>> GetIds()
            => Ok(await _service.GetIdsAsync(User.GetUserId()));

        [HttpPut("{productId:int}")]
        public async Task<IActionResult> Add(int productId)
        {
            await _service.AddAsync(User.GetUserId(), productId);
            return NoContent();
        }

        [HttpDelete("{productId:int}")]
        public async Task<IActionResult> Remove(int productId)
        {
            await _service.RemoveAsync(User.GetUserId(), productId);
            return NoContent();
        }
    }
}
