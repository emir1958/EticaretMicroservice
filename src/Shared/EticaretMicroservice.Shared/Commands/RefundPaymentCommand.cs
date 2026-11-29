namespace EticaretMicroservice.Shared.Commands;

// Order saga'sı tarafından gönderilir (compensation): iptal edilmiş siparişe ödeme geldiğinde ya da ödenmiş siparişi müşteri iptal ettiğinde.
public record RefundPaymentCommand
{
    public Guid CorrelationId { get; init; }
    public int OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
