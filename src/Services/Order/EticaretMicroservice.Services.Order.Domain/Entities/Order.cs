using EticaretMicroservice.Services.Order.Domain.Enums;
using EticaretMicroservice.Services.Order.Domain.ValueObjects;

namespace EticaretMicroservice.Services.Order.Domain.Entities
{
    public class Order
    {
        public int Id { get; private set; }

        // Sipariş sürecinin (saga) kimliği; Stock/Payment event'leri bu değeri taşır
        public Guid CorrelationId { get; private set; }
        public string BuyerId { get; private set; } // JWT'den gelen ClaimTypes.NameIdentifier (UserId)
        public DateTime CreatedDate { get; private set; }
        public Address Address { get; private set; }

        // Encapsulation: Dışarıdan _orderItems.Add() yapılamaz, sadece sınıf içi metodla eklenir.
        private readonly List<OrderItem> _orderItems = new();
        public IReadOnlyCollection<OrderItem> OrderItems => _orderItems.AsReadOnly();
        public OrderStatus OrderStatus { get; private set; } = OrderStatus.Beklemede;
        public PaymentStatus PaymentStatus { get; private set; } = PaymentStatus.Alinmadi;
        public DateTime? RefundedAt { get; private set; }
        public FulfillmentStatus FulfillmentStatus { get; private set; } = FulfillmentStatus.Baslamadi;
        public string? CouponCode { get; private set; }

        // Müşteri, sipariş kargoya verilene kadar iptal edebilir
        public bool CanBeCanceledByCustomer =>
            OrderStatus != OrderStatus.IptalEdildi && FulfillmentStatus < FulfillmentStatus.Kargoda;

        // Durum değiştiren her metot kendi kaydını ekler: durum ile geçmiş ayrışamaz
        private readonly List<OrderHistoryEntry> _history = new();
        public IReadOnlyCollection<OrderHistoryEntry> History => _history.AsReadOnly();

        public byte[] RowVersion { get; private set; } = Array.Empty<byte>();
        private Order() { }

        public Order(string buyerId, Address address, Guid correlationId)
        {
            if (correlationId == Guid.Empty)
                throw new ArgumentException("CorrelationId boş olamaz.", nameof(correlationId));

            CorrelationId = correlationId;
            BuyerId = buyerId;
            Address = address;
            CreatedDate = DateTime.UtcNow;
            AddHistory(OrderHistoryType.SiparisAlindi, CreatedDate);
        }

        // Domain Logic: Siparişe kalem ekleme metodu
        public void AddOrderItem(string productId, string productName, decimal price, int quantity)
        {
            var existingItem = _orderItems.FirstOrDefault(x => x.ProductId == productId);

            if (existingItem != null)
            {
                // Ürün zaten varsa adedini artır
                existingItem.UpdateOrderItem(productName, price, existingItem.Quantity + quantity);
            }
            else
            {
                _orderItems.Add(new OrderItem(productId, productName, price, quantity));
            }
        }

        public decimal Subtotal => _orderItems.Sum(x => x.Price * x.Quantity);

        // Ödenecek tutar: kupon indirimi düşülmüş kalem toplamları
        public decimal GetTotalPrice => _orderItems.Sum(x => x.LineTotal);

        // İndirimi kalemlere oransal dağıtır; yuvarlama farkı son kaleme yazılır ki toplam tam eşleşsin
        public void ApplyCoupon(string couponCode, decimal discountAmount)
        {
            var subtotal = Subtotal;
            if (discountAmount <= 0 || discountAmount >= subtotal)
            {
                throw new ArgumentOutOfRangeException(nameof(discountAmount), "İndirim sepet tutarından küçük ve sıfırdan büyük olmalıdır.");
            }

            CouponCode = couponCode;
            var remaining = discountAmount;

            for (var i = 0; i < _orderItems.Count; i++)
            {
                var item = _orderItems[i];
                var share = i == _orderItems.Count - 1
                    ? remaining
                    : Math.Round(discountAmount * (item.Price * item.Quantity) / subtotal, 2, MidpointRounding.AwayFromZero);

                item.SetDiscount(share);
                remaining -= share;
            }
        }

