using System.Net.Http.Json;
using Microsoft.Extensions.Logging;

namespace EticaretMicroservice.Basket.Api.Services;

public class CatalogClient(HttpClient httpClient, ILogger<CatalogClient> logger) : ICatalogClient
{
    public async Task<IReadOnlyDictionary<string, CatalogProductSnapshot>?> GetProductsAsync(
        IReadOnlyCollection<string> productIds,
        CancellationToken cancellationToken)
    {
        if (productIds.Count == 0)
            return new Dictionary<string, CatalogProductSnapshot>();

        try
        {
            var query = string.Join(",", productIds.Select(Uri.EscapeDataString));
            var products = await httpClient.GetFromJsonAsync<List<CatalogProductSnapshot>>(
                $"/api/products/by-ids?ids={query}", cancellationToken);

            return (products ?? []).ToDictionary(p => p.Id, StringComparer.Ordinal);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            // Retry'lar tükendi, circuit açık veya zaman aşımı: sepet kullanıcıya eski haliyle gösterilir
            logger.LogWarning(ex, "Catalog API'den sepet ürünleri alınamadı; son bilinen sepet kullanılacak.");
            return null;
        }
    }
}
