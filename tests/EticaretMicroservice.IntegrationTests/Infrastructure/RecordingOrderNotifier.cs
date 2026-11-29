using System.Collections.Concurrent;
using EticaretMicroservice.Services.Order.Application.Interfaces;
using EticaretMicroservice.Services.Order.Domain.Enums;
using EticaretMicroservice.Services.Order.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EticaretMicroservice.IntegrationTests.Infrastructure;

public record OrderNotification(int OrderId, string BuyerId, string Status, OrderStatus CommittedStatus);

// SignalR yerine geçer; bildirim anında veritabanında görünen sipariş durumunu da kaydeder
public class RecordingOrderNotifier : IOrderNotifier
{
    private readonly IServiceScopeFactory _scopeFactory;

    public RecordingOrderNotifier(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public ConcurrentQueue<OrderNotification> StateNotifications { get; } = new();

    public async Task NotifyOrderStateAsync(string buyerId, int orderId, string status, string message, CancellationToken cancellationToken = default)
    {
        // Ayrı scope = ayrı bağlantı: yalnızca commit edilmiş veri okunur
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        var committedStatus = await dbContext.Orders.AsNoTracking()
            .Where(o => o.Id == orderId)
            .Select(o => o.OrderStatus)
            .SingleAsync(cancellationToken);

        StateNotifications.Enqueue(new OrderNotification(orderId, buyerId, status, committedStatus));
    }

    public Task NotifyPaymentPageAsync(string buyerId, int orderId, string paymentPageUrl, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
