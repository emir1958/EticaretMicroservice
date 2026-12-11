using System.Text.Json;
using EticaretMicroservice.Basket.Api.Models;
using Microsoft.Extensions.Caching.Distributed;

namespace EticaretMicroservice.Basket.Api.Services;

public class BasketService : IBasketService
{
    private readonly IDistributedCache _redisCache;
    private readonly ICatalogClient _catalogClient;

    public BasketService(IDistributedCache redisCache, ICatalogClient catalogClient)
    {
        _redisCache = redisCache;
        _catalogClient = catalogClient;
    }

    public async Task<CustomerBasket?> GetBasketAsync(string userId)
    {
        var basketJson = await _redisCache.GetStringAsync(userId);
        if (string.IsNullOrEmpty(basketJson))
            return null;

        return JsonSerializer.Deserialize<CustomerBasket>(basketJson);
    }

    // Sepet okunurken fiyat ve adlar katalogdan tazelenir; katalogdan silinmiş ürünler çıkarılır.
    // Sonuç kaydedilmez: yazma yalnızca kullanıcı sepeti değiştirdiğinde yapılır, böylece eşzamanlı yazmalar ezilmez.
    public async Task<CustomerBasket?> GetReconciledBasketAsync(string userId, CancellationToken cancellationToken)
    {
        var basket = await GetBasketAsync(userId);
        if (basket is null || basket.Items.Count == 0)
            return basket;

        var productIds = basket.Items.Select(item => item.ProductId).Distinct().ToList();
        var catalogProducts = await _catalogClient.GetProductsAsync(productIds, cancellationToken);
        if (catalogProducts is null)
            return basket; // Katalog ulaşılamıyor: son bilinen sepet döner

        var items = new List<BasketItem>();
        foreach (var item in basket.Items)
        {
            if (!catalogProducts.TryGetValue(item.ProductId, out var product))
                continue;

            item.ProductName = product.Name;
            item.Price = product.Price;
            item.ImageUrl = product.ImageUrl;
            items.Add(item);
        }

        basket.Items = items;
        return basket;
    }

    public async Task<CustomerBasket> UpdateBasketAsync(CustomerBasket basket)
    {
        var basketJson = JsonSerializer.Serialize(basket);

        // Terk edilen sepetler Redis belleğinde süresiz kalmasın
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(30)
        };

        await _redisCache.SetStringAsync(basket.UserId, basketJson, options);

        return basket;
    }

    public async Task<bool> DeleteBasketAsync(string userId)
    {
        await _redisCache.RemoveAsync(userId);
        return true;
    }
}