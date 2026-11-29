using EticaretMicroservice.Services.Order.Application.Commands;
using EticaretMicroservice.Services.Order.Application.Interfaces;
using EticaretMicroservice.Services.Order.Domain.Enums;
using EticaretMicroservice.Shared.Events;
using EticaretMicroservice.Shared.Exceptions;
using MassTransit;
using MediatR;

namespace EticaretMicroservice.Services.Order.Application.Handlers;

// Teslimat yalnızca Order'ı ilgilendirdiği için saga'dan geçmez. Müşteri iptaliyle yarışı Order.RowVersion çözer.
public class AdvanceFulfillmentCommandHandler : IRequestHandler<AdvanceFulfillmentCommand, bool>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IPublishEndpoint _publishEndpoint;

    public AdvanceFulfillmentCommandHandler(IOrderRepository orderRepository, IPublishEndpoint publishEndpoint)
    {
        _orderRepository = orderRepository;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<bool> Handle(AdvanceFulfillmentCommand request, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(request.OrderId);

        if (order is null) return false;

        var target = Enum.Parse<FulfillmentStatus>(request.TargetStatus);

        if (!order.TryAdvanceFulfillment(target, DateTime.UtcNow))
        {
            throw new BusinessRuleException(
                $"Sipariş bu duruma geçirilemez. Sipariş durumu: {order.OrderStatus}, teslimat durumu: {order.FulfillmentStatus}.");
        }

        var (status, message) = Describe(target);

        // Bus outbox: bildirim, durum değişikliğiyle aynı SaveChanges'te kaydedilir
        await _publishEndpoint.Publish(new OrderStatusChangedEvent
        {
            CorrelationId = order.CorrelationId,
            OrderId = order.Id,
            BuyerId = order.BuyerId,
            Status = status,
            Message = message
        }, cancellationToken);

        if (!await _orderRepository.TrySaveChangesAsync(cancellationToken))
        {
            throw new BusinessRuleException("Sipariş bu sırada değişti. Sayfayı yenileyip tekrar deneyin.");
        }

        return true;
    }

    private static (string Status, string Message) Describe(FulfillmentStatus status) => status switch
    {
        FulfillmentStatus.Hazirlaniyor => ("Preparing", "Siparişiniz hazırlanıyor."),
        FulfillmentStatus.Kargoda => ("Shipped", "Siparişiniz kargoya verildi."),
        FulfillmentStatus.TeslimEdildi => ("Delivered", "Siparişiniz teslim edildi."),
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
    };
}
