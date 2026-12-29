namespace EticaretMicroservice.Services.Order.Domain.Entities
{
    public class OrderItem
    {
        public int Id { get; private set; }
        public string ProductId { get; private set; }
        public string ProductName { get; private set; }
        public decimal Price { get; private set; }
        public int Quantity { get; private set; }

        // Kupon indirimi kalem bazında tutulur: raporlar ve ödeme tutarı aynı kalem değerlerinden hesaplanır
        public decimal DiscountAmount { get; private set; }

        public decimal LineTotal => Price * Quantity - DiscountAmount;

        // Entity Framework Core için parametresiz constructor
        private OrderItem() { }

        public OrderItem(string productId, string productName, decimal price, int quantity)
        {
            ProductId = productId;
            ProductName = productName;
            Price = price;
            Quantity = quantity;
        }

        public void SetDiscount(decimal amount)
        {
            DiscountAmount = amount;
        }

        // Fiyat veya Adet güncelleme gibi domain logic'ler buraya yazılır
        public void UpdateOrderItem(string productName, decimal price, int quantity)
        {
            ProductName = productName;
            Price = price;
            Quantity = quantity;
        }
    }
}
