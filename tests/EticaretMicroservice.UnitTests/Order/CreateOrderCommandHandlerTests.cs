using EticaretMicroservice.Services.Order.Application.Commands;
using EticaretMicroservice.Services.Order.Application.Dtos;
using EticaretMicroservice.Services.Order.Application.Handlers;
using EticaretMicroservice.Services.Order.Application.Interfaces;
using EticaretMicroservice.Services.Order.Domain.Entities;
using EticaretMicroservice.Services.Order.Domain.Enums;
using EticaretMicroservice.Shared.Events;
using EticaretMicroservice.Shared.Exceptions;
using FluentAssertions;
using MassTransit;
using Moq;
using Xunit;

namespace EticaretMicroservice.UnitTests.Order;

public class CreateOrderCommandHandlerTests
{
    private readonly Mock<IOrderRepository> _orderRepoMock;
    private readonly Mock<IPublishEndpoint> _publishEndpointMock;
    private readonly Mock<ICatalogRepository> _catalogRepoMock;
    private readonly Mock<ICouponRepository> _couponRepoMock;
    private readonly CreateOrderCommandHandler _handler;

    public CreateOrderCommandHandlerTests()
    {
        _orderRepoMock = new Mock<IOrderRepository>();
        _publishEndpointMock = new Mock<IPublishEndpoint>();
        _catalogRepoMock = new Mock<ICatalogRepository>();
        _couponRepoMock = new Mock<ICouponRepository>();

        // Handler kayıt adımlarını ExecuteInTransactionAsync içine alır. Mock'lanmış bir metot verilen
        // delegate'i kendiliğinden çalıştırmaz (default(int) = 0 döner); gerçek repository gibi davranması için
        // transaction içindeki iş çalıştırılıp sonucu döndürülür.
        _orderRepoMock
            .Setup(r => r.ExecuteInTransactionAsync(It.IsAny<Func<Task<int>>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<Task<int>> action, CancellationToken _) => action());

        _handler = new CreateOrderCommandHandler(
            _orderRepoMock.Object,
            _publishEndpointMock.Object,
            _catalogRepoMock.Object,
            _couponRepoMock.Object);
    }

