using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.DTOs.Orders
{
    public record OrderTimelineEntryDto(string Status, string Actor, string? Note, DateTime ChangedAtUtc);
}
