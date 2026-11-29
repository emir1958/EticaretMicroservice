using EticaretMicroservice.Services.Order.Application.Interfaces;
using EticaretMicroservice.Shared.Events;
using MassTransit;

namespace EticaretMicroservice.Services.Order.Application.Consumers;

// Saga durumu değişmez: sipariş zaten ödeme bekliyor, yalnızca kullanıcıya ödeme sayfası iletilir
public class PaymentCheckoutReadyEventConsumer : IConsumer<PaymentCheckoutReadyEvent>
{
    private readonly IOrderNotifier _notifier;

    public PaymentCheckoutReadyEventConsumer(IOrderNotifier notifier)
    {
        _notifier = notifier;
    }

    public Task Consume(ConsumeContext<PaymentCheckoutReadyEvent> context) =>
        _notifier.NotifyPaymentPageAsync(context.Message.BuyerId, context.Message.OrderId, context.Message.PaymentPageUrl,
            context.CancellationToken);
}
