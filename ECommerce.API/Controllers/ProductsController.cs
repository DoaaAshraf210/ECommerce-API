using ECommerce.API.Extensions;
using ECommerce.Application.Common.Constants;
using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Products;
using ECommerce.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _service;

        public ProductsController(IProductService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<PagedResult<ProductDto>>> GetAll([FromQuery] ProductQueryParams query)
     => Ok(await _service.GetPagedAsync(query, User.IsInRole(Roles.Admin)));


        [HttpGet("best-sellers")]
        public async Task<ActionResult<List<ProductDto>>> BestSellers(
    [FromQuery] int days = 30, [FromQuery] int take = 8)
    => Ok(await _service.GetBestSellersAsync(days, take));


        [HttpGet("{id:int}")]
        public async Task<ActionResult<ProductDto>> GetById(int id)
            => Ok(await _service.GetByIdAsync(id, User.IsInRole(Roles.Admin)));
        [HttpPost]
        [Authorize(Roles = Roles.Admin)]

        public async Task<ActionResult<ProductDto>> Create(CreateProductDto dto)
        {
            var created = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = Roles.Admin)]

        public async Task<IActionResult> Update(int id, UpdateProductDto dto)
        {
            await _service.UpdateAsync(id, dto);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = Roles.Admin)]

        public async Task<IActionResult> Delete(int id)
        {
            await _service.DeleteAsync(id);
            return NoContent();
        }


        [HttpPatch("{id:int}/stock")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<ActionResult<StockAdjustmentResultDto>> AdjustStock(int id, AdjustStockDto dto)
    => Ok(await _service.AdjustStockAsync(User.GetUserId(), id, dto));



    }
}
