using EticaretMicroservice.Shared.Events;
using EticaretMicroservice.Stock.Api.Controllers;
using EticaretMicroservice.Stock.Api.Data;
using EticaretMicroservice.Stock.IntegrationTests.Infrastructure;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;

namespace EticaretMicroservice.Stock.IntegrationTests;

// Müsait stok her değiştiğinde Catalog'un okuma kopyası için StockChangedEvent yayınlanır
[Collection(StockDatabaseCollection.Name)]
public class StockChangedEventTests
{
    private readonly StockDatabaseFixture _db;

    public StockChangedEventTests(StockDatabaseFixture db) => _db = db;

    [Fact]
    public async Task ReserveThenRelease_PublishesFinalAvailableStockWithIncreasingVersion()
    {
        var productId = await _db.SeedProductAsync(availableStock: 10);
        var order = StockIdempotencyTests.CreateOrderCreatedEvent(NewOrderId(), (productId, 3));
        await using var host = await StockTestHost.StartAsync(_db.ConnectionString);

        await host.PublishAsync(order);
        await WaitForEventCountAsync(host, productId, 1);

        await host.PublishAsync(new PaymentFailedEvent
        {
            CorrelationId = order.CorrelationId,
            OrderId = order.OrderId,
            BuyerId = order.BuyerId,
            OrderItems = order.OrderItems
        });
        await WaitForEventCountAsync(host, productId, 2);

        var events = ReceivedEvents(host, productId).OrderBy(e => e.Version).ToList();
        events.Select(e => e.AvailableStock).Should().Equal(7, 10);
        events[1].Version.Should().BeGreaterThan(events[0].Version);
    }

    // Kesinleştirme müsait stoğu değiştirmez (rezerve havuzundan düşer); Catalog'a haber vermeye gerek yok
    [Fact]
    public async Task PaymentCompleted_DoesNotPublishStockChanged()
    {
        var productId = await _db.SeedProductAsync(availableStock: 10);
        var order = StockIdempotencyTests.CreateOrderCreatedEvent(NewOrderId(), (productId, 3));
        await using var host = await StockTestHost.StartAsync(_db.ConnectionString);

        await host.PublishAsync(order);
        await WaitForEventCountAsync(host, productId, 1);

        await host.PublishAsync(new PaymentCompletedEvent
        {
            CorrelationId = order.CorrelationId,
            OrderId = order.OrderId,
            BuyerId = order.BuyerId,
            OrderItems = order.OrderItems
        });
        await StockTestHost.WaitUntilAsync(
            async () => (await _db.GetStockAsync(productId)).ReservedStock == 0, "rezervasyon kesinleşmeli");
        await StockTestHost.SettleAsync();

        ReceivedEvents(host, productId).Should().HaveCount(1);
    }

    // Çok kalemli siparişte ikinci kalem yetmezse ilk kalemin geçici düşüşü geri alınır; net değişiklik olmadığı için olay çıkmaz
    [Fact]
    public async Task InsufficientStock_RolledBackReservation_PublishesNothing()
    {
        var plenty = await _db.SeedProductAsync(availableStock: 10);
        var scarce = await _db.SeedProductAsync(availableStock: 1);
        var order = StockIdempotencyTests.CreateOrderCreatedEvent(NewOrderId(), (plenty, 2), (scarce, 5));
        await using var host = await StockTestHost.StartAsync(_db.ConnectionString);

        await host.PublishAsync(order);
        await StockTestHost.WaitUntilAsync(
            () => Task.FromResult(host.ReceivedDownstreamCount<StockFailedEvent>(e => e.OrderId == order.OrderId) == 1),
            "StockFailedEvent yayınlanmalı");
        await StockTestHost.SettleAsync();

        ReceivedEvents(host, plenty).Should().BeEmpty();
        ReceivedEvents(host, scarce).Should().BeEmpty();
        (await _db.GetStockAsync(plenty)).AvailableStock.Should().Be(10);
    }

    [Fact]
    public async Task AdminUpdateAndRepublish_PublishStockChanged()
    {
        var productId = await _db.SeedProductAsync(availableStock: 10);
        await using var host = await StockTestHost.StartAsync(_db.ConnectionString);

        using (var scope = host.CreateScope())
        {
            var controller = new StocksController(
                scope.ServiceProvider.GetRequiredService<StockDbContext>(),
                scope.ServiceProvider.GetRequiredService<IPublishEndpoint>());
            await controller.UpdateStock(productId, new UpdateStockDto(42));
        }
        await WaitForEventCountAsync(host, productId, 1);

        using (var scope = host.CreateScope())
        {
            var controller = new StocksController(
                scope.ServiceProvider.GetRequiredService<StockDbContext>(),
                scope.ServiceProvider.GetRequiredService<IPublishEndpoint>());
            await controller.Republish();
        }
        await WaitForEventCountAsync(host, productId, 2);

        var events = ReceivedEvents(host, productId);
        events.Should().OnlyContain(e => e.AvailableStock == 42);
        events.Select(e => e.Version).Distinct().Should().ContainSingle("republish aynı sürümü tekrar yayınlar, Catalog onu yok sayar");
    }

    private static List<StockChangedEvent> ReceivedEvents(StockTestHost host, string productId) =>
        host.Harness.Consumed.Select<StockChangedEvent>()
            .Select(m => m.Context.Message)
            .Where(e => e.ProductId == productId)
            .ToList();

    private static Task WaitForEventCountAsync(StockTestHost host, string productId, int count) =>
        StockTestHost.WaitUntilAsync(
            () => Task.FromResult(ReceivedEvents(host, productId).Count >= count),
            $"{productId} için {count} StockChangedEvent ulaşmalı");

    private static int NewOrderId() => Random.Shared.Next(1_000_000, int.MaxValue);
}
