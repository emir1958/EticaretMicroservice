namespace EticaretMicroservice.Shared.Events
{
    // Ödeme sayfası hazır: kullanıcı bu adrese yönlendirilip kartını sağlayıcının sayfasında girer
    public record PaymentCheckoutReadyEvent : IntegrationEvent
    {
        public int OrderId { get; init; }
        public string BuyerId { get; init; } = string.Empty;
        public string PaymentPageUrl { get; init; } = string.Empty;
    }
}
