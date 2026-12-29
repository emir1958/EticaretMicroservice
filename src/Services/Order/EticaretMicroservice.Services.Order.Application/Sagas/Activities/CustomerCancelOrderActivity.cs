using EticaretMicroservice.Services.Order.Application.Interfaces;
using EticaretMicroservice.Services.Order.Application.Metrics;
using EticaretMicroservice.Services.Order.Domain.Enums;
using EticaretMicroservice.Shared.Commands;
using EticaretMicroservice.Shared.Events;
using MassTransit;

namespace EticaretMicroservice.Services.Order.Application.Sagas.Activities;

// Müşteri iptali: kargoya verilmemiş siparişi iptal eder, stoğu bırakır, ödeme alındıysa iadesini ister.
// Cevap ve komutlar consumer outbox'ta tutulur, yalnızca iptal commit edilirse gönderilir.
public class CustomerCancelOrderActivity : IStateMachineActivity<OrderState, CustomerCancellationRequested>
{
    private const string Reason = "Müşteri siparişi iptal etti.";

    private readonly IOrderRepository _orderRepository;

    private readonly ICouponRepository _couponRepository;

    public CustomerCancelOrderActivity(IOrderRepository orderRepository, ICouponRepository couponRepository)
    {
        _orderRepository = orderRepository;
        _couponRepository = couponRepository;
    }

    public async Task Execute(BehaviorContext<OrderState, CustomerCancellationRequested> context,
        IBehavior<OrderState, CustomerCancellationRequested> next)
    {
        var order = await _orderRepository.GetByIdAsync(context.Saga.OrderId)
            ?? throw new InvalidOperationException($"OrderId {context.Saga.OrderId} için sipariş bulunamadı.");

        if (!order.TryCancelByCustomer(DateTime.UtcNow))
        {
            await context.RespondAsync(new OrderCancellationRejected
            {
                CorrelationId = context.Saga.CorrelationId,
                OrderId = order.Id,
                Reason = "Kargoya verilen sipariş iptal edilemez."
            });

            // next çağrılmaz: zincirin kalanı (timeout iptali ve Canceled'a geçiş) çalışmaz
            return;
        }

        if (order.CouponCode is not null)
            await _couponRepository.ReleaseAsync(order.CouponCode, context.CancellationToken);

        OrderMetrics.RecordTerminal("Canceled", context.Saga.CreatedAt);
        await context.Publish(new ReleaseStockCommand
        {
            CorrelationId = context.Saga.CorrelationId,
            OrderId = order.Id,
            Reason = Reason
        }, context.CancellationToken);

        // Ödeme henüz alınmadıysa iade istenmez; sonradan gelen ödemeyi Canceled durumundaki kural iade eder
        if (order.PaymentStatus == PaymentStatus.Alindi)
        {
            await context.Publish(new RefundPaymentCommand
            {
                CorrelationId = context.Saga.CorrelationId,
                OrderId = order.Id,
                Reason = Reason
            }, context.CancellationToken);
        }

        await context.Publish(new OrderStatusChangedEvent
        {
            CorrelationId = context.Saga.CorrelationId,
            OrderId = order.Id,
            BuyerId = context.Saga.BuyerId,
            Status = "Canceled",
            Message = "Siparişiniz iptal edildi."
        }, context.CancellationToken);

        await context.RespondAsync(new OrderCancellationAccepted
        {
            CorrelationId = context.Saga.CorrelationId,
            OrderId = order.Id
        });

        await next.Execute(context);
    }

    public Task Faulted<TException>(BehaviorExceptionContext<OrderState, CustomerCancellationRequested, TException> context,
        IBehavior<OrderState, CustomerCancellationRequested> next) where TException : Exception => next.Faulted(context);

    public void Probe(ProbeContext context) => context.CreateScope("customer-cancel-order");

    public void Accept(StateMachineVisitor visitor) => visitor.Visit(this);
}
