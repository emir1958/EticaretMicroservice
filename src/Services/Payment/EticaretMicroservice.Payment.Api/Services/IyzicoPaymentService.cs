using System.Globalization;
using Iyzipay.Model;
using Iyzipay.Model.V2.Transaction;
using Iyzipay.Request;
using Iyzipay.Request.V2;
using Microsoft.Extensions.Options;
using IyzicoAddress = Iyzipay.Model.Address;
using IyzicoClientOptions = Iyzipay.Options;

namespace EticaretMicroservice.Payment.Api.Services;

public class IyzicoPaymentService : IPaymentService
{
    // Sandbox için sabit: canlıda TC kimlik no kullanıcıdan, IP ise siparişi veren istekten alınmalı
    private const string SandboxIdentityNumber = "11111111111";
    private const string SandboxBuyerIp = "85.34.78.112";
    private const string Country = "Turkey";
    // Ödenmemiş (ya da ödemesi henüz yapılmamış) form sorgulandığında dönen hata
    private const string NoPaymentForTokenErrorCode = "5122";

    private readonly IyzicoClientOptions _client;
    private readonly PaymentOptions _payment;

    public IyzicoPaymentService(IOptions<IyzicoOptions> iyzico, IOptions<PaymentOptions> payment)
    {
        _client = new IyzicoClientOptions
        {
            ApiKey = iyzico.Value.ApiKey,
            SecretKey = iyzico.Value.SecretKey,
            BaseUrl = iyzico.Value.BaseUrl
        };
        _payment = payment.Value;
    }

    public async Task<CheckoutSession> InitializeCheckoutAsync(CheckoutRequest request)
    {
        var address = request.ShippingAddress;
        var addressText = $"{address.Street} {address.Line} {address.District}".Trim();
        var (name, surname) = SplitName(address.ContactName);
        var price = FormatPrice(request.TotalPrice);

        var iyzicoAddress = new IyzicoAddress
        {
            ContactName = address.ContactName,
            City = address.City,
            Country = Country,
            Description = addressText,
            ZipCode = address.ZipCode
        };

        var form = await CheckoutFormInitialize.Create(new CreateCheckoutFormInitializeRequest
        {
            Locale = Locale.TR.ToString(),
            ConversationId = request.OrderId.ToString(),
            Price = price,
            PaidPrice = price,
            Currency = Currency.TRY.ToString(),
            BasketId = request.OrderId.ToString(),
            PaymentGroup = PaymentGroup.PRODUCT.ToString(),
            CallbackUrl = _payment.CallbackUrl(request.OrderId),
            EnabledInstallments = new List<int> { 1 },
            Buyer = new Buyer
            {
                Id = request.BuyerId,
                Name = name,
                Surname = surname,
                Email = request.BuyerEmail,
                GsmNumber = address.Phone,
                IdentityNumber = SandboxIdentityNumber,
                RegistrationAddress = addressText,
                City = address.City,
                Country = Country,
                ZipCode = address.ZipCode,
                Ip = SandboxBuyerIp
            },
            ShippingAddress = iyzicoAddress,
            BillingAddress = iyzicoAddress,
            // iyzico, kalemlerin toplamının Price ile birebir aynı olmasını ister
            BasketItems = request.Items.Select(item => new BasketItem
            {
                Id = item.ProductId,
                Name = item.ProductName,
                Category1 = "Genel",
                ItemType = BasketItemType.PHYSICAL.ToString(),
                Price = FormatPrice(item.Price * item.Quantity - item.DiscountAmount)
            }).ToList()
        }, _client);

        return IsSuccess(form.Status)
            ? new CheckoutSession(true, form.Token, form.PaymentPageUrl, string.Empty)
            : new CheckoutSession(false, string.Empty, string.Empty, form.ErrorMessage ?? "Ödeme formu başlatılamadı.");
    }

