using System.Net;
using System.Net.Http.Json;
using EticaretMicroservice.IntegrationTests.Infrastructure;
using EticaretMicroservice.Services.Order.Application.Interfaces;
using EticaretMicroservice.Services.Order.Domain.Enums;
using EticaretMicroservice.Services.Order.Infrastructure.Persistence;
using EticaretMicroservice.Shared.Commands;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EticaretMicroservice.IntegrationTests;

[Collection(OrderApiCollection.Name)]
public class OrderFulfillmentAndCancellationTests
{
    private readonly OrderApiFactory _factory;
    private readonly OrderSagaTestDriver _driver;

    public OrderFulfillmentAndCancellationTests(OrderApiFactory factory)
    {
        _factory = factory;
        _driver = new OrderSagaTestDriver(factory);
    }

    [Fact]
    public async Task CancelWhileAwaitingStock_ReleasesStockWithoutRefund()
    {
        var order = await CreateAwaitingStockOrderAsync();

        (await CancelAsync(order)).Should().Be(HttpStatusCode.NoContent);

        await AssertCanceledAsync(order);
        await WaitForStockReleaseAsync(order);
        await OrderSagaTestDriver.SettleAsync();
        RefundCount(order).Should().Be(0);
    }

    [Fact]
    public async Task CancelWhileAwaitingPayment_RefundsLatePaymentAndRecordsRefund()
    {
        var order = await CreateAwaitingPaymentOrderAsync();

        (await CancelAsync(order)).Should().Be(HttpStatusCode.NoContent);
        await AssertCanceledAsync(order);
        await WaitForStockReleaseAsync(order);
        await OrderSagaTestDriver.SettleAsync();
        RefundCount(order).Should().Be(0);

        await _driver.PaymentCompletedAsync(order);
        await WaitForRefundAsync(order);

        var refundedAt = new DateTime(2026, 11, 29, 10, 0, 0, DateTimeKind.Utc);
        await _driver.PaymentRefundedAsync(order, refundedAt);
        await _driver.WaitForPaymentStatusAsync(order, PaymentStatus.IadeEdildi);
        (await _driver.GetPaymentAsync(order.OrderId)).RefundedAt.Should().Be(refundedAt);
        await AssertCanceledAsync(order);
    }

    [Fact]
    public async Task CancelCompletedOrder_ReleasesStockRefundsPaymentAndNotifiesCustomer()
    {
        var order = await CreateCompletedOrderAsync();

        (await CancelAsync(order)).Should().Be(HttpStatusCode.NoContent);

        await AssertCanceledAsync(order);
        await WaitForStockReleaseAsync(order);
        await WaitForRefundAsync(order);
        await WaitForNotificationAsync(order, "Canceled", OrderStatus.IptalEdildi);
    }

    [Fact]
    public async Task CancelPreparingOrder_ReturnsNoContent()
    {
        var order = await CreateCompletedOrderAsync();
        (await AdvanceAsync(order.OrderId, nameof(FulfillmentStatus.Hazirlaniyor))).Should().Be(HttpStatusCode.NoContent);

        (await CancelAsync(order)).Should().Be(HttpStatusCode.NoContent);

        await AssertCanceledAsync(order);
    }

    [Fact]
    public async Task CancelShippedOrder_RejectsWithoutReleasingStockOrRefunding()
    {
        var order = await CreateCompletedOrderAsync();
        (await AdvanceAsync(order.OrderId, nameof(FulfillmentStatus.Hazirlaniyor))).Should().Be(HttpStatusCode.NoContent);
        (await AdvanceAsync(order.OrderId, nameof(FulfillmentStatus.Kargoda))).Should().Be(HttpStatusCode.NoContent);

        (await CancelAsync(order)).Should().Be(HttpStatusCode.UnprocessableEntity);

        await OrderSagaTestDriver.SettleAsync();
        (await _driver.GetSagaAsync(order.CorrelationId))!.CurrentState.Should().Be("Completed");
        (await _driver.GetStatusAsync(order.OrderId)).Should().Be(OrderStatus.Tamamlandı);
        (await ReadFulfillmentAsync(order.OrderId)).Should().Be(FulfillmentStatus.Kargoda);
        StockReleaseCount(order).Should().Be(0);
        RefundCount(order).Should().Be(0);
    }

    [Fact]
    public async Task CancelTwice_RejectsSecondRequest()
    {
        var order = await CreateAwaitingStockOrderAsync();
        (await CancelAsync(order)).Should().Be(HttpStatusCode.NoContent);

        (await CancelAsync(order)).Should().Be(HttpStatusCode.UnprocessableEntity);

        await AssertCanceledAsync(order);
    }

