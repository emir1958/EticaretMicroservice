using EticaretMicroservice.Payment.Api.Data;
using EticaretMicroservice.Payment.Api.Metrics;
using EticaretMicroservice.Payment.Api.Models;
using EticaretMicroservice.Payment.Api.Services;
using EticaretMicroservice.Shared.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace EticaretMicroservice.Payment.Api.Consumers;

public class StockReservedEventConsumer : IConsumer<StockReservedEvent>
{
    private readonly IPaymentService _paymentService;
    private readonly PaymentDbContext _dbContext;
    private readonly ILogger<StockReservedEventConsumer> _logger;

    public StockReservedEventConsumer(
        IPaymentService paymentService,
        PaymentDbContext dbContext,
        ILogger<StockReservedEventConsumer> logger)
    {
        _paymentService = paymentService;
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<StockReservedEvent> context)
    {
        var message = context.Message;

        // Bu sipariş için ödeme formu daha önce açıldıysa (ya da sonuçlandıysa) yenisi açılmaz
        var existingPayment = await _dbContext.Payments
            .FirstOrDefaultAsync(x => x.OrderId == message.OrderId);

        if (existingPayment != null)
        {
            _logger.LogWarning(
                "[CorrelationId: {CorrelationId}] OrderId: {OrderId} için ödeme daha önce işlenmiş! Durum: {Status}. Mükerrer işlem engellendi.",
                message.CorrelationId, message.OrderId, existingPayment.Status);
            return;
        }

        _logger.LogInformation(
            "[CorrelationId: {CorrelationId}] Payment.API: StockReservedEvent alındı. OrderId: {OrderId}, Tutar: {Price} TL",
            message.CorrelationId, message.OrderId, message.TotalPrice);

        // Form açmak para çekmez: transaction commit edilemeyip mesaj yeniden işlenirse yalnızca yeni bir form açılır
        var session = await _paymentService.InitializeCheckoutAsync(new CheckoutRequest(
            message.OrderId,
            message.BuyerId,
            message.BuyerEmail,
            message.ShippingAddress,
            message.TotalPrice,
            message.OrderItems));

        var payment = new PaymentRecord
        {
            CorrelationId = message.CorrelationId,
            OrderId = message.OrderId,
            BuyerId = message.BuyerId,
            TotalPrice = message.TotalPrice,
            CreatedAt = DateTime.UtcNow
        };

        if (session.IsSuccess)
        {
            payment.PaymentToken = session.Token;
            payment.Status = PaymentStatus.Pending;

            _logger.LogInformation(
                "[CorrelationId: {CorrelationId}] Ödeme formu hazır, kullanıcının ödemesi bekleniyor. OrderId: {OrderId}",
                message.CorrelationId, message.OrderId);

            await context.Publish(new PaymentCheckoutReadyEvent
            {
                CorrelationId = message.CorrelationId,
                OrderId = message.OrderId,
                BuyerId = message.BuyerId,
                PaymentPageUrl = session.PaymentPageUrl
            });
        }
        else
        {
            payment.Status = PaymentStatus.Failed;
            payment.FailureReason = session.FailReason;

            _logger.LogWarning(
                "[CorrelationId: {CorrelationId}] Ödeme formu açılamadı! OrderId: {OrderId}. Sebep: {Reason}",
                message.CorrelationId, message.OrderId, session.FailReason);

            PaymentMetrics.RecordFailed();
            await context.Publish(new PaymentFailedEvent
            {
                CorrelationId = message.CorrelationId,
                OrderId = message.OrderId,
                BuyerId = message.BuyerId,
                Message = session.FailReason,
                OrderItems = message.OrderItems
            });
        }

        _dbContext.Payments.Add(payment);

        // PaymentRecord ve outbox'taki event tek SaveChanges ile aynı transaction'da yazılır
        await _dbContext.SaveChangesAsync();
    }
}