    [Fact]
    public async Task Handle_WhenClientSendsManipulatedPrice_ShouldOverrideWithCatalogPriceAndPublishVerifiedEvent()
    {
        // Arrange
        var productId = "prod-test-101";
        var catalogProductName = "Kablosuz Mouse";
        var catalogPrice = 250m;
        var manipulatedClientPrice = 1m;
        var quantity = 2;
        var expectedOrderId = 42;
        Services.Order.Domain.Entities.Order? savedOrder = null;

        var command = new CreateOrderCommand
        {
            BuyerId = "buyer-123",
            Address = new AddressDto
            {
                ContactName = "Test Alıcı",
                City = "İstanbul",
                District = "Kadıköy",
                Street = "Moda",
                ZipCode = "34710",
                Line = "No:1 Daire:5"
            },
            OrderItems = new List<OrderItemDto>
            {
                new()
                {
                    ProductId = productId,
                    ProductName = "Sahte Ürün Adı",
                    Price = manipulatedClientPrice,
                    Quantity = quantity
                }
            }
        };

        var mockCatalogProduct = new CatalogProductDto(productId, catalogProductName, "Açıklama", catalogPrice);
        _catalogRepoMock
            .Setup(c => c.GetProductByIdAsync(productId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(mockCatalogProduct);

        // Veritabanının IDENTITY ataması taklit edilir
        _orderRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Services.Order.Domain.Entities.Order>()))
            .ReturnsAsync((Services.Order.Domain.Entities.Order order) =>
            {
                typeof(Services.Order.Domain.Entities.Order)
                    .GetProperty("Id")?
                    .SetValue(order, expectedOrderId);
                savedOrder = order;
                return order;
            });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().Be(expectedOrderId);

        // CorrelationId sunucuda üretilir: boş olmamalı ve siparişe yazılanla event'teki aynı olmalı (saga eşleştirmesi)
        savedOrder.Should().NotBeNull();
        savedOrder!.CorrelationId.Should().NotBe(Guid.Empty);

        // Siparişe istemcinin fiyatı (1 TL) değil katalog fiyatı (250 TL) yazılır
        _orderRepoMock.Verify(
            repo => repo.AddAsync(It.Is<Services.Order.Domain.Entities.Order>(o =>
                o.BuyerId == "buyer-123" &&
                o.OrderItems.Count == 1 &&
                o.OrderItems.Any(item =>
                    item.ProductId == productId &&
                    item.ProductName == catalogProductName &&
                    item.Price == catalogPrice &&
                    item.Quantity == quantity)
            )),
            Times.Once);

        // Outbox'a yazılan event de katalog adını/fiyatını ve siparişin CorrelationId değerini taşır
        _publishEndpointMock.Verify(
            p => p.Publish(It.Is<OrderCreatedEvent>(e =>
                e.CorrelationId == savedOrder!.CorrelationId &&
                e.OrderId == expectedOrderId &&
                e.BuyerId == "buyer-123" &&
                e.OrderItems.Count == 1 &&
                e.OrderItems.Any(i =>
                    i.ProductId == productId &&
                    i.ProductName == catalogProductName &&
                    i.Price == catalogPrice &&
                    i.Quantity == quantity)
            ), It.IsAny<CancellationToken>()),
            Times.Once);

        // Biri IDENTITY için, biri outbox için
        _orderRepoMock.Verify(
            repo => repo.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    public async Task Handle_WhenProductNotFoundInCatalog_ShouldThrowBusinessRuleExceptionAndNotSave()
    {
        // Arrange
        var nonExistingProductId = "invalid-prod-999";
        var command = new CreateOrderCommand
        {
            BuyerId = "buyer-123",
            Address = new AddressDto
            {
                ContactName = "Test Alıcı",
                City = "İstanbul",
                District = "Kadıköy",
                Street = "Moda",
                ZipCode = "34710",
                Line = "No:1"
            },
            OrderItems = new List<OrderItemDto>
            {
                new() { ProductId = nonExistingProductId, Quantity = 1 }
            }
        };

        _catalogRepoMock
            .Setup(c => c.GetProductByIdAsync(nonExistingProductId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogProductDto?)null);

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<BusinessRuleException>()
            .WithMessage($"*{nonExistingProductId}*");

        _orderRepoMock.Verify(
            repo => repo.AddAsync(It.IsAny<Services.Order.Domain.Entities.Order>()),
            Times.Never);

        _publishEndpointMock.Verify(
            p => p.Publish(It.IsAny<OrderCreatedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _orderRepoMock.Verify(
            repo => repo.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenCouponIsValid_ShouldDiscountItemsAndRedeemCoupon()
    {
        // Arrange: 2 × 100 TL = 200 TL, %10 kupon → 20 TL indirim, 180 TL ödenir
        var coupon = new Coupon("HOSGELDIN10", CouponType.Percent, 10m, DateTime.UtcNow.AddDays(1), 100);
        ArrangeCatalogProduct("prod-1", 100m);
        ArrangeCoupon(coupon);
        ArrangeCouponRedeem(true);
        ArrangeOrderSave();
        var command = CreateCommand(couponCode: " hosgeldin10 ", ("prod-1", 2));

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _couponRepoMock.Verify(c => c.TryRedeemAsync("HOSGELDIN10", It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        _publishEndpointMock.Verify(p => p.Publish(It.Is<OrderCreatedEvent>(e =>
            e.OrderItems.Single().DiscountAmount == 20m &&
            e.OrderItems.Single().Price == 100m &&
            e.OrderItems.Single().Quantity == 2), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenCouponCodeDoesNotExist_ShouldThrowBusinessRuleExceptionAndNotSave()
    {
        ArrangeCatalogProduct("prod-1", 100m);
        ArrangeCoupon(null);
        var command = CreateCommand(couponCode: "YOK", ("prod-1", 1));

        var act = async () => await _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleException>().WithMessage("*geçersiz*");
        _orderRepoMock.Verify(repo => repo.AddAsync(It.IsAny<Services.Order.Domain.Entities.Order>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenCouponExpired_ShouldThrowBusinessRuleExceptionAndNotSave()
    {
        var expired = new Coupon("ESKI", CouponType.Percent, 10m, DateTime.UtcNow.AddDays(-1), 100);
        ArrangeCatalogProduct("prod-1", 100m);
        ArrangeCoupon(expired);
        var command = CreateCommand(couponCode: "ESKI", ("prod-1", 1));

        var act = async () => await _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleException>();
        _orderRepoMock.Verify(repo => repo.AddAsync(It.IsAny<Services.Order.Domain.Entities.Order>()), Times.Never);
    }

    // Ön kontrol geçse bile atomik kullanım artışı başarısızsa (eş zamanlı son kullanım) sipariş kaydedilmez
    [Fact]
    public async Task Handle_WhenCouponRedeemFails_ShouldThrowBusinessRuleExceptionAndNotSave()
    {
        var coupon = new Coupon("HOSGELDIN10", CouponType.Percent, 10m, DateTime.UtcNow.AddDays(1), 1);
        ArrangeCatalogProduct("prod-1", 100m);
        ArrangeCoupon(coupon);
        ArrangeCouponRedeem(false);
        var command = CreateCommand(couponCode: "HOSGELDIN10", ("prod-1", 1));

        var act = async () => await _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleException>().WithMessage("*limit*");
        _orderRepoMock.Verify(repo => repo.AddAsync(It.IsAny<Services.Order.Domain.Entities.Order>()), Times.Never);
        _publishEndpointMock.Verify(p => p.Publish(It.IsAny<OrderCreatedEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // Sabit tutarlı kupon sepeti sıfırlıyorsa sipariş verilemez (ödeme tutarı 0 TL olamaz)
    [Fact]
    public async Task Handle_WhenCouponWouldZeroTheOrder_ShouldThrowBusinessRuleException()
    {
        var coupon = new Coupon("SEPET100", CouponType.FixedAmount, 100m, DateTime.UtcNow.AddDays(1), 100);
        ArrangeCatalogProduct("prod-1", 100m);
        ArrangeCoupon(coupon);
        var command = CreateCommand(couponCode: "SEPET100", ("prod-1", 1));

        var act = async () => await _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleException>().WithMessage("*sıfırlayacağı*");
        _orderRepoMock.Verify(repo => repo.AddAsync(It.IsAny<Services.Order.Domain.Entities.Order>()), Times.Never);
    }

    private void ArrangeCatalogProduct(string productId, decimal price) =>
        _catalogRepoMock
            .Setup(c => c.GetProductByIdAsync(productId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogProductDto(productId, "Ürün", "Açıklama", price));

    private void ArrangeCoupon(Coupon? coupon) =>
        _couponRepoMock
            .Setup(c => c.GetByCodeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(coupon);

    private void ArrangeOrderSave() =>
        _orderRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Services.Order.Domain.Entities.Order>()))
            .ReturnsAsync((Services.Order.Domain.Entities.Order order) => order);

    private void ArrangeCouponRedeem(bool success) =>
        _couponRepoMock
            .Setup(c => c.TryRedeemAsync(It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(success);

    private static CreateOrderCommand CreateCommand(string? couponCode = null, params (string ProductId, int Quantity)[] items) =>
        new()
        {
            BuyerId = "buyer-123",
            CouponCode = couponCode,
            Address = new AddressDto
            {
                ContactName = "Test Alıcı",
                City = "İstanbul",
                District = "Kadıköy",
                Street = "Moda",
                ZipCode = "34710",
                Line = "No:1"
            },
            OrderItems = items
                .Select(i => new OrderItemDto { ProductId = i.ProductId, Quantity = i.Quantity })
                .ToList()
        };
}