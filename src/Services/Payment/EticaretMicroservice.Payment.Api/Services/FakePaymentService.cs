using Microsoft.Extensions.Options;

namespace EticaretMicroservice.Payment.Api.Services;

// Yerel geliştirme: iyzico yerine Payment'ın kendi test sayfası açılır ve ödeme başarılı sayılır
public class FakePaymentService : IPaymentService
{
    private readonly PaymentOptions _options;

    public FakePaymentService(IOptions<PaymentOptions> options)
    {
        _options = options.Value;
    }

    public Task<CheckoutSession> InitializeCheckoutAsync(CheckoutRequest request)
    {
        if (request.TotalPrice <= 0)
        {
            return Task.FromResult(new CheckoutSession(false, string.Empty, string.Empty, "Ödeme tutarı geçersiz!"));
        }

        var token = Guid.NewGuid().ToString("N");
        var pageUrl = $"{_options.PublicBaseUrl.TrimEnd('/')}/api/payments/fake-checkout/{request.OrderId}?token={token}";

        return Task.FromResult(new CheckoutSession(true, token, pageUrl, string.Empty));
    }

    public Task<CheckoutResult> RetrieveCheckoutAsync(string token) =>
        Task.FromResult(new CheckoutResult(CheckoutStatus.Paid, string.Empty));

    // Simülasyon: daha önce başarıyla çekilmiş bir ödemenin iadesi her zaman kabul edilir
    public Task<(bool IsSuccess, string FailReason)> RefundPaymentAsync(int orderId, string paymentToken, decimal amount)
    {
        if (amount <= 0)
        {
            return Task.FromResult((false, "İade tutarı geçersiz!"));
        }

        return Task.FromResult((true, string.Empty));
    }
}
