namespace EticaretMicroservice.Shared.Events
{
    // Sipariş durumu kalıcı olarak değişti: outbox sayesinde yalnızca değişiklik commit edildikten sonra teslim edilir
    public record OrderStatusChangedEvent : IntegrationEvent
    {
        public int OrderId { get; init; }
        public string BuyerId { get; init; } = string.Empty;
        public string Status { get; init; } = string.Empty;
        public string Message { get; init; } = string.Empty;
    }
}
