using EticaretMicroservice.Services.Order.Domain.Enums;
using EticaretMicroservice.Services.Order.Domain.ValueObjects;
using FluentAssertions;
using Xunit;
using OrderEntity = EticaretMicroservice.Services.Order.Domain.Entities.Order;

namespace EticaretMicroservice.UnitTests.Order;

public class OrderFulfillmentTests
{
    [Fact]
    public void TryAdvanceFulfillment_RecordsEachSequentialTransition()
    {
        var order = CreateOrder(OrderStatus.Tamamlandı);
        var at = DateTime.UtcNow;

        order.FulfillmentStatus.Should().Be(FulfillmentStatus.Baslamadi);
        order.TryAdvanceFulfillment(FulfillmentStatus.Hazirlaniyor, at).Should().BeTrue();
        order.FulfillmentStatus.Should().Be(FulfillmentStatus.Hazirlaniyor);
        order.TryAdvanceFulfillment(FulfillmentStatus.Kargoda, at.AddMinutes(1)).Should().BeTrue();
        order.FulfillmentStatus.Should().Be(FulfillmentStatus.Kargoda);
        order.TryAdvanceFulfillment(FulfillmentStatus.TeslimEdildi, at.AddMinutes(2)).Should().BeTrue();
        order.FulfillmentStatus.Should().Be(FulfillmentStatus.TeslimEdildi);

        order.History.Select(h => h.Type).Should().Equal(OrderHistoryType.SiparisAlindi,
            OrderHistoryType.Tamamlandi, OrderHistoryType.Hazirlaniyor, OrderHistoryType.KargoyaVerildi,
            OrderHistoryType.TeslimEdildi);
        order.History.Skip(2).Select(h => h.OccurredAt).Should().Equal(at, at.AddMinutes(1), at.AddMinutes(2));
    }

    [Theory]
    [InlineData(OrderStatus.Tamamlandı, FulfillmentStatus.Baslamadi, FulfillmentStatus.Kargoda)]
    [InlineData(OrderStatus.Tamamlandı, FulfillmentStatus.Hazirlaniyor, FulfillmentStatus.Hazirlaniyor)]
    [InlineData(OrderStatus.Tamamlandı, FulfillmentStatus.Kargoda, FulfillmentStatus.Hazirlaniyor)]
    [InlineData(OrderStatus.Beklemede, FulfillmentStatus.Baslamadi, FulfillmentStatus.Hazirlaniyor)]
    [InlineData(OrderStatus.IptalEdildi, FulfillmentStatus.Baslamadi, FulfillmentStatus.Hazirlaniyor)]
    [InlineData(OrderStatus.Tamamlandı, FulfillmentStatus.TeslimEdildi, (FulfillmentStatus)5)]
    public void TryAdvanceFulfillment_RejectsInvalidTransition(
        OrderStatus status, FulfillmentStatus current, FulfillmentStatus target)
    {
        var order = CreateOrder(status, current);
        var historyCount = order.History.Count;

        order.TryAdvanceFulfillment(target, DateTime.UtcNow).Should().BeFalse();

        order.FulfillmentStatus.Should().Be(current);
        order.History.Should().HaveCount(historyCount);
    }

    [Theory]
    [InlineData(OrderStatus.Beklemede, FulfillmentStatus.Baslamadi)]
    [InlineData(OrderStatus.Tamamlandı, FulfillmentStatus.Baslamadi)]
    [InlineData(OrderStatus.Tamamlandı, FulfillmentStatus.Hazirlaniyor)]
    public void TryCancelByCustomer_BeforeShipment_CancelsOrder(OrderStatus status, FulfillmentStatus fulfillment)
    {
        var order = CreateOrder(status, fulfillment);
        var at = DateTime.UtcNow;
        var historyCount = order.History.Count;

        order.TryCancelByCustomer(at).Should().BeTrue();

        order.OrderStatus.Should().Be(OrderStatus.IptalEdildi);
        order.History.Should().HaveCount(historyCount + 1);
        var entry = order.History.Last();
        entry.Type.Should().Be(OrderHistoryType.IptalEdildi);
        entry.OccurredAt.Should().Be(at);
    }

    [Theory]
    [InlineData(OrderStatus.Tamamlandı, FulfillmentStatus.Kargoda)]
    [InlineData(OrderStatus.Tamamlandı, FulfillmentStatus.TeslimEdildi)]
    [InlineData(OrderStatus.IptalEdildi, FulfillmentStatus.Baslamadi)]
    public void TryCancelByCustomer_AfterShipmentOrCancellation_RejectsCancellation(
        OrderStatus status, FulfillmentStatus fulfillment)
    {
        var order = CreateOrder(status, fulfillment);
        var historyCount = order.History.Count;

        order.TryCancelByCustomer(DateTime.UtcNow).Should().BeFalse();

        order.OrderStatus.Should().Be(status);
        order.History.Should().HaveCount(historyCount);
    }

    private static OrderEntity CreateOrder(OrderStatus status, FulfillmentStatus fulfillment = FulfillmentStatus.Baslamadi)
    {
        var order = new OrderEntity("buyer-123", new Address("Test Alıcı", "", "İstanbul", "Kadıköy",
            "Moda Cad.", "34710", "No:1"), Guid.NewGuid());
        var at = DateTime.UtcNow;

        if (status == OrderStatus.Tamamlandı)
            order.TrySetStatusToCompleted(at).Should().BeTrue();
        if (status == OrderStatus.IptalEdildi)
            order.TrySetStatusToCanceled(at).Should().BeTrue();

        for (var next = FulfillmentStatus.Hazirlaniyor; next <= fulfillment; next++)
            order.TryAdvanceFulfillment(next, at).Should().BeTrue();

        return order;
    }
}