    [Fact]
    public async Task CancelAnotherBuyersOrder_ReturnsNotFoundAndKeepsState()
    {
        var order = await CreateAwaitingStockOrderAsync();

        (await CancelAsync(order, "another-buyer")).Should().Be(HttpStatusCode.NotFound);

        (await _driver.GetSagaAsync(order.CorrelationId))!.CurrentState.Should().Be("AwaitingStock");
        (await _driver.GetStatusAsync(order.OrderId)).Should().Be(OrderStatus.Beklemede);
    }

    [Fact]
    public async Task CancelOrderWithoutSaga_ReturnsUnprocessableEntity()
    {
        var order = await _driver.CreateOrderWithoutSagaAsync();

        (await CancelAsync(order)).Should().Be(HttpStatusCode.UnprocessableEntity);

        (await _driver.GetSagaAsync(order.CorrelationId)).Should().BeNull();
        (await _driver.GetStatusAsync(order.OrderId)).Should().Be(OrderStatus.Beklemede);
    }

    [Fact]
    public async Task AdvanceFulfillment_UpdatesEachStepAndNotifiesCustomer()
    {
        var order = await CreateCompletedOrderAsync();
        var steps = new[]
        {
            (FulfillmentStatus.Hazirlaniyor, "Preparing"),
            (FulfillmentStatus.Kargoda, "Shipped"),
            (FulfillmentStatus.TeslimEdildi, "Delivered")
        };

        foreach (var (status, notification) in steps)
        {
            (await AdvanceAsync(order.OrderId, status.ToString())).Should().Be(HttpStatusCode.NoContent);
            (await ReadFulfillmentAsync(order.OrderId)).Should().Be(status);
            await WaitForNotificationAsync(order, notification, OrderStatus.Tamamlandı);
        }
    }

    [Fact]
    public async Task AdvanceFulfillment_SkippedStep_ReturnsUnprocessableEntity()
    {
        var order = await CreateCompletedOrderAsync();

        (await AdvanceAsync(order.OrderId, nameof(FulfillmentStatus.Kargoda))).Should().Be(HttpStatusCode.UnprocessableEntity);

        (await ReadFulfillmentAsync(order.OrderId)).Should().Be(FulfillmentStatus.Baslamadi);
    }

    [Theory]
    [InlineData("3")]
    [InlineData("abc")]
    public async Task AdvanceFulfillment_InvalidStatus_ReturnsBadRequest(string status)
    {
        var order = await CreateCompletedOrderAsync();
        (await AdvanceAsync(order.OrderId, nameof(FulfillmentStatus.Hazirlaniyor))).Should().Be(HttpStatusCode.NoContent);

        (await AdvanceAsync(order.OrderId, status)).Should().Be(HttpStatusCode.BadRequest);

        (await ReadFulfillmentAsync(order.OrderId)).Should().Be(FulfillmentStatus.Hazirlaniyor);
    }

    [Fact]
    public async Task AdvanceFulfillment_AsCustomer_ReturnsForbidden()
    {
        var order = await CreateCompletedOrderAsync();

        var status = await AdvanceAsync(order.OrderId, nameof(FulfillmentStatus.Hazirlaniyor), order.BuyerId, "User");

        status.Should().Be(HttpStatusCode.Forbidden);
        (await ReadFulfillmentAsync(order.OrderId)).Should().Be(FulfillmentStatus.Baslamadi);
    }