        public bool TrySetStatusToCanceled(DateTime canceledAt, string? note = null)
        {
            if (OrderStatus != OrderStatus.Beklemede)
            {
                return false;
            }

            OrderStatus = OrderStatus.IptalEdildi;
            AddHistory(OrderHistoryType.IptalEdildi, canceledAt, note);
            return true;
        }

        // Saga telafisinden farklı olarak ödenmiş (Tamamlandı) siparişi de iptal eder
        public bool TryCancelByCustomer(DateTime canceledAt)
        {
            if (!CanBeCanceledByCustomer)
            {
                return false;
            }

            OrderStatus = OrderStatus.IptalEdildi;
            AddHistory(OrderHistoryType.IptalEdildi, canceledAt, "Müşteri tarafından iptal edildi.");
            return true;
        }

        // Yalnızca tamamlanmış (ödemesi alınmış) sipariş ilerler; adım atlanamaz ve geri dönülemez
        public bool TryAdvanceFulfillment(FulfillmentStatus target, DateTime occurredAt)
        {
            if (OrderStatus != OrderStatus.Tamamlandı || target != FulfillmentStatus + 1)
            {
                return false;
            }

            OrderHistoryType? historyType = target switch
            {
                FulfillmentStatus.Hazirlaniyor => OrderHistoryType.Hazirlaniyor,
                FulfillmentStatus.Kargoda => OrderHistoryType.KargoyaVerildi,
                FulfillmentStatus.TeslimEdildi => OrderHistoryType.TeslimEdildi,
                _ => null
            };

            if (historyType is null)
            {
                return false;
            }

            FulfillmentStatus = target;
            AddHistory(historyType.Value, occurredAt);
            return true;
        }

        public bool TrySetStatusToCompleted(DateTime completedAt)
        {
            if (OrderStatus != OrderStatus.Beklemede)
            {
                return false;
            }

            OrderStatus = OrderStatus.Tamamlandı;
            AddHistory(OrderHistoryType.Tamamlandi, completedAt);
            return true;
        }

        // Stok sonucu bir kez gelir; kopya event ikinci kayıt eklemez. Ödeme stoktan önce işlenmişse
        // sipariş tamamlanmış olabilir. İptalden sonra ayrılan stok hemen geri verildiği için geçmişe yazılmaz.
        public bool TryMarkStockReserved(DateTime reservedAt)
        {
            if (OrderStatus == OrderStatus.IptalEdildi || HasStockResult())
            {
                return false;
            }

            AddHistory(OrderHistoryType.StokAyrildi, reservedAt);
            return true;
        }

        public bool TryMarkStockFailed(DateTime failedAt, string? reason)
        {
            if (OrderStatus != OrderStatus.Beklemede || HasStockResult())
            {
                return false;
            }

            AddHistory(OrderHistoryType.StokYetersiz, failedAt, reason);
            return true;
        }

        public bool TryMarkPaymentReceived(DateTime receivedAt)
        {
            if (PaymentStatus != PaymentStatus.Alinmadi)
            {
                return false;
            }

            PaymentStatus = PaymentStatus.Alindi;
            AddHistory(OrderHistoryType.OdemeAlindi, receivedAt);
            return true;
        }

        public bool TryMarkPaymentFailed(DateTime failedAt, string? reason)
        {
            if (PaymentStatus != PaymentStatus.Alinmadi)
            {
                return false;
            }

            PaymentStatus = PaymentStatus.Basarisiz;
            AddHistory(OrderHistoryType.OdemeBasarisiz, failedAt, reason);
            return true;
        }

        // Yalnızca alınmış ödeme iade edilebilir; kopya iade bildirimi ilk tarihi değiştirmez
        public bool TryMarkRefunded(DateTime refundedAt)
        {
            if (PaymentStatus != PaymentStatus.Alindi)
            {
                return false;
            }

            PaymentStatus = PaymentStatus.IadeEdildi;
            RefundedAt = refundedAt;
            AddHistory(OrderHistoryType.IadeEdildi, refundedAt);
            return true;
        }

        private bool HasStockResult() =>
            _history.Any(h => h.Type is OrderHistoryType.StokAyrildi or OrderHistoryType.StokYetersiz);

        private void AddHistory(OrderHistoryType type, DateTime occurredAt, string? note = null) =>
            _history.Add(new OrderHistoryEntry(type, occurredAt, note));
    }
}
