using System.Net;
using System.Text;
using EticaretMicroservice.Payment.Api.Services;
using FluentAssertions;
using Microsoft.Extensions.Options;

namespace EticaretMicroservice.Payment.IntegrationTests;

// İade iyzico'da yapılmış ama servis DB'ye yazamadan çökmüşse, tekrar gelen komutta iyzico iptali de iadeyi de reddeder.
// iyzico yerine yerel bir HTTP sunucusu cevap verir.
public sealed class IyzicoRefundTests : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly string _baseUrl;
    private string _detailResponse = string.Empty;

    public IyzicoRefundTests()
    {
        var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        _baseUrl = $"http://localhost:{((IPEndPoint)probe.LocalEndpoint).Port}";
        probe.Stop();

        _listener.Prefixes.Add(_baseUrl + "/");
        _listener.Start();
        _ = ServeAsync();
    }

    [Theory]
    [InlineData("""{"status":"success","payments":[{"paymentRefundStatus":"TOTALLY_REFUNDED"}]}""", true)]
    [InlineData("""{"status":"success","payments":[{"paymentRefundStatus":"NOT_REFUNDED"}]}""", false)]
    [InlineData("""{"status":"success","payments":[{"paymentRefundStatus":"PARTIALLY_REFUNDED"}]}""", false)]
    [InlineData("""{"status":"failure","errorMessage":"sistem hatası"}""", false)]
    public async Task Refund_WhenCancelAndRefundAreRejected_SucceedsOnlyIfAlreadyFullyRefunded(string detail, bool expected)
    {
        _detailResponse = detail;
        var service = new IyzicoPaymentService(
            Options.Create(new IyzicoOptions { ApiKey = "test", SecretKey = "test", BaseUrl = _baseUrl }),
            Options.Create(new PaymentOptions()));

        var (isSuccess, failReason) = await service.RefundPaymentAsync(1, "token", 100m);

        isSuccess.Should().Be(expected, failReason);
    }

    private async Task ServeAsync()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception e) when (e is HttpListenerException or ObjectDisposedException)
            {
                return;
            }

            var path = context.Request.Url!.AbsolutePath;
            var body = path.Contains("/checkoutform/") ? """{"status":"success","paymentId":"123"}"""
                : path.Contains("/reporting/") ? _detailResponse
                : """{"status":"failure","errorMessage":"reddedildi"}""";

            var bytes = Encoding.UTF8.GetBytes(body);
            context.Response.ContentType = "application/json";
            await context.Response.OutputStream.WriteAsync(bytes);
            context.Response.Close();
        }
    }

    public void Dispose() => _listener.Close();
}
