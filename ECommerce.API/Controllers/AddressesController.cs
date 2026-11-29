using ECommerce.API.Extensions;
using ECommerce.Application.DTOs.Addresses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers
{
    [ApiController]
    [Route("api/me/addresses")]
    [Authorize]
    public class AddressesController : ControllerBase
    {
        private readonly IAddressService _service;
        public AddressesController(IAddressService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<List<AddressDto>>> GetMine()
            => Ok(await _service.GetMyAsync(User.GetUserId()));

        [HttpPost]
        public async Task<ActionResult<AddressDto>> Add(SaveAddressDto dto)
            => StatusCode(StatusCodes.Status201Created, await _service.AddAsync(User.GetUserId(), dto));

        [HttpPut("{id:int}")]
        public async Task<ActionResult<AddressDto>> Update(int id, SaveAddressDto dto)
            => Ok(await _service.UpdateAsync(User.GetUserId(), id, dto));
        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Delete(int id)
        {
            await _service.DeleteAsync(User.GetUserId(), id);
            return NoContent();
        }
        [HttpPut("{id:int}/default")]
        public async Task<ActionResult> SetDefault(int id)
        {
            await _service.SetDefaultAsync(User.GetUserId(), id);
            return NoContent();
        }
    }
}
