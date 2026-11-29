namespace EticaretMicroservice.Payment.Api.Services;

public class PaymentOptions
{
    public const string SectionName = "Payment";

    // "Iyzico" ya da "Fake" (yerel geliştirme, harici sağlayıcı gerekmez)
    public string Provider { get; set; } = "Fake";

    // Tarayıcının Payment'a ulaştığı adres (gateway). Callback ve fake ödeme sayfası buradan üretilir.
    public string PublicBaseUrl { get; set; } = string.Empty;

    // Ödeme bitince kullanıcının döneceği frontend adresi
    public string FrontendUrl { get; set; } = string.Empty;

    // Bekleyen ödeme bu süreden sonra sağlayıcıya sorulur (normalde sonuç callback ile çok daha önce gelir)
    public TimeSpan ReconcileAfter { get; set; } = TimeSpan.FromMinutes(2);

    // Ödeme sayfası artık kullanılamaz (iyzico formu 30 dk geçerli): ödenmediği kesinse ödeme başarısız sayılır
    public TimeSpan AbandonAfter { get; set; } = TimeSpan.FromMinutes(35);

    public string CallbackUrl(int orderId) => $"{PublicBaseUrl.TrimEnd('/')}/api/payments/callback/{orderId}";
}

public class IyzicoOptions
{
    public const string SectionName = "Iyzico";

    public string ApiKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
}
