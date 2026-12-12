using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Models;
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

public class PaymentServiceTests
{
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IPaymentRepository> _payments = new();
    private readonly Mock<IOrderRepository> _orders = new();
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IPaymentGateway> _gateway = new();
    private readonly Mock<IUserDirectory> _users = new();
    private readonly Mock<IEmailQueue> _emails = new();
    private readonly Mock<IAppLinks> _links = new();
    private readonly PaymentService _sut;

    private static readonly Guid OwnerId = Guid.NewGuid();

    public PaymentServiceTests()
    {
        _uow.Setup(u => u.Payments).Returns(_payments.Object);
        _uow.Setup(u => u.Orders).Returns(_orders.Object);
        _uow.Setup(u => u.Products).Returns(_products.Object);

        _gateway.Setup(g => g.Name).Returns("Stripe");
        _gateway.Setup(g => g.Currency).Returns("egp");
        _gateway.Setup(g => g.IsEnabled).Returns(true);

        _users.Setup(u => u.GetContactAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) =>
                new UserContact(id, "Doaa", "doaa@test.com", true));

        _links.Setup(l => l.Order(It.IsAny<int>())).Returns("https://shop.test/orders/1");
        _links.Setup(l => l.PaymentSuccess(It.IsAny<int>())).Returns("https://shop.test/payment/success");
        _links.Setup(l => l.PaymentCancelled(It.IsAny<int>())).Returns("https://shop.test/payment/cancelled");

        _payments.Setup(p => p.GetPendingByOrderAsync(It.IsAny<int>()))
            .ReturnsAsync(new List<Payment>());

