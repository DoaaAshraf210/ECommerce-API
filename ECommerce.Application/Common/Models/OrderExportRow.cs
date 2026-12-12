using ECommerce.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Common.Models
{
    public sealed record OrderExportRow(
     string OrderNumber, DateTime CreatedAt, OrderStatus Status, PaymentMethod PaymentMethod,
     PaymentStatus PaymentStatus, int ItemsCount, decimal TotalAmount,
     string FullName, string Phone, string City, string Street, string? PostalCode);

    public sealed record CsvFile(string FileName, byte[] Content);
}
