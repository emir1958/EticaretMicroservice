using EticaretMicroservice.Payment.Api.Data;
using EticaretMicroservice.Payment.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EticaretMicroservice.Payment.Api.Services;

// Kullanıcı ödeyip tarayıcıyı kapatırsa callback hiç gelmez: para çekilmiş ama sistem habersiz kalır.
// Bekleyen ödemeler düzenli olarak sağlayıcıya sorulur; sonuç callback'le aynı yoldan kaydedilir.
public class PendingPaymentReconciler : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    private const int BatchSize = 50;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly PaymentOptions _options;
    private readonly ILogger<PendingPaymentReconciler> _logger;

    public PendingPaymentReconciler(
        IServiceScopeFactory scopeFactory,
        IOptions<PaymentOptions> options,
        ILogger<PendingPaymentReconciler> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ReconcileAsync(DateTime.UtcNow, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Bekleyen ödemeler kontrol edilirken hata oluştu.");
            }
        }
    }

    public async Task ReconcileAsync(DateTime now, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
        var paymentService = scope.ServiceProvider.GetRequiredService<IPaymentService>();
        var completionService = scope.ServiceProvider.GetRequiredService<CheckoutCompletionService>();

        var reconcileBefore = now - _options.ReconcileAfter;
        var pendingPayments = await dbContext.Payments
            .AsNoTracking()
            .Where(p => p.Status == PaymentStatus.Pending && p.CreatedAt <= reconcileBefore)
            .OrderBy(p => p.CreatedAt)
            .Take(BatchSize)
            .Select(p => new { p.OrderId, p.PaymentToken, p.CreatedAt })
            .ToListAsync(cancellationToken);

        foreach (var payment in pendingPayments)
        {
            CheckoutResult result;
            try
            {
                result = await paymentService.RetrieveCheckoutAsync(payment.PaymentToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "OrderId: {OrderId} ödeme durumu sağlayıcıdan alınamadı, sonraki turda tekrar denenecek.",
                    payment.OrderId);
                continue;
            }

            // Ödeme sayfası hâlâ geçerliyken "ödenmedi" kesin değildir: kullanıcı başka bir kartla tekrar deneyebilir
            if (result.Status == CheckoutStatus.NotPaid)
            {
                if (payment.CreatedAt > now - _options.AbandonAfter)
                    continue;

                result = result with { FailReason = "Ödeme süresi içinde tamamlanmadı." };
            }

            await completionService.CompleteAsync(payment.OrderId, payment.PaymentToken, result, cancellationToken);
        }
    }
}
