namespace EticaretMicroservice.Shared.Events
{
    public record StockReservedEvent : IntegrationEvent
    {
        public int OrderId { get; init; }
        public string BuyerId { get; init; }
        public decimal TotalPrice { get; init; }
        public List<OrderItemMessage> OrderItems { get; init; } = new();
        public string BuyerEmail { get; init; } = string.Empty;
        public AddressMessage ShippingAddress { get; init; } = new();
    }

}