    public async Task<CheckoutResult> RetrieveCheckoutAsync(string token)
    {
        var form = await CheckoutForm.Retrieve(new RetrieveCheckoutFormRequest
        {
            Locale = Locale.TR.ToString(),
            Token = token
        }, _client);

        if (IsSuccess(form.Status))
        {
            return IsSuccess(form.PaymentStatus)
                ? new CheckoutResult(CheckoutStatus.Paid, string.Empty)
                : new CheckoutResult(CheckoutStatus.NotPaid, form.ErrorMessage ?? "Ödeme tamamlanamadı.");
        }

        // Yalnızca "bu token için ödeme yok" cevabı kesin sonuçtur; diğer hatalarda ödeme yapılmış olabilir
        return form.ErrorCode == NoPaymentForTokenErrorCode
            ? new CheckoutResult(CheckoutStatus.NotPaid, "Ödeme tamamlanmadı.")
            : new CheckoutResult(CheckoutStatus.Unknown, form.ErrorMessage ?? "Ödeme sonucu alınamadı.");
    }

    // Önce Cancel: ödemenin tamamını geri alır ama yalnızca gün sonu mutabakatından önce geçerlidir.
    // Başarısız olursa tutar bazlı Refund denenir; sağlayıcı ödenenden fazlasını iade etmediği için para iki kez dönmez.
    public async Task<(bool IsSuccess, string FailReason)> RefundPaymentAsync(int orderId, string paymentToken, decimal amount)
    {
        var form = await CheckoutForm.Retrieve(new RetrieveCheckoutFormRequest
        {
            Locale = Locale.TR.ToString(),
            Token = paymentToken
        }, _client);

        if (!IsSuccess(form.Status) || string.IsNullOrEmpty(form.PaymentId))
        {
            return (false, form.ErrorMessage ?? "İade edilecek ödeme bulunamadı.");
        }

        var cancel = await Cancel.Create(new CreateCancelRequest
        {
            Locale = Locale.TR.ToString(),
            ConversationId = orderId.ToString(),
            PaymentId = form.PaymentId,
            Ip = SandboxBuyerIp
        }, _client);

        if (IsSuccess(cancel.Status))
        {
            return (true, string.Empty);
        }

        var refund = await Refund.CreateAmountBasedRefundRequest(new CreateAmountBasedRefundRequest
        {
            Locale = Locale.TR.ToString(),
            ConversationId = orderId.ToString(),
            PaymentId = form.PaymentId,
            Price = FormatPrice(amount),
            Ip = SandboxBuyerIp
        }, _client);

        if (IsSuccess(refund.Status) || IsAlreadyRefunded(form.PaymentId))
            return (true, string.Empty);

        return (false, $"İptal: {cancel.ErrorMessage}; iade: {refund.ErrorMessage}");
    }

    // Önceki denemede iade yapılıp DB'ye yazılamadıysa iyzico ikinci isteği reddeder; para zaten dönmüştür.
    // Sorgu başarısızsa false döner: karar verilmez, mesaj yeniden denenir.
    private bool IsAlreadyRefunded(string paymentId)
    {
        var detail = TransactionDetail.Retrieve(new RetrieveTransactionDetailRequest
        {
            Locale = Locale.TR.ToString(),
            PaymentId = paymentId
        }, _client);

        return IsSuccess(detail.Status)
            && detail.Payments is { Count: > 0 }
            && detail.Payments.All(p => p.PaymentRefundStatus == "TOTALLY_REFUNDED");
    }

    private static bool IsSuccess(string status) =>
        string.Equals(status, Status.SUCCESS.ToString(), StringComparison.OrdinalIgnoreCase);

    private static string FormatPrice(decimal amount) => amount.ToString("0.00", CultureInfo.InvariantCulture);

    private static (string Name, string Surname) SplitName(string contactName)
    {
        var trimmed = contactName.Trim();
        var lastSpace = trimmed.LastIndexOf(' ');

        return lastSpace > 0
            ? (trimmed[..lastSpace], trimmed[(lastSpace + 1)..])
            : (trimmed, trimmed);
    }
}
