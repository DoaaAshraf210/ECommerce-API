using ECommerce.Application.Common;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Models;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Domain.Enums;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ECommerce.Application.Services
{
    

    public class OrderExportService : IOrderExportService
    {
        private const int MaxRows = 20_000;
        private const int MaxRangeDays = 366;

        private readonly IUnitOfWork _uow;
        private readonly ILogger<OrderExportService> _logger;

        public OrderExportService(IUnitOfWork uow, ILogger<OrderExportService> logger)
        {
            _uow = uow;
            _logger = logger;
        }

        public async Task<CsvFile> ExportAsync(Guid adminId, OrderStatus? status, DateOnly? from, DateOnly? to)
        {
            var toDate = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
            var fromDate = from ?? toDate.AddDays(-29);

            if (fromDate > toDate)
                throw new BadRequestException("'from' must be on or before 'to'.");

            if (toDate.DayNumber - fromDate.DayNumber > MaxRangeDays)
                throw new BadRequestException("The date range can't exceed one year.");

            var fromUtc = DateTime.SpecifyKind(fromDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            var toUtc = DateTime.SpecifyKind(toDate.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

            var rows = await _uow.Orders.GetForExportAsync(status, fromUtc, toUtc, MaxRows + 1);

            if (rows.Count > MaxRows)
                throw new BadRequestException($"More than {MaxRows} orders match. Please narrow the date range.");

            var sb = new StringBuilder();
            sb.Append("OrderNumber,CreatedAtUtc,Status,PaymentMethod,PaymentStatus,Items,Total,FullName,Phone,City,Street,PostalCode\r\n");

            foreach (var r in rows)
            {
                sb.Append(CsvBuilder.Escape(r.OrderNumber)).Append(',')
                  .Append(r.CreatedAt.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)).Append(',')
                  .Append(r.Status).Append(',')
                  .Append(r.PaymentMethod).Append(',')
                  .Append(r.PaymentStatus).Append(',')
                  .Append(r.ItemsCount).Append(',')
                  .Append(r.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
                  .Append(CsvBuilder.Escape(r.FullName)).Append(',')
                  .Append(CsvBuilder.Escape(r.Phone)).Append(',')
                  .Append(CsvBuilder.Escape(r.City)).Append(',')
                  .Append(CsvBuilder.Escape(r.Street)).Append(',')
                  .Append(CsvBuilder.Escape(r.PostalCode)).Append("\r\n");
            }

            var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
            var content = utf8.GetPreamble().Concat(utf8.GetBytes(sb.ToString())).ToArray();

            _logger.LogInformation("Admin {AdminId} exported {Count} orders ({From} to {To})",
                adminId, rows.Count, fromDate, toDate);

            return new CsvFile($"orders-{fromDate:yyyy-MM-dd}_to_{toDate:yyyy-MM-dd}.csv", content);
        }
    }
}
