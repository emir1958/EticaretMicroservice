namespace EticaretMicroservice.Services.Order.Domain.Enums;

// Ödenmiş siparişin teslimat tarafı; PaymentStatus gibi OrderStatus'tan ayrıdır (raporlar OrderStatus'a dayanır).
// Sıralama anlamlıdır: durum yalnızca bir sonraki değere ilerler.
public enum FulfillmentStatus
{
    Baslamadi = 1,
    Hazirlaniyor = 2,
    Kargoda = 3,
    TeslimEdildi = 4
}