        _sut = new PaymentService(
            _uow.Object, _gateway.Object, _users.Object,
            _emails.Object, _links.Object, NullLogger<PaymentService>.Instance);
    }

    // ───────── helpers ─────────

    private static Order NewOrder(Guid? userId = null, OrderStatus status = OrderStatus.Pending)
    {
        var order = new Order
        {
            Id = 1,
            UserId = userId ?? OwnerId,
            OrderNumber = "ORD-TEST",
            Status = status,
            PaymentMethod = PaymentMethod.Card,
            PaymentStatus = PaymentStatus.Pending,
            TotalAmount = 200m,
            ShippingAddress = new ShippingAddress
            {
                FullName = "x",
                Phone = "x",
                Street = "x",
                City = "x"
            }
        };

        order.Items.Add(new OrderItem
        {
            ProductId = 1,
            ProductName = "Phone",
            Sku = "PH-1",
            UnitPrice = 100m,
            Quantity = 2
        });

        return order;
    }

    private static Payment NewPayment(Order order, PaymentStatus status = PaymentStatus.Pending) => new()
    {
        Id = 1,
        OrderId = order.Id,
        Order = order,
        Provider = "Stripe",
        ProviderSessionId = "cs_1",
        Amount = order.TotalAmount,
        Currency = "egp",
        Status = status
    };

    private void SetupWebhook(GatewayEvent evt)
        => _gateway.Setup(g => g.ParseWebhook(It.IsAny<string>(), It.IsAny<string>())).Returns(evt);

    private static GatewayEvent SucceededEvent(long amountMinor = 20000, string currency = "egp")
        => new("evt_1", GatewayEventType.PaymentSucceeded, "cs_1", "pi_1", amountMinor, currency);

    // ───────── Webhook ─────────

    [Fact]
    public async Task Webhook_InvalidSignature_ThrowsBadRequest()
    {
        _gateway.Setup(g => g.ParseWebhook(It.IsAny<string>(), It.IsAny<string>()))
            .Throws(new InvalidWebhookSignatureException());

        await Assert.ThrowsAsync<BadRequestException>(
            () => _sut.HandleWebhookAsync("{}", "bad"));

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Webhook_PaymentSucceeded_MarksOrderPaid()
    {
        var order = NewOrder();
        var payment = NewPayment(order);
        SetupWebhook(SucceededEvent());
        _payments.Setup(p => p.GetBySessionIdAsync("cs_1")).ReturnsAsync(payment);

        await _sut.HandleWebhookAsync("{}", "sig");

        Assert.Equal(PaymentStatus.Paid, payment.Status);
        Assert.Equal("pi_1", payment.ProviderPaymentId);
        Assert.NotNull(payment.PaidAtUtc);
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(PaymentStatus.Paid, order.PaymentStatus);

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _emails.Verify(e => e.Enqueue(It.IsAny<EmailMessage>()), Times.Once);
    }

    [Fact]
    public async Task Webhook_DuplicateEvent_DoesNothing()
    {
        var order = NewOrder(status: OrderStatus.Paid);
        var payment = NewPayment(order, PaymentStatus.Paid);
        SetupWebhook(SucceededEvent());
        _payments.Setup(p => p.GetBySessionIdAsync("cs_1")).ReturnsAsync(payment);

        await _sut.HandleWebhookAsync("{}", "sig");

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _emails.Verify(e => e.Enqueue(It.IsAny<EmailMessage>()), Times.Never);
    }

    [Fact]
    public async Task Webhook_AmountMismatch_DoesNotMarkPaid()
    {
        var order = NewOrder();
        var payment = NewPayment(order);
        SetupWebhook(SucceededEvent(amountMinor: 100));
        _payments.Setup(p => p.GetBySessionIdAsync("cs_1")).ReturnsAsync(payment);

        await _sut.HandleWebhookAsync("{}", "sig");

        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal(OrderStatus.Pending, order.Status);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // ───────── Start payment ─────────

    [Fact]
    public async Task Start_AnotherUsersOrder_ThrowsNotFound()
    {
        _orders.Setup(o => o.GetForPaymentAsync(1)).ReturnsAsync(NewOrder(userId: Guid.NewGuid()));

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.StartCardPaymentAsync(OwnerId, 1));

        _gateway.Verify(g => g.CreateCheckoutSessionAsync(
            It.IsAny<GatewaySessionRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Start_ExpiresPreviousOpenSession()
    {
        var order = NewOrder();
        var old = NewPayment(order);
        _orders.Setup(o => o.GetForPaymentAsync(1)).ReturnsAsync(order);
        _payments.Setup(p => p.GetPendingByOrderAsync(1)).ReturnsAsync(new List<Payment> { old });
        _gateway.Setup(g => g.GetSessionStateAsync("cs_1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GatewaySessionState(GatewaySessionStatus.Open, null));
        _gateway.Setup(g => g.CreateCheckoutSessionAsync(
                It.IsAny<GatewaySessionRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GatewaySession("cs_2", "https://checkout.stripe.com/cs_2"));

        var result = await _sut.StartCardPaymentAsync(OwnerId, 1);

        _gateway.Verify(g => g.ExpireSessionAsync("cs_1", It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(PaymentStatus.Cancelled, old.Status);
        Assert.Equal("https://checkout.stripe.com/cs_2", result.Url);
        _payments.Verify(p => p.AddAsync(It.Is<Payment>(x => x.ProviderSessionId == "cs_2")), Times.Once);
    }

    [Fact]
    public async Task Start_PreviousSessionAlreadyPaid_ThrowsConflict()
    {
        var order = NewOrder();
        var old = NewPayment(order);
        _orders.Setup(o => o.GetForPaymentAsync(1)).ReturnsAsync(order);
        _payments.Setup(p => p.GetPendingByOrderAsync(1)).ReturnsAsync(new List<Payment> { old });
        _gateway.Setup(g => g.GetSessionStateAsync("cs_1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GatewaySessionState(GatewaySessionStatus.Paid, "pi_1"));

        await Assert.ThrowsAsync<ConflictException>(
            () => _sut.StartCardPaymentAsync(OwnerId, 1));

        _gateway.Verify(g => g.CreateCheckoutSessionAsync(
            It.IsAny<GatewaySessionRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ───────── Reconcile ─────────

    [Fact]
    public async Task Reconcile_PaidAtGateway_MarksPaid()
    {
        var order = NewOrder();
        var payment = NewPayment(order);
        _orders.Setup(o => o.GetForPaymentAsync(1)).ReturnsAsync(order);
        _payments.Setup(p => p.GetPendingByOrderAsync(1)).ReturnsAsync(new List<Payment> { payment });
        _gateway.Setup(g => g.GetSessionStateAsync("cs_1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GatewaySessionState(GatewaySessionStatus.Paid, "pi_9"));

        await _sut.ReconcileOrderAsync(1);

        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(PaymentStatus.Paid, order.PaymentStatus);
        Assert.Equal(PaymentStatus.Paid, payment.Status);
        Assert.Equal("pi_9", payment.ProviderPaymentId);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Reconcile_Unpaid_CancelsAndRestoresStock()
    {
        var order = NewOrder();
        var payment = NewPayment(order);
        var product = new Product { Id = 1, Name = "Phone", StockQuantity = 5, IsActive = true };

        _orders.Setup(o => o.GetForPaymentAsync(1)).ReturnsAsync(order);
        _payments.Setup(p => p.GetPendingByOrderAsync(1)).ReturnsAsync(new List<Payment> { payment });
        _products.Setup(p => p.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync(new List<Product> { product });
        _gateway.Setup(g => g.GetSessionStateAsync("cs_1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GatewaySessionState(GatewaySessionStatus.Expired, null));

        await _sut.ReconcileOrderAsync(1);

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(PaymentStatus.Expired, order.PaymentStatus);
        Assert.Equal(7, product.StockQuantity);          // 5 + 2
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ───────── Refund ─────────

    [Fact]
    public async Task Refund_NoPaidPayment_ThrowsConflict()
    {
        var order = NewOrder(status: OrderStatus.Paid);
        _payments.Setup(p => p.GetPaidByOrderAsync(1)).ReturnsAsync((Payment?)null);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.RefundAsync(order));

        _gateway.Verify(g => g.RefundAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}