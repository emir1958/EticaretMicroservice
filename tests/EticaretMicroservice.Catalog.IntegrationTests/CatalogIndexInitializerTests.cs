using EticaretMicroservice.Catalog.Api.Dtos;
using EticaretMicroservice.Catalog.Api.Models;
using EticaretMicroservice.Catalog.IntegrationTests.Infrastructure;
using FluentAssertions;
using MongoDB.Driver;
using static EticaretMicroservice.Catalog.IntegrationTests.Infrastructure.CatalogApi;

namespace EticaretMicroservice.Catalog.IntegrationTests;

// Açılışta index'ler oluşur ve arama alanları eklenmeden önce kaydedilmiş ürünler doldurulur
[Collection(CatalogMongoCollection.Name)]
public class CatalogIndexInitializerTests
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(20);

    private readonly CatalogMongoFixture _mongo;

    public CatalogIndexInitializerTests(CatalogMongoFixture mongo) => _mongo = mongo;

    [Fact]
    public async Task Startup_BackfillsSearchFieldsOfLegacyProducts()
    {
        await using var api = _mongo.CreateApi();
        await InsertLegacyAsync(api, NewProduct("Kırmızı Şemsiye", 800, "Aksesuar", compareAtPrice: 1000, description: "Rüzgâra dayanıklı"));

        var client = api.CreateClient(role: null);
        await WaitUntilBackfilledAsync(api);

        var umbrella = await api.Products.Find(p => p.Name == "Kırmızı Şemsiye").SingleAsync();
        umbrella.SearchText.Should().Be("kirmizi semsiye aksesuar ruzgâra dayanikli");
        umbrella.DiscountPercent.Should().Be(20);

        var result = await ReadAsync<PagedProductsDto>(await client.GetAsync("/api/products/search?q=semsiye"));
        result.Items.Select(p => p.Name).Should().Equal("Kırmızı Şemsiye");
    }

    // Backfill her açılışta çalışır; alanları zaten olan ürünlere (ör. açılış sırasında admin'in kaydettiği) dokunmamalı
    [Fact]
    public async Task Startup_DoesNotOverwriteProductsThatAlreadyHaveSearchFields()
    {
        await using var api = _mongo.CreateApi();
        var current = NewProduct("Lamba", 100);
        current.SearchText = "elle yazilmis";
        await api.Products.InsertOneAsync(current);
        await InsertLegacyAsync(api, NewProduct("Defter", 20));

        api.CreateClient(role: null);
        await WaitUntilBackfilledAsync(api);

        (await api.Products.Find(p => p.Name == "Lamba").SingleAsync()).SearchText.Should().Be("elle yazilmis");
    }

    [Fact]
    public async Task Startup_CreatesFilterIndexes()
    {
        await using var api = _mongo.CreateApi();
        api.CreateClient(role: null);

        await WaitUntilAsync(async () => (await GetIndexNamesAsync(api)).Count == 3);

        (await GetIndexNamesAsync(api)).Should().BeEquivalentTo("_id_", "Category_1_Price_1", "Price_1");
    }

    // Arama alanları eklenmeden önceki şema: belge SearchText ve DiscountPercent alanlarını hiç içermez
    private static async Task InsertLegacyAsync(CatalogApi api, Product product)
    {
        await api.Products.InsertOneAsync(product);
        await api.Products.UpdateOneAsync(p => p.Id == product.Id,
            Builders<Product>.Update.Unset(p => p.SearchText).Unset(p => p.DiscountPercent));
    }

    private static Task WaitUntilBackfilledAsync(CatalogApi api) =>
        WaitUntilAsync(async () =>
            await api.Products.CountDocumentsAsync(Builders<Product>.Filter.Exists(p => p.SearchText, false)) == 0);

    private static async Task<List<string>> GetIndexNamesAsync(CatalogApi api) =>
        (await (await api.RawProducts.Indexes.ListAsync()).ToListAsync()).Select(i => i["name"].AsString).ToList();

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        var deadline = DateTime.UtcNow + WaitTimeout;
        while (!await condition())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException("Açılış işi beklenen sürede tamamlanmadı.");
            await Task.Delay(100);
        }
    }
}
