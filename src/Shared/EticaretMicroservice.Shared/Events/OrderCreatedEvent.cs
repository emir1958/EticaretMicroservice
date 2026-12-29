using System;
using System.Collections.Generic;

namespace EticaretMicroservice.Shared.Events
{
    public record OrderCreatedEvent : IntegrationEvent
    {
        public int OrderId { get; init; }
        public string BuyerId { get; init; }
        public List<OrderItemMessage> OrderItems { get; init; } = new();

        // Ödeme sağlayıcısı (iyzico) alıcı e-postasını ve adresini zorunlu tutar
        public string BuyerEmail { get; init; } = string.Empty;
        public AddressMessage ShippingAddress { get; init; } = new();
    }

    public record OrderItemMessage
    {
        public string ProductId { get; init; } = string.Empty;
        public string ProductName { get; init; } = string.Empty;
        public int Quantity { get; init; }
        public decimal Price { get; init; }
        // Kupon indirimi (kalem başına); eski mesajlarda yoksa 0 kabul edilir
        public decimal DiscountAmount { get; init; }
    }

    public record AddressMessage
    {
        public string ContactName { get; init; } = string.Empty;
        public string? Phone { get; init; }
        public string City { get; init; } = string.Empty;
        public string District { get; init; } = string.Empty;
        public string Street { get; init; } = string.Empty;
        public string? ZipCode { get; init; }
        public string Line { get; init; } = string.Empty;
    }
 
}