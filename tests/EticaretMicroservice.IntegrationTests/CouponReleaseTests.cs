using EticaretMicroservice.IntegrationTests.Infrastructure;
using EticaretMicroservice.Services.Order.Domain.Entities;
using EticaretMicroservice.Services.Order.Domain.Enums;
using EticaretMicroservice.Services.Order.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EticaretMicroservice.IntegrationTests;

// İptal edilen sipariş kupon hakkını geri verir; her test kendi kuponunu kullanır (test veritabanı paylaşılır)
[Collection(OrderApiCollection.Name)]
public class CouponReleaseTests
{
    private readonly OrderApiFactory _factory;
    private readonly OrderSagaTestDriver _driver;

    public CouponReleaseTests(OrderApiFactory factory)
    {
        _factory = factory;
        _driver = new OrderSagaTestDriver(factory);
    }

    [Fact]
    public async Task StockFailed_ReleasesCoupon()
    {
        var code = await SeedCouponAsync();
        var order = await _driver.CreateOrderAsync(couponCode: code);
        (await UsedCountAsync(code)).Should().Be(1);

        await _driver.StockFailedAsync(order);
        await _driver.WaitForStatusAsync(order, OrderStatus.IptalEdildi);

        (await UsedCountAsync(code)).Should().Be(0);
    }

    // Kopya event ikinci kez geri vermemeli: diğer siparişin hakkı sayılmaya devam eder
    [Fact]
    public async Task PaymentFailedDeliveredTwice_ReleasesCouponOnce()
    {
        var code = await SeedCouponAsync();
        var canceled = await _driver.CreateOrderAsync(couponCode: code);
        await _driver.CreateOrderAsync(couponCode: code);

        await _driver.PaymentFailedAsync(canceled);
        await _driver.WaitForStatusAsync(canceled, OrderStatus.IptalEdildi);
        await _driver.PaymentFailedAsync(canceled);
        await OrderSagaTestDriver.SettleAsync();

        (await UsedCountAsync(code)).Should().Be(1);
    }

    [Fact]
    public async Task CustomerCancelsCompletedOrder_ReleasesCoupon()
    {
        var code = await SeedCouponAsync();
        var order = await _driver.CreateOrderAsync(couponCode: code);
        await _driver.StockReservedAsync(order);
        await _driver.PaymentCompletedAsync(order);
        await _driver.WaitForStatusAsync(order, OrderStatus.Tamamlandı);
        (await UsedCountAsync(code)).Should().Be(1);

        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/orders/user/{order.OrderId}/cancel");
        request.Headers.Add(TestAuthHandler.UserIdHeader, order.BuyerId);
        (await client.SendAsync(request)).EnsureSuccessStatusCode();

        (await UsedCountAsync(code)).Should().Be(0);
    }

    private async Task<string> SeedCouponAsync()
    {
        var code = $"TEST{Guid.NewGuid():N}"[..20].ToUpperInvariant();
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        dbContext.Coupons.Add(new Coupon(code, CouponType.Percent, 10m, DateTime.UtcNow.AddDays(1), usageLimit: 5));
        await dbContext.SaveChangesAsync();
        return code;
    }

    private async Task<int> UsedCountAsync(string code)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        return await dbContext.Coupons.AsNoTracking().Where(c => c.Code == code).Select(c => c.UsedCount).SingleAsync();
    }
}
