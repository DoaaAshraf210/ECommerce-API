using System.Text;
using ECommerce.Application.Common;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Orders;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Payments;
using ECommerce.Application.Services;
using ECommerce.Domain.Entities;
using ECommerce.Domain.Enums;
using ECommerce.Domain.ValueObjects;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace ECommerce.Tests.Services;

// ═════════════════════════════════════════════════════════════
// 1) Order.ChangeStatus
// ═════════════════════════════════════════════════════════════
public class OrderChangeStatusTests
{
    [Fact]
    public void Order_ChangeStatus_SetsStatusAndAddsHistory()
    {
        var order = new Order();

        order.ChangeStatus(OrderStatus.Paid, OrderActor.System, "Payment confirmed");

        Assert.Equal(OrderStatus.Paid, order.Status);

        var entry = Assert.Single(order.History);
        Assert.Equal(OrderStatus.Paid, entry.Status);
        Assert.Equal(OrderActor.System, entry.Actor);
        Assert.Equal("Payment confirmed", entry.Note);
    }
}

// ═════════════════════════════════════════════════════════════
// 2) OrderService: السجل بيتسجل
// ═════════════════════════════════════════════════════════════
public class OrderServiceHistoryTests
{
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IOrderRepository> _orders = new();
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IUserDirectory> _users = new();
    private readonly Mock<IEmailQueue> _emails = new();
    private readonly Mock<IAppLinks> _links = new();
    private readonly Mock<IAdminNotifier> _notifier = new();
    private readonly Mock<IPaymentService> _payments = new();
    private readonly OrderService _sut;

    public OrderServiceHistoryTests()
    {
        _uow.Setup(u => u.Orders).Returns(_orders.Object);
        _uow.Setup(u => u.Products).Returns(_products.Object);

        _users.Setup(u => u.GetContactAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) =>
                new UserContact(id, "Doaa", "doaa@test.com", true));
        _links.Setup(l => l.Order(It.IsAny<int>())).Returns("https://shop.test/orders/5");
        _products.Setup(p => p.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync(new List<Product> { new() { Id = 1, StockQuantity = 7 } });
        _orders.Setup(o => o.GetHistoryAsync(It.IsAny<int>()))
       .ReturnsAsync(new List<OrderStatusHistory>());
        _sut = new OrderService(
            _uow.Object, NullLogger<OrderService>.Instance, _notifier.Object,
            _users.Object, _emails.Object, _links.Object, _payments.Object);
    }

    private static Order NewPendingOrder(Guid userId)
    {
        var order = new Order
        {
            Id = 5,
            UserId = userId,
            OrderNumber = "ORD-TEST",
            Status = OrderStatus.Pending,
            ShippingAddress = new ShippingAddress { FullName = "x", Phone = "x", Street = "x", City = "x" }
        };

        order.Items.Add(new OrderItem
        {
            ProductId = 1,
            ProductName = "Phone",
            Sku = "PH-1",
            UnitPrice = 100m,
            Quantity = 3
        });

        return order;
    }

    [Fact]
    public async Task CancelMyOrder_RecordsCustomerEntry()
    {
        var userId = Guid.NewGuid();
        var order = NewPendingOrder(userId);
        _orders.Setup(o => o.GetByIdWithItemsAsync(5)).ReturnsAsync(order);

        await _sut.CancelMyOrderAsync(userId, 5);

        var entry = Assert.Single(order.History);
        Assert.Equal(OrderStatus.Cancelled, entry.Status);
        Assert.Equal(OrderActor.Customer, entry.Actor);
        Assert.Equal("Cancelled by customer", entry.Note);
    }

    [Fact]
    public async Task UpdateStatus_RecordsAdminEntry()
    {
        var order = NewPendingOrder(Guid.NewGuid());
        _orders.Setup(o => o.GetByIdWithItemsAsync(5)).ReturnsAsync(order);

        await _sut.UpdateStatusAsync(5, new UpdateOrderStatusDto(OrderStatus.Paid));

        var entry = Assert.Single(order.History);
        Assert.Equal(OrderStatus.Paid, entry.Status);
        Assert.Equal(OrderActor.Admin, entry.Actor);
    }
    [Fact]
    public async Task GetMyOrder_ReturnsTimelineFromHistory()
    {
        var userId = Guid.NewGuid();
        var order = NewPendingOrder(userId);
        _orders.Setup(o => o.GetByIdWithItemsAsync(5)).ReturnsAsync(order);
        _orders.Setup(o => o.GetHistoryAsync(5)).ReturnsAsync(new List<OrderStatusHistory>
    {
        new() { Status = OrderStatus.Pending, Actor = OrderActor.Customer, Note = "Order placed" },
        new() { Status = OrderStatus.Paid, Actor = OrderActor.Admin }
    });

        var result = await _sut.GetMyOrderAsync(userId, 5);

        Assert.Equal(2, result.Timeline!.Count);
        Assert.Equal("Pending", result.Timeline[0].Status);
    }
}

// ═════════════════════════════════════════════════════════════
// 3) PaymentService: الـ Webhook بيسجل سطر System
// ═════════════════════════════════════════════════════════════
public class PaymentHistoryTests
{
    [Fact]
    public async Task Webhook_PaymentSucceeded_RecordsSystemEntry()
    {
        var uow = new Mock<IUnitOfWork>();
        var payments = new Mock<IPaymentRepository>();
        var gateway = new Mock<IPaymentGateway>();
        var users = new Mock<IUserDirectory>();
        var emails = new Mock<IEmailQueue>();
        var links = new Mock<IAppLinks>();

        uow.Setup(u => u.Payments).Returns(payments.Object);
        users.Setup(u => u.GetContactAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) =>
                new UserContact(id, "Doaa", "doaa@test.com", true));
        links.Setup(l => l.Order(It.IsAny<int>())).Returns("https://shop.test/orders/1");

