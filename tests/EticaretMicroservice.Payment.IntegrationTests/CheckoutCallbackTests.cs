using EticaretMicroservice.Payment.Api.Controllers;
using EticaretMicroservice.Payment.Api.Data;
using EticaretMicroservice.Payment.Api.Models;
using EticaretMicroservice.Payment.Api.Services;
using EticaretMicroservice.Payment.IntegrationTests.Infrastructure;
using EticaretMicroservice.Shared.Events;
using FluentAssertions;
using MassTransit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace EticaretMicroservice.Payment.IntegrationTests;

// Ödeme sayfasından dönen callback: sonucun sağlayıcıdan doğrulanması, token kontrolü ve tek seferlik işlenmesi
[Collection(PaymentDatabaseCollection.Name)]
public class CheckoutCallbackTests
{
    private const string FrontendUrl = "http://frontend.test";

    private readonly PaymentDatabaseFixture _db;
    private readonly Mock<IPaymentService> _gateway = new();
    private readonly Mock<IPublishEndpoint> _publisher = new();

    public CheckoutCallbackTests(PaymentDatabaseFixture db)
    {
        _db = db;
    }

    [Fact]
    public async Task Callback_WhenProviderConfirmsPayment_MarksSuccessAndPublishesCompleted()
    {
        ProviderReturns(new CheckoutResult(CheckoutStatus.Paid, string.Empty));
        var payment = await _db.SeedPaymentAsync(PaymentStatus.Pending);

        var result = await CallbackAsync(payment.OrderId, payment.PaymentToken);

        (await _db.GetStatusAsync(payment.OrderId)).Should().Be(PaymentStatus.Success);
        _publisher.Verify(p => p.Publish(It.Is<PaymentCompletedEvent>(e => e.OrderId == payment.OrderId),
            It.IsAny<CancellationToken>()), Times.Once);
        result.Url.Should().Be($"{FrontendUrl}/orders/{payment.OrderId}");
    }

    [Fact]
    public async Task Callback_WhenProviderRejectsPayment_MarksFailedAndPublishesFailed()
    {
        ProviderReturns(new CheckoutResult(CheckoutStatus.NotPaid, "Kart reddedildi"));
        var payment = await _db.SeedPaymentAsync(PaymentStatus.Pending);

        await CallbackAsync(payment.OrderId, payment.PaymentToken);

        (await _db.GetStatusAsync(payment.OrderId)).Should().Be(PaymentStatus.Failed);
        _publisher.Verify(p => p.Publish(It.Is<PaymentFailedEvent>(e => e.OrderId == payment.OrderId && e.Message == "Kart reddedildi"),
            It.IsAny<CancellationToken>()), Times.Once);
        _publisher.Verify(p => p.Publish(It.IsAny<PaymentCompletedEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // Sayfa yenileme ya da çift tıklama: sonuçlanmış ödeme yeniden işlenmez
    [Fact]
    public async Task Callback_ForAlreadyCompletedPayment_ChangesNothing()
    {
        ProviderReturns(new CheckoutResult(CheckoutStatus.Paid, string.Empty));
        var payment = await _db.SeedPaymentAsync(PaymentStatus.Success);

        await CallbackAsync(payment.OrderId, payment.PaymentToken);

        (await _db.GetStatusAsync(payment.OrderId)).Should().Be(PaymentStatus.Success);
        _publisher.VerifyNoOtherCalls();
    }

    // Token başka bir siparişe aitse (ya da uydurulmuşsa) sağlayıcı onaylasa bile ödeme işlenmez
    [Fact]
    public async Task Callback_WithTokenOfAnotherOrder_ChangesNothing()
    {
        ProviderReturns(new CheckoutResult(CheckoutStatus.Paid, string.Empty));
        var payment = await _db.SeedPaymentAsync(PaymentStatus.Pending);

        await CallbackAsync(payment.OrderId, "baska-siparisin-tokeni");

        (await _db.GetStatusAsync(payment.OrderId)).Should().Be(PaymentStatus.Pending);
        _publisher.VerifyNoOtherCalls();
    }

    // Sağlayıcı o an hata verirse ödeme yapılmış olabilir: başarısız sayılmaz, reconciler sonra tekrar sorar
    [Fact]
    public async Task Callback_WhenProviderResultIsUnknown_KeepsPaymentPending()
    {
        ProviderReturns(new CheckoutResult(CheckoutStatus.Unknown, "Sistem hatası"));
        var payment = await _db.SeedPaymentAsync(PaymentStatus.Pending);

        await CallbackAsync(payment.OrderId, payment.PaymentToken);

        (await _db.GetStatusAsync(payment.OrderId)).Should().Be(PaymentStatus.Pending);
        _publisher.VerifyNoOtherCalls();
    }

    // İki callback aynı anda gelirse UPDLOCK ikincisini bekletir; ikincisi ödemeyi sonuçlanmış görür ve event tek kez yayınlanır
    [Fact]
    public async Task Callback_WhenTwoArriveConcurrently_PublishesCompletedOnce()
    {
        var payment = await _db.SeedPaymentAsync(PaymentStatus.Pending);

        // İki istek de sağlayıcı sorgusunu bitirip kilide aynı anda yürüsün diye ikisi de gelene kadar bekletilir
        var bothQueried = new CountdownEvent(2);
        _gateway.Setup(g => g.RetrieveCheckoutAsync(It.IsAny<string>()))
            .Returns(async () =>
            {
                bothQueried.Signal();
                await Task.Run(() => bothQueried.Wait(TimeSpan.FromSeconds(10)));
                return new CheckoutResult(CheckoutStatus.Paid, string.Empty);
            });

        await Task.WhenAll(
            CallbackAsync(payment.OrderId, payment.PaymentToken),
            CallbackAsync(payment.OrderId, payment.PaymentToken));

        (await _db.GetStatusAsync(payment.OrderId)).Should().Be(PaymentStatus.Success);
        _publisher.Verify(p => p.Publish(It.IsAny<PaymentCompletedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private void ProviderReturns(CheckoutResult result) =>
        _gateway.Setup(g => g.RetrieveCheckoutAsync(It.IsAny<string>())).ReturnsAsync(result);

    // Her çağrı kendi DbContext'iyle çalışır, gerçek uygulamadaki ayrı HTTP istekleri gibi
    private async Task<RedirectResult> CallbackAsync(int orderId, string token)
    {
        await using PaymentDbContext dbContext = _db.CreateDbContext();
        var controller = new PaymentsController(
            _gateway.Object,
            new CheckoutCompletionService(dbContext, _publisher.Object, NullLogger<CheckoutCompletionService>.Instance),
            Options.Create(new PaymentOptions { FrontendUrl = FrontendUrl }));

        var result = await controller.Callback(orderId, token, CancellationToken.None);

        return result.Should().BeOfType<RedirectResult>().Subject;
    }
}
