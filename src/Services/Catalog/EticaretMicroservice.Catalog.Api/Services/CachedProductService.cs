using System.Text.Json;
using EticaretMicroservice.Catalog.Api.Dtos;
using EticaretMicroservice.Catalog.Api.Models;
using Microsoft.Extensions.Caching.Hybrid;

namespace EticaretMicroservice.Catalog.Api.Services;

// Decorator: ProductService'i (Mongo) sarar. Okumalar HybridCache'ten (bellek + Redis) döner, yazmalar Mongo'ya gider.
public sealed class CachedProductService(IProductService inner, HybridCache cache) : IProductService
{
    // Tüm ürün okumaları bu etiketle kaydedilir; herhangi bir yazma tek çağrıyla hepsini geçersiz kılar.
    // Ürün sayısı küçük ve yazmalar seyrek olduğu için seçici (ürün bazlı) invalidation'a gerek yok.
    private const string CatalogTag = "catalog";

    private static readonly HybridCacheEntryOptions ReadOptions = new()
    {
        Expiration = TimeSpan.FromMinutes(5),
        LocalCacheExpiration = TimeSpan.FromMinutes(1)
    };

    // Admin ekranı tam liste ister; sayfalama yok, önbelleğe alınmaz
    public Task<IEnumerable<Product>> GetAllAsync() => inner.GetAllAsync();

    public Task<PagedProductsDto> SearchAsync(ProductQuery query, CancellationToken cancellationToken) =>
        cache.GetOrCreateAsync(
            $"search:{JsonSerializer.Serialize(query)}",
            async token => await inner.SearchAsync(query, token),
            ReadOptions,
            [CatalogTag],
            cancellationToken).AsTask();

    public Task<IReadOnlyList<CategorySummaryDto>> GetCategoriesAsync(ProductFilter filter, CancellationToken cancellationToken) =>
        cache.GetOrCreateAsync(
            $"categories:{JsonSerializer.Serialize(filter)}",
            async token => await inner.GetCategoriesAsync(filter, token),
            ReadOptions,
            [CatalogTag],
            cancellationToken).AsTask();

    // Sepet tazelemesi her çağrıda güncel fiyat ister; bu yüzden önbelleğe alınmaz
    public Task<IReadOnlyList<Product>> GetByIdsAsync(string[] ids, CancellationToken cancellationToken) =>
        inner.GetByIdsAsync(ids, cancellationToken);

    public Task<Product?> GetByIdAsync(string id) =>
        cache.GetOrCreateAsync(
            $"product:{id}",
            async token => await inner.GetByIdAsync(id),
            ReadOptions,
            [CatalogTag]).AsTask();

    public async Task<Product> CreateAsync(Product product)
    {
        var created = await inner.CreateAsync(product);
        await cache.RemoveByTagAsync(CatalogTag);
        return created;
    }

    public async Task<bool> UpdateAsync(Product product)
    {
        var updated = await inner.UpdateAsync(product);
        await cache.RemoveByTagAsync(CatalogTag);
        return updated;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var deleted = await inner.DeleteAsync(id);
        await cache.RemoveByTagAsync(CatalogTag);
        return deleted;
    }

    // Her stok değişiminde değil, yalnızca ürün mağazada görünür/gizli olduğunda geçersiz kılınır:
    // sipariş akışında stok sürekli değişir, her seferinde tüm önbelleği boşaltmak önbelleği anlamsız kılar
    public async Task<bool> ApplyStockAsync(string productId, int availableStock, long version, CancellationToken cancellationToken)
    {
        var visibilityChanged = await inner.ApplyStockAsync(productId, availableStock, version, cancellationToken);
        if (visibilityChanged)
            await cache.RemoveByTagAsync(CatalogTag, cancellationToken);
        return visibilityChanged;
    }
}
