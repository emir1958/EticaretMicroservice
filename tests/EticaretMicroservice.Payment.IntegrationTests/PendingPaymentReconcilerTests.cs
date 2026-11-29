using EticaretMicroservice.Payment.Api.Data;
using EticaretMicroservice.Payment.Api.Models;
using EticaretMicroservice.Payment.Api.Services;
using EticaretMicroservice.Payment.IntegrationTests.Infrastructure;
using EticaretMicroservice.Shared.Events;
using FluentAssertions;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace EticaretMicroservice.Payment.IntegrationTests;

// Callback gelmediğinde (kullanıcı ödeyip tarayıcıyı kapattı) bekleyen ödemenin sağlayıcıdan sorulup sonuçlandırılması
[Collection(PaymentDatabaseCollection.Name)]
public class PendingPaymentReconcilerTests
{
    private readonly PaymentDatabaseFixture _db;
    private readonly Mock<IPaymentService> _gateway = new();
    private readonly Mock<IPublishEndpoint> _publisher = new();
    private readonly PaymentOptions _options = new();

    public PendingPaymentReconcilerTests(PaymentDatabaseFixture db)
    {
        _db = db;

        // Diğer testlerden kalan bekleyen ödemeler bu testlerin sonucunu etkilemesin
        _gateway.Setup(g => g.RetrieveCheckoutAsync(It.IsAny<string>()))
            .ReturnsAsync(new CheckoutResult(CheckoutStatus.Unknown, "Bu testin ödemesi değil"));
    }

    [Fact]
    public async Task Reconcile_WhenPaidButCallbackNeverArrived_CompletesPayment()
    {
        var payment = await SeedPendingAsync(age: TimeSpan.FromMinutes(5));
        ProviderReturns(payment, CheckoutStatus.Paid);

        await ReconcileAsync();

        (await _db.GetStatusAsync(payment.OrderId)).Should().Be(PaymentStatus.Success);
        _publisher.Verify(p => p.Publish(It.Is<PaymentCompletedEvent>(e => e.OrderId == payment.OrderId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // Ödeme sayfası hâlâ geçerli: kullanıcı başka bir kartla deniyor olabilir
    [Fact]
    public async Task Reconcile_WhenNotPaidAndPageStillValid_KeepsPending()
    {
        var payment = await SeedPendingAsync(age: TimeSpan.FromMinutes(10));
        ProviderReturns(payment, CheckoutStatus.NotPaid);

        await ReconcileAsync();

        (await _db.GetStatusAsync(payment.OrderId)).Should().Be(PaymentStatus.Pending);
        VerifyNothingPublishedFor(payment.OrderId);
    }

    [Fact]
    public async Task Reconcile_WhenNotPaidAfterPageExpired_MarksFailed()
    {
        var payment = await SeedPendingAsync(age: _options.AbandonAfter + TimeSpan.FromMinutes(1));
        ProviderReturns(payment, CheckoutStatus.NotPaid);

        await ReconcileAsync();

        (await _db.GetStatusAsync(payment.OrderId)).Should().Be(PaymentStatus.Failed);
        _publisher.Verify(p => p.Publish(It.Is<PaymentFailedEvent>(e => e.OrderId == payment.OrderId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // Sağlayıcı net cevap vermezse süre dolmuş olsa bile ödeme yapılmış olabilir: başarısız sayılmaz
    [Fact]
    public async Task Reconcile_WhenResultUnknownAfterPageExpired_KeepsPending()
    {
        var payment = await SeedPendingAsync(age: _options.AbandonAfter + TimeSpan.FromMinutes(1));
        ProviderReturns(payment, CheckoutStatus.Unknown);

        await ReconcileAsync();

        (await _db.GetStatusAsync(payment.OrderId)).Should().Be(PaymentStatus.Pending);
        VerifyNothingPublishedFor(payment.OrderId);
    }

    // Normalde sonuç callback ile gelir; yeni ödemeler için sağlayıcıya gereksiz istek atılmaz
    [Fact]
    public async Task Reconcile_SkipsRecentPayments()
    {
        var payment = await SeedPendingAsync(age: TimeSpan.FromSeconds(30));
        ProviderReturns(payment, CheckoutStatus.Paid);

        await ReconcileAsync();

        (await _db.GetStatusAsync(payment.OrderId)).Should().Be(PaymentStatus.Pending);
        _gateway.Verify(g => g.RetrieveCheckoutAsync(payment.PaymentToken), Times.Never);
    }

    // Bir ödemenin sorgusu hata verirse diğerleri yine işlenir
    [Fact]
    public async Task Reconcile_WhenProviderThrowsForOnePayment_StillCompletesOthers()
    {
        var failing = await SeedPendingAsync(age: TimeSpan.FromMinutes(6));
        var paid = await SeedPendingAsync(age: TimeSpan.FromMinutes(5));
        _gateway.Setup(g => g.RetrieveCheckoutAsync(failing.PaymentToken)).ThrowsAsync(new HttpRequestException("timeout"));
        ProviderReturns(paid, CheckoutStatus.Paid);

        await ReconcileAsync();

        (await _db.GetStatusAsync(failing.OrderId)).Should().Be(PaymentStatus.Pending);
        (await _db.GetStatusAsync(paid.OrderId)).Should().Be(PaymentStatus.Success);
    }

    private Task<PaymentRecord> SeedPendingAsync(TimeSpan age) =>
        _db.SeedPaymentAsync(PaymentStatus.Pending, paymentToken: Guid.NewGuid().ToString(), createdAt: DateTime.UtcNow - age);

    private void ProviderReturns(PaymentRecord payment, CheckoutStatus status) =>
        _gateway.Setup(g => g.RetrieveCheckoutAsync(payment.PaymentToken))
            .ReturnsAsync(new CheckoutResult(status, status == CheckoutStatus.Paid ? string.Empty : "Ödeme yok"));

    private void VerifyNothingPublishedFor(int orderId)
    {
        _publisher.Verify(p => p.Publish(It.Is<PaymentCompletedEvent>(e => e.OrderId == orderId), It.IsAny<CancellationToken>()), Times.Never);
        _publisher.Verify(p => p.Publish(It.Is<PaymentFailedEvent>(e => e.OrderId == orderId), It.IsAny<CancellationToken>()), Times.Never);
    }

    private async Task ReconcileAsync()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<PaymentDbContext>(o => o.UseSqlServer(_db.ConnectionString));
        services.AddSingleton(_gateway.Object);
        services.AddSingleton(_publisher.Object);
        services.AddScoped<CheckoutCompletionService>();

        await using var provider = services.BuildServiceProvider();
        var reconciler = new PendingPaymentReconciler(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(_options),
            NullLogger<PendingPaymentReconciler>.Instance);

        await reconciler.ReconcileAsync(DateTime.UtcNow, CancellationToken.None);
    }
}
