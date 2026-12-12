using ECommerce.API.Extensions;
using ECommerce.Application.Common.Constants;
using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Orders;
using ECommerce.Application.Services;
using ECommerce.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Stripe.V2.Data;

namespace ECommerce.API.Controllers
{
    [Route("api/admin/orders")]
    [ApiController]
    [Authorize(Roles =Roles.Admin)]
    public class AdminOrdersController : ControllerBase
    {
       
        private readonly IOrderService _service;
        private readonly IOrderExportService _export;

        public AdminOrdersController(IOrderService service, IOrderExportService export) { 
            _service = service; 
            _export = export;


                }

        [HttpGet]
        public async Task<ActionResult<PagedResult<OrderSummaryDto>>> GetAll(
            [FromQuery] OrderQueryParams query)
            => Ok(await _service.GetAllAsync(query));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<OrderDto>> GetById(int id)
            => Ok(await _service.GetByIdAsync(id));

        [HttpPut("{id:int}/status")]
        public async Task<ActionResult<OrderDto>> UpdateStatus(int id, UpdateOrderStatusDto dto)
            => Ok(await _service.UpdateStatusAsync(id, dto));
        [HttpGet("export")]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> Export(
    [FromQuery] OrderStatus? status,
    [FromQuery(Name = "from")] DateOnly? fromDate,
    [FromQuery(Name = "to")] DateOnly? toDate)
        {
            var file = await _export.ExportAsync(User.GetUserId(), status, fromDate, toDate);
            return File(file.Content, "text/csv; charset=utf-8", file.FileName);
        }
    }
}
