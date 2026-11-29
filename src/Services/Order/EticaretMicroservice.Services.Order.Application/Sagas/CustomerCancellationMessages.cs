namespace EticaretMicroservice.Services.Order.Application.Sagas;

// Müşteri iptalinin istek/cevap mesajları; yalnızca Order servisinin içinde kullanılır
public record CustomerCancellationRequested
{
    public Guid CorrelationId { get; init; }
    public int OrderId { get; init; }
}

public record OrderCancellationAccepted
{
    public Guid CorrelationId { get; init; }
    public int OrderId { get; init; }
}

public record OrderCancellationRejected
{
    public Guid CorrelationId { get; init; }
    public int OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
