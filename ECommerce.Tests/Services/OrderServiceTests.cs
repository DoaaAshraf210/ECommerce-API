using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Notifications;
using ECommerce.Application.DTOs.Orders;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Services;
using ECommerce.Domain.Entities;
using ECommerce.Domain.Enums;
using ECommerce.Domain.ValueObjects;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Tests.Services
{
    public class OrderServiceTests
    {

        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly Mock<ICartRepository> _carts = new();
        private readonly Mock<IOrderRepository> _orders = new();
        private readonly Mock<IProductRepository> _products = new();
        private readonly Mock<IAddressRepository> _addresses = new();
        private readonly OrderService _sut;
        private readonly Mock<IUserDirectory> _users = new();
        private readonly Mock<IEmailQueue> _emails = new();
        private readonly Mock<IAppLinks> _links = new();
        private readonly Mock<IPaymentService> _payments = new();

        private readonly Mock<IAdminNotifier> _notifier = new();

        public OrderServiceTests()
        {
            _uow.Setup(u => u.Carts).Returns(_carts.Object);
            _uow.Setup(u => u.Orders).Returns(_orders.Object);
            _uow.Setup(u => u.Products).Returns(_products.Object);
            _uow.Setup(u => u.Addresses).Returns(_addresses.Object);


            _users.Setup(u => u.GetContactAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                  .ReturnsAsync((Guid id, CancellationToken _) =>
                      new UserContact(id, "Doaa", "doaa@test.com", true));
            _links.Setup(l => l.Order(It.IsAny<int>())).Returns("https://shop.test/orders/1");
            _payments.Setup(p => p.CardPaymentsEnabled).Returns(true);
            _orders.Setup(o => o.GetHistoryAsync(It.IsAny<int>()))
       .ReturnsAsync(new List<OrderStatusHistory>());




            _sut = new OrderService(_uow.Object,
                new NullLogger<OrderService>(),
                _notifier.Object,
                _users.Object,
                _emails.Object,
                _links.Object,
                _payments.Object);





        }

        private static CheckoutDto ValidCheckout() =>
      new(new ShippingAddressDto("Doaa", "01012345678", "Street 1", "Minya", null), null);

        private static Product NewProduct(int id = 1, int stock = 10, decimal price = 100m) =>
            new() { Id = id, Name = "Phone", Sku = $"PH-{id}", Price = price, StockQuantity = stock, IsActive = true };


        private static Order NewOrder(Guid userId, OrderStatus status, int productId = 1, int quantity = 3)
        {
            var order = new Order
            {
                Id = 5,
                UserId = userId,
                OrderNumber = "ORD-TEST",
                Status = status,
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
                ProductId = productId,
                ProductName = "Phone",
                Sku = "PH-1",
                UnitPrice = 100m,
                Quantity = quantity
            });

            return order;
        }
        [Fact]
        public async Task CheckoutAsync_CartIsEmpty_ThrowsBadRequest()
        {
            // Arrange
            var userId = Guid.NewGuid();
            _carts.Setup(c => c.GetByUserIdWithItemsAsync(userId))
                  .ReturnsAsync(new Cart { UserId = userId });

            // Act + Assert
            await Assert.ThrowsAsync<BadRequestException>(
                () => _sut.CheckoutAsync(userId, ValidCheckout()));

            _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CheckoutAsync_ValidCart_CreatesOrderDecreasesStockAndClearsCart()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var product = NewProduct(stock: 10, price: 100m);
            var cart = new Cart { UserId = userId };
            cart.Items.Add(new CartItem { ProductId = product.Id, Product = product, Quantity = 3 });

            _carts.Setup(c => c.GetByUserIdWithItemsAsync(userId)).ReturnsAsync(cart);

            // Act
            var result = await _sut.CheckoutAsync(userId, ValidCheckout());

            // Assert
            Assert.Equal(7, product.StockQuantity);
            Assert.Empty(cart.Items);
            Assert.Equal(300m, result.TotalAmount);
            Assert.Equal("Pending", result.Status);

            _orders.Verify(o => o.AddAsync(It.IsAny<Order>()), Times.Once);
            _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CheckoutAsync_QuantityExceedsStock_ThrowsConflict()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var product = NewProduct(stock: 3);
            var cart = new Cart { UserId = userId };
            cart.Items.Add(new CartItem { ProductId = product.Id, Product = product, Quantity = 5 });

            _carts.Setup(c => c.GetByUserIdWithItemsAsync(userId)).ReturnsAsync(cart);

            // Act + Assert
            await Assert.ThrowsAsync<ConflictException>(
                () => _sut.CheckoutAsync(userId, ValidCheckout()));

            Assert.Equal(3, product.StockQuantity);
            _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CheckoutAsync_InactiveProduct_ThrowsBadRequest()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var product = NewProduct(stock: 10);
            product.IsActive = false;
            var cart = new Cart { UserId = userId };
            cart.Items.Add(new CartItem { ProductId = product.Id, Product = product, Quantity = 1 });

            _carts.Setup(c => c.GetByUserIdWithItemsAsync(userId)).ReturnsAsync(cart);

            // Act + Assert
            await Assert.ThrowsAsync<BadRequestException>(
                () => _sut.CheckoutAsync(userId, ValidCheckout()));

            Assert.Equal(10, product.StockQuantity);
            _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CancelMyOrderAsync_PendingOrder_RestoresStock()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var product = NewProduct(id: 1, stock: 7);
            var order = NewOrder(userId, OrderStatus.Pending, productId: 1, quantity: 3);

            _orders.Setup(o => o.GetByIdWithItemsAsync(5)).ReturnsAsync(order);
            _products.Setup(p => p.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>()))
                     .ReturnsAsync(new List<Product> { product });

            // Act
            var result = await _sut.CancelMyOrderAsync(userId, 5);

            // Assert
            Assert.Equal(10, product.StockQuantity);      // 7 + 3
            Assert.Equal("Cancelled", result.Status);
            _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CancelMyOrderAsync_PaidOrder_ThrowsConflict()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var order = NewOrder(userId, OrderStatus.Paid);

            _orders.Setup(o => o.GetByIdWithItemsAsync(5)).ReturnsAsync(order);

            // Act + Assert
            await Assert.ThrowsAsync<ConflictException>(
                () => _sut.CancelMyOrderAsync(userId, 5));

            Assert.Equal(OrderStatus.Paid, order.Status);
            _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateStatusAsync_InvalidTransition_ThrowsConflict()
        {
            // Arrange
            var order = NewOrder(Guid.NewGuid(), OrderStatus.Shipped);

            _orders.Setup(o => o.GetByIdWithItemsAsync(5)).ReturnsAsync(order);

            // Act + Assert
            await Assert.ThrowsAsync<ConflictException>(
                () => _sut.UpdateStatusAsync(5, new UpdateOrderStatusDto(OrderStatus.Pending)));

            Assert.Equal(OrderStatus.Shipped, order.Status);
            _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }
        [Fact]
        public async Task GetMyOrderAsync_OrderBelongsToAnotherUser_ThrowsNotFound()
        {
            // Arrange
            var ownerId = Guid.NewGuid();
            var strangerId = Guid.NewGuid();
            var order = NewOrder(ownerId, OrderStatus.Pending);

            _orders.Setup(o => o.GetByIdWithItemsAsync(5)).ReturnsAsync(order);

            // Act + Assert
            await Assert.ThrowsAsync<NotFoundException>(
                () => _sut.GetMyOrderAsync(strangerId, 5));
        }
        [Fact]
        public async Task CheckoutAsync_ValidCart_NotifiesAdmins()
        {
            var userId = Guid.NewGuid();
            var product = NewProduct(stock: 10, price: 100m);
            var cart = new Cart { UserId = userId };
            cart.Items.Add(new CartItem { ProductId = product.Id, Product = product, Quantity = 3 });

            _carts.Setup(c => c.GetByUserIdWithItemsAsync(userId)).ReturnsAsync(cart);

            // Act
            await _sut.CheckoutAsync(userId, ValidCheckout());

            // Assert
            _notifier.Verify(n => n.OrderCreatedAsync(
                It.Is<OrderCreatedNotification>(x =>
                    !string.IsNullOrWhiteSpace(x.OrderNumber) &&
                    x.TotalAmount == 300m),
                It.IsAny<CancellationToken>()), Times.Once);

        }

        [Fact]
        public async Task CheckoutAsync_EmptyCart_DoesNotNotify()
        {
            // Arrange
            var userId = Guid.NewGuid();
            _carts.Setup(c => c.GetByUserIdWithItemsAsync(userId))
                  .ReturnsAsync(new Cart { UserId = userId });

            // Act
            await Assert.ThrowsAsync<BadRequestException>(
                () => _sut.CheckoutAsync(userId, ValidCheckout()));

            // Assert
            VerifyNoNotifications();
        }

        [Fact]
        public async Task CheckoutAsync_InsufficientStock_DoesNotNotify()
        {
            var userId = Guid.NewGuid();
            var product = NewProduct(stock: 3);
            var cart = new Cart { UserId = userId };
            cart.Items.Add(new CartItem { ProductId = product.Id, Product = product, Quantity = 5 });

            _carts.Setup(c => c.GetByUserIdWithItemsAsync(userId)).ReturnsAsync(cart);

            // Act
            await Assert.ThrowsAsync<ConflictException>(
                () => _sut.CheckoutAsync(userId, ValidCheckout()));

            // Assert
            VerifyNoNotifications();
        }

        [Theory]
        [InlineData(8, 3, true)]    
        [InlineData(20, 3, false)]  
        public async Task CheckoutAsync_StockDropsToThreshold_SendsLowStock(
            int stock, int quantity, bool shouldNotify)
        {
            // Arrange
            var userId = Guid.NewGuid();
            var product = NewProduct(stock: stock);
            var cart = new Cart { UserId = userId };
            cart.Items.Add(new CartItem { ProductId = product.Id, Product = product, Quantity = quantity });

            _carts.Setup(c => c.GetByUserIdWithItemsAsync(userId)).ReturnsAsync(cart);

            // Act
            await _sut.CheckoutAsync(userId, ValidCheckout());

            // Assert
            _notifier.Verify(n => n.LowStockAsync(
                It.Is<IReadOnlyList<LowStockNotification>>(l =>
                    l.Count == 1 &&
                    l[0].ProductId == product.Id &&
                    l[0].StockQuantity == stock - quantity),
                It.IsAny<CancellationToken>()),
                shouldNotify ? Times.Once() : Times.Never());
        }

        // ───────── Helper ─────────
        private void VerifyNoNotifications()
        {
            _notifier.Verify(n => n.OrderCreatedAsync(
                It.IsAny<OrderCreatedNotification>(), It.IsAny<CancellationToken>()), Times.Never);
            _notifier.Verify(n => n.LowStockAsync(
                It.IsAny<IReadOnlyList<LowStockNotification>>(), It.IsAny<CancellationToken>()), Times.Never);
        }








        // ===== Email tests =====

        private void SetupCartForEmailTests(Guid userId)
        {
            var product = NewProduct();
            var cart = new Cart { UserId = userId };
            cart.Items.Add(new CartItem { ProductId = product.Id, Product = product, Quantity = 1 });

            _carts.Setup(c => c.GetByUserIdWithItemsAsync(userId)).ReturnsAsync(cart);
        }

        [Fact]
        public async Task CheckoutAsync_EmailNotConfirmed_ThrowsAndSavesNothing()
        {
            var userId = Guid.NewGuid();
            _users.Setup(u => u.GetContactAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserContact(userId, "Doaa", "doaa@test.com", false));

            await Assert.ThrowsAsync<EmailNotConfirmedException>(
                () => _sut.CheckoutAsync(userId, ValidCheckout()));

            _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CheckoutAsync_Success_QueuesConfirmationEmail()
        {
            var userId = Guid.NewGuid();
            SetupCartForEmailTests(userId);

            await _sut.CheckoutAsync(userId, ValidCheckout());

            _emails.Verify(e => e.Enqueue(It.Is<EmailMessage>(m =>
                m.To == "doaa@test.com" && m.Subject.Contains("ORD"))), Times.Once);
        }
        [Fact]
        public async Task CancelMyOrderAsync_QueuesCancelledEmail()
        {
            var userId = Guid.NewGuid();
            var product = NewProduct(id: 1, stock: 7);
            var order = NewOrder(userId, OrderStatus.Pending, productId: 1, quantity: 3);

            _orders.Setup(o => o.GetByIdWithItemsAsync(5)).ReturnsAsync(order);
            _products.Setup(p => p.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>()))
                     .ReturnsAsync(new List<Product> { product });

            await _sut.CancelMyOrderAsync(userId, 5);

            _emails.Verify(e => e.Enqueue(It.Is<EmailMessage>(m =>
                m.Subject.Contains("Cancelled", StringComparison.OrdinalIgnoreCase))), Times.Once);
        }

        [Fact]
        public async Task CheckoutAsync_EnqueueFails_StillSucceeds()
        {
            var userId = Guid.NewGuid();
            SetupCartForEmailTests(userId);
            _emails.Setup(e => e.Enqueue(It.IsAny<EmailMessage>())).Returns(false);

            var result = await _sut.CheckoutAsync(userId, ValidCheckout());

            Assert.NotNull(result);
        }
    }
}