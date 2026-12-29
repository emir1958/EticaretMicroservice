using EticaretMicroservice.Payment.Api.Data;
using EticaretMicroservice.Payment.Api.Metrics;
using EticaretMicroservice.Payment.Api.Models;
using EticaretMicroservice.Shared.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace EticaretMicroservice.Payment.Api.Services;

// Ödeme sayfasının sonucunu kaydeder. Hem callback hem de PendingPaymentReconciler kullanır:
// sonuç hangi yoldan gelirse gelsin ödeme yalnızca bir kez sonuçlanır.
public class CheckoutCompletionService
{
    private readonly PaymentDbContext _dbContext;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<CheckoutCompletionService> _logger;

    public CheckoutCompletionService(
        PaymentDbContext dbContext,
        IPublishEndpoint publishEndpoint,
        ILogger<CheckoutCompletionService> logger)
    {
        _dbContext = dbContext;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task CompleteAsync(int orderId, string token, CheckoutResult result, CancellationToken cancellationToken)
    {
        if (result.Status == CheckoutStatus.Unknown)
        {
            _logger.LogWarning("OrderId: {OrderId} ödeme sonucu belirsiz, ödeme bekleyen olarak kaldı. Sebep: {Reason}",
                orderId, result.FailReason);
            return;
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        // UPDLOCK: sonuç iki yoldan aynı anda gelirse (çift tıklama, callback + reconciler) ikincisi ilki commit edene kadar bekler
        var payment = await _dbContext.Payments
            .FromSqlInterpolated($"SELECT * FROM Payments WITH (UPDLOCK, ROWLOCK) WHERE OrderId = {orderId}")
            .SingleOrDefaultAsync(cancellationToken);

        if (payment is null || payment.PaymentToken != token)
        {
            _logger.LogWarning("OrderId: {OrderId} için geçersiz ödeme sonucu (token eşleşmedi).", orderId);
            return;
        }

        if (payment.Status != PaymentStatus.Pending)
        {
            _logger.LogInformation("OrderId: {OrderId} ödemesi zaten sonuçlanmış ({Status}), yeni sonuç yok sayıldı.",
                orderId, payment.Status);
            return;
        }

        if (result.Status == CheckoutStatus.Paid)
        {
            payment.Status = PaymentStatus.Success;

            PaymentMetrics.RecordSucceeded();
            await _publishEndpoint.Publish(new PaymentCompletedEvent
            {
                CorrelationId = payment.CorrelationId,
                OrderId = payment.OrderId,
                BuyerId = payment.BuyerId
            }, cancellationToken);

            _logger.LogInformation("[CorrelationId: {CorrelationId}] Ödeme ONAYLANDI! OrderId: {OrderId}",
                payment.CorrelationId, orderId);
        }
        else
        {
            payment.Status = PaymentStatus.Failed;
            payment.FailureReason = result.FailReason;

            PaymentMetrics.RecordFailed();
            await _publishEndpoint.Publish(new PaymentFailedEvent
            {
                CorrelationId = payment.CorrelationId,
                OrderId = payment.OrderId,
                BuyerId = payment.BuyerId,
                Message = result.FailReason
            }, cancellationToken);

            _logger.LogWarning("[CorrelationId: {CorrelationId}] Ödeme REDDEDİLDİ! OrderId: {OrderId}. Sebep: {Reason}",
                payment.CorrelationId, orderId, result.FailReason);
        }

        // Bus outbox: event, ödeme durumuyla aynı commit'te kaydedilir
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
