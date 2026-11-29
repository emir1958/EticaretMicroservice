using EticaretMicroservice.Services.Order.Application.Commands;
using EticaretMicroservice.Services.Order.Application.Interfaces;
using EticaretMicroservice.Services.Order.Application.Sagas;
using EticaretMicroservice.Shared.Exceptions;
using MassTransit;
using MediatR;

namespace EticaretMicroservice.Services.Order.Application.Handlers;

// İptal stok ve ödemeyi de etkilediği için kararı saga verir; handler isteği iletip cevabını bekler.
public class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand, bool>
{
    private static readonly RequestTimeout ResponseTimeout = RequestTimeout.After(s: 10);

    private readonly IOrderRepository _orderRepository;
    private readonly IBus _bus;

    public CancelOrderCommandHandler(IOrderRepository orderRepository, IBus bus)
    {
        _orderRepository = orderRepository;
        _bus = bus;
    }

    public async Task<bool> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(request.OrderId);

        // Başkasının siparişi de "yok" sayılır: siparişin varlığı sızdırılmaz (IDOR)
        if (order is null || order.BuyerId != request.BuyerId) return false;

        // İstek IBus üzerinden gider: scoped (bus outbox'lı) bir istemci, SaveChanges çağrılmayan bu akışta mesajı bekletirdi
        var client = _bus.CreateRequestClient<CustomerCancellationRequested>(ResponseTimeout);

        Response<OrderCancellationAccepted, OrderCancellationRejected> response;
        try
        {
            response = await client.GetResponse<OrderCancellationAccepted, OrderCancellationRejected>(
                new CustomerCancellationRequested { CorrelationId = order.CorrelationId, OrderId = order.Id },
                cancellationToken);
        }
        catch (RequestTimeoutException)
        {
            throw new ServiceUnavailableException(
                "İptal isteği zamanında yanıtlanmadı. Sipariş durumunu birkaç saniye sonra kontrol edin.");
        }

        if (response.Is(out Response<OrderCancellationRejected>? rejected))
        {
            throw new BusinessRuleException(rejected!.Message.Reason);
        }

        return true;
    }
}
