using System.Net;
using System.Net.Http.Json;
using EticaretMicroservice.Catalog.Api.Dtos;
using EticaretMicroservice.Catalog.Api.Models;
using EticaretMicroservice.Catalog.IntegrationTests.Infrastructure;
using FluentAssertions;
using MongoDB.Driver;
using static EticaretMicroservice.Catalog.IntegrationTests.Infrastructure.CatalogApi;

namespace EticaretMicroservice.Catalog.IntegrationTests;

// Stock'tan gelen StockChangedEvent ile beslenen okuma kopyası: mağaza stokta olmayanı göstermez
[Collection(CatalogMongoCollection.Name)]
public class ProductStockTests : IAsyncLifetime
{
    private readonly CatalogApi _api;

    public ProductStockTests(CatalogMongoFixture mongo) => _api = mongo.CreateApi();

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _api.DisposeAsync().AsTask();

    [Fact]
    public async Task Storefront_HidesProductsWithoutStock_ButAdminListAndDetailStillReturnThem()
    {
        var soldOut = NewProduct("Tükenmiş", 100, "Ev");
        soldOut.AvailableStock = 0;
        // Stok olayı hiç gelmemiş ürün (ör. yeni oluşturuldu ya da geçiş henüz yapılmadı)
        var neverReported = NewProduct("Yeni", 100, "Ev");
        neverReported.AvailableStock = 0;
        neverReported.StockVersion = null;
        var seeded = await _api.SeedAsync(NewProduct("Stoklu", 100, "Ev"), soldOut, neverReported);
        var client = _api.CreateClient(role: null);

        (await SearchNamesAsync(client)).Should().Equal("Stoklu");
        var categories = await ReadAsync<List<CategorySummaryDto>>(await client.GetAsync("/api/products/categories"));
        categories.Select(c => (c.Name, c.Count)).Should().Equal(("Ev", 1));

        (await ReadAsync<List<Product>>(await client.GetAsync("/api/products"))).Should().HaveCount(3);
        (await client.GetAsync($"/api/products/{seeded[1].Id}")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // Sonuç önbellekteyken bile görünürlük değişince liste hemen güncellenmeli (TTL beklenmez)
    [Fact]
    public async Task StockEvent_TogglesVisibility_EvenWhenSearchIsCached()
    {
        var product = NewProduct("Masa", 1000);
        product.AvailableStock = 0;
        var id = (await _api.SeedAsync(product))[0].Id!;
        var client = _api.CreateClient(role: null);

        (await SearchNamesAsync(client)).Should().BeEmpty();

        await _api.PublishStockChangedAsync(id, availableStock: 3, version: 2);
        (await SearchNamesAsync(client)).Should().Equal("Masa");

        await _api.PublishStockChangedAsync(id, availableStock: 0, version: 3);
        (await SearchNamesAsync(client)).Should().BeEmpty();
    }

    // Mesajlar sırasız işlenebilir: eski sürüm, daha yeni değeri ezmemeli
    [Fact]
    public async Task StockEvent_WithOlderVersion_IsIgnored()
    {
        var product = NewProduct("Masa", 1000);
        product.AvailableStock = 0;
        product.StockVersion = 5;
        var id = (await _api.SeedAsync(product))[0].Id!;

        await _api.PublishStockChangedAsync(id, availableStock: 10, version: 4);
        (await StoredAsync(id)).Should().Match<Product>(p => p.AvailableStock == 0 && p.StockVersion == 5);

        await _api.PublishStockChangedAsync(id, availableStock: 10, version: 6);
        (await StoredAsync(id)).Should().Match<Product>(p => p.AvailableStock == 10 && p.StockVersion == 6);
    }

    // Stok alanlarının sahibi Stock olayları; admin ürün güncellemesi onları geri yazmamalı
    [Fact]
    public async Task Update_KeepsStockFields()
    {
        var product = (await _api.SeedAsync(NewProduct("Masa", 1000)))[0];
        await _api.PublishStockChangedAsync(product.Id!, availableStock: 7, version: 9);

        var response = await _api.CreateClient("Admin").PutAsJsonAsync($"/api/products/{product.Id}",
            new UpdateProductDto { Name = "Sandalye", Description = "", Price = 800 });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await StoredAsync(product.Id!)).Should().Match<Product>(p =>
            p.Name == "Sandalye" && p.AvailableStock == 7 && p.StockVersion == 9);
    }

    // Stock'a elle girilen, Catalog'da olamayacak id'ler retry/dead-letter döngüsüne sokulmamalı
    [Theory]
    [InlineData("not-an-object-id")]
    [InlineData("507f1f77bcf86cd799439011")]
    public async Task StockEvent_ForInvalidOrUnknownProduct_IsIgnored(string productId)
    {
        await _api.PublishStockChangedAsync(productId, availableStock: 5, version: 1);

        (await _api.Products.CountDocumentsAsync(FilterDefinition<Product>.Empty)).Should().Be(0);
    }

    private Task<Product> StoredAsync(string id) => _api.Products.Find(p => p.Id == id).FirstAsync();

    private static async Task<List<string>> SearchNamesAsync(HttpClient client) =>
        (await ReadAsync<PagedProductsDto>(await client.GetAsync("/api/products/search")))
            .Items.Select(p => p.Name).ToList();
}
