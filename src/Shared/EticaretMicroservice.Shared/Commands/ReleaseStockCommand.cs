namespace EticaretMicroservice.Shared.Commands;

// Order saga'sı tarafından, iptal edilen siparişin (ödeme süresi dolması ya da müşteri iptali) stoğunu iade etmek için gönderilir (compensation).
public record ReleaseStockCommand
{
    public Guid CorrelationId { get; init; }
    public int OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
