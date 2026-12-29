using EticaretMicroservice.Services.Order.Domain.Enums;

namespace EticaretMicroservice.Services.Order.Domain.Entities
{
    public class Coupon
    {
        public int Id { get; private set; }
        public string Code { get; private set; } = string.Empty;
        public CouponType Type { get; private set; }
        public decimal Value { get; private set; }
        public DateTime ExpiresAt { get; private set; }
        public int UsageLimit { get; private set; }
        public int UsedCount { get; private set; }

        // Yönetim ekranı olmadığı için kupon yalnızca migration seed'i veya testler tarafından oluşturulur
        public Coupon(string code, CouponType type, decimal value, DateTime expiresAt, int usageLimit)
        {
            Code = code;
            Type = type;
            Value = value;
            ExpiresAt = expiresAt;
            UsageLimit = usageLimit;
        }

        private Coupon() { }

        public bool IsUsable(DateTime now) => now < ExpiresAt && UsedCount < UsageLimit;

        // Yüzde kuponu sepet tutarının yüzdesi; tutar kuponu sepet tutarını aşamaz
        public decimal CalculateDiscount(decimal subtotal) => Type switch
        {
            CouponType.Percent => Math.Round(subtotal * Value / 100m, 2, MidpointRounding.AwayFromZero),
            _ => Math.Min(Value, subtotal)
        };
    }
}
