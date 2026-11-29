using EticaretMicroservice.Services.Order.Application.Interfaces;
using EticaretMicroservice.Shared.Events;
using MassTransit;

namespace EticaretMicroservice.Services.Order.Application.Consumers;

// Saga doğrudan bildirim göndermez: transaction geri alınırsa gönderilmiş bildirim geri alınamazdı
public class OrderStatusChangedEventConsumer : IConsumer<OrderStatusChangedEvent>
{
    private readonly IOrderNotifier _notifier;

    public OrderStatusChangedEventConsumer(IOrderNotifier notifier)
    {
        _notifier = notifier;
    }

    public Task Consume(ConsumeContext<OrderStatusChangedEvent> context) =>
        _notifier.NotifyOrderStateAsync(context.Message.BuyerId, context.Message.OrderId, context.Message.Status,
            context.Message.Message, context.CancellationToken);
}
