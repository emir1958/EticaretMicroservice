using System.Text.Encodings.Web;
using EticaretMicroservice.Payment.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace EticaretMicroservice.Payment.Api.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly CheckoutCompletionService _completionService;
    private readonly PaymentOptions _options;

    public PaymentsController(
        IPaymentService paymentService,
        CheckoutCompletionService completionService,
        IOptions<PaymentOptions> options)
    {
        _paymentService = paymentService;
        _completionService = completionService;
        _options = options.Value;
    }

    // Ödeme sayfası işini bitirince kullanıcının tarayıcısı token ile buraya POST edilir.
    // Gelen veriye güvenilmez: token'ın bu siparişe ait olduğu DB'den, sonucun kendisi sağlayıcıdan doğrulanır.
    [HttpPost("callback/{orderId:int}")]
    public async Task<IActionResult> Callback(int orderId, [FromForm] string token, CancellationToken cancellationToken)
    {
        // Sorgu salt okunurdur; dış servis beklenirken satır kilidi tutulmasın diye kayıttan önce yapılır
        var result = await _paymentService.RetrieveCheckoutAsync(token);

        await _completionService.CompleteAsync(orderId, token, result, cancellationToken);

        return Redirect(OrderPageUrl(orderId));
    }

    // Yalnızca Fake sağlayıcıda: iyzico'nun ödeme sayfasının yerini tutar ve callback'e aynı şekilde POST eder
    [HttpGet("fake-checkout/{orderId:int}")]
    public IActionResult FakeCheckout(int orderId, [FromQuery] string token)
    {
        if (_paymentService is not FakePaymentService)
        {
            return NotFound();
        }

        var encodedToken = HtmlEncoder.Default.Encode(token);
        var html = $"""
            <!DOCTYPE html>
            <html lang="tr">
            <head><meta charset="utf-8"><title>Test ödeme sayfası</title></head>
            <body style="font-family: sans-serif; max-width: 420px; margin: 80px auto; text-align: center">
              <h2>Test ödeme sayfası</h2>
              <p>Sipariş #{orderId}. Bu sayfa yalnızca yerel geliştirme içindir, gerçek ödeme alınmaz.</p>
              <form method="post" action="/api/payments/callback/{orderId}">
                <input type="hidden" name="token" value="{encodedToken}">
                <button type="submit" style="padding: 10px 24px; font-size: 16px">Ödemeyi tamamla</button>
              </form>
            </body>
            </html>
            """;

        return Content(html, "text/html; charset=utf-8");
    }

    private string OrderPageUrl(int orderId) => $"{_options.FrontendUrl.TrimEnd('/')}/orders/{orderId}";
}
