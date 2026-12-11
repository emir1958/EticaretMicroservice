using EticaretMicroservice.Basket.Api.Services;

namespace EticaretMicroservice.Basket.IntegrationTests.Infrastructure;

// Varsayılan durum "katalog erişilemiyor": mevcut sepet testleri katalog çağrısından etkilenmez.
// Bir test Serve ile katalog cevabını belirler; işi bitince Reset çağırmalıdır (fixture paylaşılır).
public sealed class FakeCatalogClient : ICatalogClient
{
    private IReadOnlyDictionary<string, CatalogProductSnapshot>? _products;

    public void Serve(params CatalogProductSnapshot[] products) =>
        _products = products.ToDictionary(p => p.Id, StringComparer.Ordinal);

    public void Reset() => _products = null;

    public Task<IReadOnlyDictionary<string, CatalogProductSnapshot>?> GetProductsAsync(
        IReadOnlyCollection<string> productIds,
        CancellationToken cancellationToken) => Task.FromResult(_products);
}
