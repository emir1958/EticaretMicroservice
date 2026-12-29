using EticaretMicroservice.Services.Order.Application.Interfaces;
using EticaretMicroservice.Services.Order.Application.Metrics;
using EticaretMicroservice.Shared.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace EticaretMicroservice.Services.Order.Application.Sagas.Activities;

// Stok yetersizliği, ödeme hatası veya ödeme süresinin dolması nedeniyle Order aggregate'ini iptal eder.
public class CancelOrderActivity :
    IStateMachineActivity<OrderState, StockFailedEvent>,
    IStateMachineActivity<OrderState, PaymentFailedEvent>,
    IStateMachineActivity<OrderState, PaymentTimeoutExpired>
{
    private readonly IOrderRepository _orderRepository;
    private readonly ICouponRepository _couponRepository;
    private readonly ILogger<CancelOrderActivity> _logger;

    public CancelOrderActivity(IOrderRepository orderRepository, ICouponRepository couponRepository,
        ILogger<CancelOrderActivity> logger)
    {
        _orderRepository = orderRepository;
        _couponRepository = couponRepository;
        _logger = logger;
    }

    public async Task Execute(BehaviorContext<OrderState, StockFailedEvent> context, IBehavior<OrderState, StockFailedEvent> next)
    {
        var reason = string.IsNullOrWhiteSpace(context.Message.Message)
            ? "Siparişteki bir veya daha fazla ürün için yeterli stok bulunamadı."
            : context.Message.Message;
        var failedAt = context.Message.CreatedAt;

        var order = await GetOrderAsync(context.Saga);
        order.TryMarkStockFailed(failedAt, reason);
        await CancelAsync(context, order, failedAt, note: null, reason);

        await next.Execute(context);
    }

    public async Task Execute(BehaviorContext<OrderState, PaymentFailedEvent> context, IBehavior<OrderState, PaymentFailedEvent> next)
    {
        var failedAt = context.Message.CreatedAt;

        var order = await GetOrderAsync(context.Saga);
        order.TryMarkPaymentFailed(failedAt, context.Message.Message);
        await CancelAsync(context, order, failedAt, note: null, $"Ödeme Başarısız: {context.Message.Message}");

        await next.Execute(context);
    }

    public async Task Execute(BehaviorContext<OrderState, PaymentTimeoutExpired> context, IBehavior<OrderState, PaymentTimeoutExpired> next)
    {
        var order = await GetOrderAsync(context.Saga);
        await CancelAsync(context, order, DateTime.UtcNow, "Ödeme süresi doldu.",
            "Siparişiniz zaman aşımı nedeniyle iptal edildi.");

        await next.Execute(context);
    }

    private async Task<Domain.Entities.Order> GetOrderAsync(OrderState saga) =>
        await _orderRepository.GetByIdAsync(saga.OrderId)
            ?? throw new InvalidOperationException($"OrderId {saga.OrderId} için sipariş bulunamadı.");

    // Sebep (stok/ödeme) ayrı kayıt olarak eklendiği için iptal kaydına not yalnızca zaman aşımında yazılır
    private async Task CancelAsync(BehaviorContext<OrderState> context, Domain.Entities.Order order, DateTime canceledAt,
        string? note, string message)
    {
        if (!order.TrySetStatusToCanceled(canceledAt, note))
        {
            // OrderStatus'u yalnızca saga değiştirir; buraya düşmek saga ile Order'ın ayrıştığını gösterir
            _logger.LogWarning("[CorrelationId: {CorrelationId}] OrderId {OrderId} zaten '{Status}' durumunda.",
                context.Saga.CorrelationId, order.Id, order.OrderStatus);
            return;
        }

        if (order.CouponCode is not null)
            await _couponRepository.ReleaseAsync(order.CouponCode, context.CancellationToken);

        OrderMetrics.RecordTerminal("Canceled", context.Saga.CreatedAt);
        await context.Publish(new OrderStatusChangedEvent
        {
            CorrelationId = context.Saga.CorrelationId,
            OrderId = order.Id,
            BuyerId = context.Saga.BuyerId,
            Status = "Canceled",
            Message = message
        }, context.CancellationToken);
    }

    public Task Faulted<TException>(BehaviorExceptionContext<OrderState, StockFailedEvent, TException> context,
        IBehavior<OrderState, StockFailedEvent> next) where TException : Exception => next.Faulted(context);

    public Task Faulted<TException>(BehaviorExceptionContext<OrderState, PaymentFailedEvent, TException> context,
        IBehavior<OrderState, PaymentFailedEvent> next) where TException : Exception => next.Faulted(context);

    public Task Faulted<TException>(BehaviorExceptionContext<OrderState, PaymentTimeoutExpired, TException> context,
        IBehavior<OrderState, PaymentTimeoutExpired> next) where TException : Exception => next.Faulted(context);

    public void Probe(ProbeContext context) => context.CreateScope("cancel-order");

    public void Accept(StateMachineVisitor visitor) => visitor.Visit(this);
}
