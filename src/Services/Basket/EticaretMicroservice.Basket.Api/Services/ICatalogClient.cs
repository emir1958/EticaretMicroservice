namespace EticaretMicroservice.Basket.Api.Services;

public record CatalogProductSnapshot(string Id, string Name, decimal Price, string ImageUrl);

public interface ICatalogClient
{
    // Katalog ulaşılamazsa null döner; çağıran son bilinen sepet verisiyle devam eder.
    // Dönen sözlükte olmayan ürünler katalogdan silinmiş demektir.
    Task<IReadOnlyDictionary<string, CatalogProductSnapshot>?> GetProductsAsync(
        IReadOnlyCollection<string> productIds,
        CancellationToken cancellationToken);
}
