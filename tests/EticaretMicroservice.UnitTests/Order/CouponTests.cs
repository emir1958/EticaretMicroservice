using EticaretMicroservice.Services.Order.Domain.Entities;
using EticaretMicroservice.Services.Order.Domain.Enums;
using EticaretMicroservice.Services.Order.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace EticaretMicroservice.UnitTests.Order;

public class CouponTests
{
    private static readonly DateTime FutureDate = DateTime.UtcNow.AddDays(30);

    private static Address CreateSampleAddress() =>
        new("Test Alıcı", "", "İstanbul", "Kadıköy", "Moda Cad.", "34710", "No:1 Daire:5");

    [Fact]
    public void CalculateDiscount_WhenPercent_ShouldRoundToKurus()
    {
        // 99,99 × %10 = 9,999 → 10,00 (yarım kuruş yukarı yuvarlanır)
        var coupon = new Coupon("YUZDE10", CouponType.Percent, 10m, FutureDate, 100);

        coupon.CalculateDiscount(99.99m).Should().Be(10.00m);
    }

    [Fact]
    public void CalculateDiscount_WhenFixedAmountExceedsSubtotal_ShouldBeCappedAtSubtotal()
    {
        var coupon = new Coupon("SEPET100", CouponType.FixedAmount, 100m, FutureDate, 100);

        coupon.CalculateDiscount(60m).Should().Be(60m);
    }

    [Fact]
    public void IsUsable_WhenExpiredOrLimitReached_ShouldBeFalse()
    {
        var expired = new Coupon("ESKI", CouponType.Percent, 10m, DateTime.UtcNow.AddDays(-1), 100);
        var exhausted = new Coupon("BITTI", CouponType.Percent, 10m, FutureDate, 0);

        expired.IsUsable(DateTime.UtcNow).Should().BeFalse();
        exhausted.IsUsable(DateTime.UtcNow).Should().BeFalse();
    }

    // İndirim kalemlere oransal dağılır; toplam tam olarak (sepet - indirim) olmalıdır
    [Fact]
    public void ApplyCoupon_ShouldDistributeDiscountProportionallyAndMatchTotal()
    {
        var order = new Services.Order.Domain.Entities.Order("buyer-123", CreateSampleAddress(), Guid.NewGuid());
        order.AddOrderItem("a", "A", 100m, 1);
        order.AddOrderItem("b", "B", 50m, 1);

        order.ApplyCoupon("YUZDE10", 15m);

        order.CouponCode.Should().Be("YUZDE10");
        order.OrderItems.Single(i => i.ProductId == "a").DiscountAmount.Should().Be(10m);
        order.OrderItems.Single(i => i.ProductId == "b").DiscountAmount.Should().Be(5m);
        order.GetTotalPrice.Should().Be(135m);
    }

    // 3 × 33,33 = 99,99; üç pay yuvarlanınca 3,33 + 3,33 + 3,34 = 10,00 eder: fark son kaleme yazılır
    [Fact]
    public void ApplyCoupon_WhenRoundingLeavesRemainder_ShouldAssignItToLastItem()
    {
        var order = new Services.Order.Domain.Entities.Order("buyer-123", CreateSampleAddress(), Guid.NewGuid());
        order.AddOrderItem("a", "A", 33.33m, 1);
        order.AddOrderItem("b", "B", 33.33m, 1);
        order.AddOrderItem("c", "C", 33.33m, 1);

        order.ApplyCoupon("SABIT10", 10m);

        order.OrderItems.Sum(i => i.DiscountAmount).Should().Be(10m);
        order.OrderItems.Last().DiscountAmount.Should().Be(3.34m);
        order.GetTotalPrice.Should().Be(89.99m);
    }

    [Fact]
    public void ApplyCoupon_WhenDiscountNotBelowSubtotal_ShouldThrow()
    {
        var order = new Services.Order.Domain.Entities.Order("buyer-123", CreateSampleAddress(), Guid.NewGuid());
        order.AddOrderItem("a", "A", 100m, 1);

        var act = () => order.ApplyCoupon("TAM", 100m);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