    [Fact]
    public async Task AdvanceFulfillment_MissingOrder_ReturnsNotFound()
    {
        var status = await AdvanceAsync(int.MaxValue, nameof(FulfillmentStatus.Hazirlaniyor));

        status.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SaveFulfillment_AfterConcurrentCancellation_ReturnsFalse()
    {
        var order = await CreateCompletedOrderAsync();
        using var fulfillmentScope = _factory.Services.CreateScope();
        var fulfillmentRepository = fulfillmentScope.ServiceProvider.GetRequiredService<IOrderRepository>();
        var staleOrder = await fulfillmentRepository.GetByIdAsync(order.OrderId);

        using (var cancellationScope = _factory.Services.CreateScope())
        {
            var cancellationRepository = cancellationScope.ServiceProvider.GetRequiredService<IOrderRepository>();
            var currentOrder = await cancellationRepository.GetByIdAsync(order.OrderId);
            currentOrder.TryCancelByCustomer(DateTime.UtcNow).Should().BeTrue();
            (await cancellationRepository.TrySaveChangesAsync()).Should().BeTrue();
        }

        staleOrder.TryAdvanceFulfillment(FulfillmentStatus.Hazirlaniyor, DateTime.UtcNow).Should().BeTrue();
        (await fulfillmentRepository.TrySaveChangesAsync()).Should().BeFalse();

        (await _driver.GetStatusAsync(order.OrderId)).Should().Be(OrderStatus.IptalEdildi);
        (await ReadFulfillmentAsync(order.OrderId)).Should().Be(FulfillmentStatus.Baslamadi);
        (await _driver.GetHistoryAsync(order.OrderId)).Should().NotContain(entry => entry.Type == OrderHistoryType.Hazirlaniyor);
    }

    private async Task<CreatedOrder> CreateAwaitingStockOrderAsync()
    {
        var order = await _driver.CreateOrderAsync();
        await _driver.WaitForSagaStateAsync(order, "AwaitingStock");
        return order;
    }

    private async Task<CreatedOrder> CreateAwaitingPaymentOrderAsync()
    {
        var order = await CreateAwaitingStockOrderAsync();
        await _driver.StockReservedAsync(order);
        await _driver.WaitForSagaStateAsync(order, "AwaitingPayment");
        return order;
    }

    private async Task<CreatedOrder> CreateCompletedOrderAsync()
    {
        var order = await CreateAwaitingPaymentOrderAsync();
        await _driver.PaymentCompletedAsync(order);
        await _driver.WaitForSagaStateAsync(order, "Completed");
        await _driver.WaitForStatusAsync(order, OrderStatus.Tamamlandı);
        return order;
    }

    private async Task AssertCanceledAsync(CreatedOrder order)
    {
        (await _driver.GetSagaAsync(order.CorrelationId))!.CurrentState.Should().Be("Canceled");
        (await _driver.GetStatusAsync(order.OrderId)).Should().Be(OrderStatus.IptalEdildi);
    }

    private Task<HttpStatusCode> CancelAsync(CreatedOrder order, string? buyerId = null) =>
        PostAsync($"/api/orders/user/{order.OrderId}/cancel", buyerId ?? order.BuyerId, "User");

    private Task<HttpStatusCode> AdvanceAsync(int orderId, string status, string userId = "test-admin", string role = "Admin") =>
        PostAsync($"/api/orders/{orderId}/fulfillment", userId, role, JsonContent.Create(new { status }));

    private async Task<HttpStatusCode> PostAsync(string path, string userId, string role, HttpContent? content = null)
    {
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = content };
        request.Headers.Add(TestAuthHandler.UserIdHeader, userId);
        request.Headers.Add(TestAuthHandler.RoleHeader, role);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }

    private async Task<FulfillmentStatus> ReadFulfillmentAsync(int orderId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        return await db.Orders.AsNoTracking().Where(o => o.Id == orderId).Select(o => o.FulfillmentStatus).SingleAsync();
    }

    private int StockReleaseCount(CreatedOrder order) =>
        _driver.ReceivedDownstreamCount<ReleaseStockCommand>(m => m.OrderId == order.OrderId && m.CorrelationId == order.CorrelationId);

    private int RefundCount(CreatedOrder order) =>
        _driver.ReceivedDownstreamCount<RefundPaymentCommand>(m => m.OrderId == order.OrderId && m.CorrelationId == order.CorrelationId);

    private Task WaitForStockReleaseAsync(CreatedOrder order) =>
        OrderSagaTestDriver.WaitUntilAsync(() => Task.FromResult(StockReleaseCount(order) > 0),
            $"OrderId {order.OrderId} için ReleaseStockCommand");

    private Task WaitForRefundAsync(CreatedOrder order) =>
        OrderSagaTestDriver.WaitUntilAsync(() => Task.FromResult(RefundCount(order) > 0),
            $"OrderId {order.OrderId} için RefundPaymentCommand");

    private Task WaitForNotificationAsync(CreatedOrder order, string status, OrderStatus committedStatus)
    {
        var notifier = _factory.Services.GetRequiredService<RecordingOrderNotifier>();
        return OrderSagaTestDriver.WaitUntilAsync(
            () => Task.FromResult(notifier.StateNotifications.Contains(
                new OrderNotification(order.OrderId, order.BuyerId, status, committedStatus))),
            $"OrderId {order.OrderId} için {status} bildirimi");
    }
}
