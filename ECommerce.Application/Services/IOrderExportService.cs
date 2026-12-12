using ECommerce.Application.Common.Models;
using ECommerce.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Services
{
    public interface IOrderExportService
    {
        Task<CsvFile> ExportAsync(Guid adminId, OrderStatus? status, DateOnly? from, DateOnly? to);
    }
}
