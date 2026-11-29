using EticaretMicroservice.Shared.Events;

namespace EticaretMicroservice.Payment.Api.Services;

public interface IPaymentService
{
    // Ödeme formunu başlatmak para çekmez; kart bilgisi sağlayıcının sayfasında girilir
    Task<CheckoutSession> InitializeCheckoutAsync(CheckoutRequest request);

    // Sonuç callback'te gelen veriden değil, her zaman sağlayıcıdan sorgulanır
    Task<CheckoutResult> RetrieveCheckoutAsync(string token);

    // Gerçek bir sağlayıcıda OrderId idempotency anahtarı olarak gönderilmeli: DB commit'i başarısız olup mesaj
    // yeniden işlenirse aynı iade ikinci kez yapılmamalı.
    Task<(bool IsSuccess, string FailReason)> RefundPaymentAsync(int orderId, string paymentToken, decimal amount);
}

public record CheckoutRequest(
    int OrderId,
    string BuyerId,
    string BuyerEmail,
    AddressMessage ShippingAddress,
    decimal TotalPrice,
    IReadOnlyList<OrderItemMessage> Items);

public record CheckoutSession(bool IsSuccess, string Token, string PaymentPageUrl, string FailReason);

public enum CheckoutStatus
{
    Paid,
    NotPaid,
    // Sağlayıcıdan net cevap alınamadı (sistem hatası vb.): ödeme yapılmış olabilir, karar verilmez
    Unknown
}

public record CheckoutResult(CheckoutStatus Status, string FailReason);