        var order = new Order
        {
            Id = 1,
            UserId = Guid.NewGuid(),
            OrderNumber = "ORD-TEST",
            Status = OrderStatus.Pending,
            PaymentMethod = PaymentMethod.Card,
            PaymentStatus = PaymentStatus.Pending,
            TotalAmount = 200m,
            ShippingAddress = new ShippingAddress { FullName = "x", Phone = "x", Street = "x", City = "x" }
        };
        order.Items.Add(new OrderItem { ProductId = 1, ProductName = "Phone", Sku = "PH-1", UnitPrice = 100m, Quantity = 2 });

        var payment = new Payment
        {
            Id = 1,
            OrderId = 1,
            Order = order,
            Provider = "Stripe",
            ProviderSessionId = "cs_1",
            Amount = 200m,
            Currency = "egp",
            Status = PaymentStatus.Pending
        };

        gateway.Setup(g => g.ParseWebhook(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(new GatewayEvent("evt_1", GatewayEventType.PaymentSucceeded, "cs_1", "pi_1", 20000, "egp"));
        payments.Setup(p => p.GetBySessionIdAsync("cs_1")).ReturnsAsync(payment);

        var sut = new PaymentService(
            uow.Object, gateway.Object, users.Object, emails.Object, links.Object,
            NullLogger<PaymentService>.Instance);

        await sut.HandleWebhookAsync("{}", "sig");

        var entry = Assert.Single(order.History);
        Assert.Equal(OrderStatus.Paid, entry.Status);
        Assert.Equal(OrderActor.System, entry.Actor);
        Assert.Equal("Payment confirmed", entry.Note);
    }
}

// ═════════════════════════════════════════════════════════════
// 4) CsvBuilder.Escape
// ═════════════════════════════════════════════════════════════

public class CsvBuilderTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("abc", "abc")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("=SUM(A1)", "'=SUM(A1)")]
    [InlineData("@cmd", "'@cmd")]
    [InlineData("-5", "'-5")]
    [InlineData("+201012345678", "+201012345678")]
    [InlineData("+1+1", "'+1+1")]
    [InlineData("=1,2", "\"'=1,2\"")]
    public void CsvBuilder_Escape(string? input, string expected)
        => Assert.Equal(expected, CsvBuilder.Escape(input));
}

// ═════════════════════════════════════════════════════════════
// 5) OrderExportService
// ═════════════════════════════════════════════════════════════
public class OrderExportServiceTests
{
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IOrderRepository> _orders = new();
    private readonly OrderExportService _sut;

    private static readonly Guid AdminId = Guid.NewGuid();

    public OrderExportServiceTests()
    {
        _uow.Setup(u => u.Orders).Returns(_orders.Object);
        _sut = new OrderExportService(_uow.Object, NullLogger<OrderExportService>.Instance);
    }

    private void ReturnRows(List<OrderExportRow> rows)
        => _orders.Setup(o => o.GetForExportAsync(
                It.IsAny<OrderStatus?>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int>()))
            .ReturnsAsync(rows);

    private static OrderExportRow Row(string fullName = "Doaa") => new(
        "ORD-1", new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
        OrderStatus.Paid, PaymentMethod.Card, PaymentStatus.Paid,
        2, 200m, fullName, "01012345678", "Minya", "Street 1", null);

    [Fact]
    public async Task Export_FromAfterTo_ThrowsBadRequest()
    {
        await Assert.ThrowsAsync<BadRequestException>(() => _sut.ExportAsync(
            AdminId, null, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 1)));

        _orders.Verify(o => o.GetForExportAsync(
            It.IsAny<OrderStatus?>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Export_RangeOverOneYear_ThrowsBadRequest()
    {
        await Assert.ThrowsAsync<BadRequestException>(() => _sut.ExportAsync(
            AdminId, null, new DateOnly(2025, 1, 1), new DateOnly(2026, 12, 12)));
    }

    [Fact]
    public async Task Export_MoreThanMaxRows_ThrowsBadRequest()
    {
        ReturnRows(Enumerable.Range(0, 20_001).Select(_ => Row()).ToList());

        await Assert.ThrowsAsync<BadRequestException>(() => _sut.ExportAsync(
            AdminId, null, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 10)));
    }

    [Fact]
    public async Task Export_StartsWithUtf8Bom_AndHeaderRow()
    {
        ReturnRows(new List<OrderExportRow>());

        var file = await _sut.ExportAsync(
            AdminId, null, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 10));

        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, file.Content.Take(3).ToArray());

        var text = Encoding.UTF8.GetString(file.Content, 3, file.Content.Length - 3);
        Assert.StartsWith(
            "OrderNumber,CreatedAtUtc,Status,PaymentMethod,PaymentStatus,Items,Total,FullName,Phone,City,Street,PostalCode\r\n",
            text);

        Assert.Equal("orders-2026-12-01_to_2026-12-10.csv", file.FileName);
    }

    [Fact]
    public async Task Export_EscapesFormulaInCustomerName()
    {
        ReturnRows(new List<OrderExportRow> { Row("=HYPERLINK(\"http://evil.test\",\"x\")") });

        var file = await _sut.ExportAsync(
            AdminId, null, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 10));

        var text = Encoding.UTF8.GetString(file.Content, 3, file.Content.Length - 3);

        Assert.Contains("'=HYPERLINK", text);
        Assert.DoesNotContain(",=HYPERLINK", text);
        Assert.Contains("2026-12-01T10:00:00Z", text);
        Assert.Contains(",200.00,", text);
    }
}