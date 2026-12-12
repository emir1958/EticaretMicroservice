using System.Net;
using System.Net.Http.Json;
using EticaretMicroservice.Catalog.Api.Dtos;
using EticaretMicroservice.Catalog.Api.Models;
using EticaretMicroservice.Catalog.IntegrationTests.Infrastructure;
using FluentAssertions;
using MongoDB.Bson;
using static EticaretMicroservice.Catalog.IntegrationTests.Infrastructure.CatalogApi;

namespace EticaretMicroservice.Catalog.IntegrationTests;

// Okumalar HybridCache'ten döner; yazmalar önbelleği geçersiz kılmalı. Her test kendi Mongo ve Redis önekinde çalışır.
[Collection(CatalogMongoCollection.Name)]
public class ProductCachingTests : IAsyncLifetime
{
    private readonly CatalogApi _api;

    public ProductCachingTests(CatalogMongoFixture mongo) => _api = mongo.CreateApi();

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _api.DisposeAsync().AsTask();

    // Mongo'ya doğrudan eklenen ürün, önbellek dolduktan sonra görünmemeli: ikinci okuma önbellekten gelir
    [Fact]
    public async Task Search_SecondRead_IsServedFromCache()
    {
        await _api.SeedAsync(NewProduct("Masa", 1000));
        var client = _api.CreateClient(role: null);
        await ReadAsync<PagedProductsDto>(await client.GetAsync("/api/products/search"));

        var sneaky = NewProduct("Sandalye", 500);
        sneaky.Id = ObjectId.GenerateNewId().ToString();
        await _api.Products.InsertOneAsync(sneaky);

        var cached = await ReadAsync<PagedProductsDto>(await client.GetAsync("/api/products/search"));
        cached.Items.Select(p => p.Name).Should().Equal("Masa");
    }

    // Admin ürün eklediğinde ürün, Stock'tan stok olayı gelince (stok kaydı oluşunca) mağazada görünür; liste önbellekten eskimiş gelmemeli
    [Fact]
    public async Task Search_AfterCreateAndStockEvent_ReturnsNewProduct()
    {
        await _api.SeedAsync(NewProduct("Masa", 1000));
        var admin = _api.CreateClient("Admin");
        await ReadAsync<PagedProductsDto>(await admin.GetAsync("/api/products/search"));

        var created = await ReadAsync<Product>(await admin.PostAsJsonAsync("/api/products",
            new CreateProductDto { Name = "Sandalye", Description = "", Price = 500, InitialStock = 5 }));
        await _api.PublishStockChangedAsync(created.Id!, availableStock: 5, version: 0);

        var after = await ReadAsync<PagedProductsDto>(await admin.GetAsync("/api/products/search"));
        after.Items.Select(p => p.Name).Should().Contain("Sandalye");
    }

    [Fact]
    public async Task GetById_AfterUpdate_ReturnsFreshProduct()
    {
        var product = (await _api.SeedAsync(NewProduct("Masa", 1000)))[0];
        var admin = _api.CreateClient("Admin");
        await ReadAsync<Product>(await admin.GetAsync($"/api/products/{product.Id}"));

        var response = await admin.PutAsJsonAsync($"/api/products/{product.Id}",
            new UpdateProductDto { Name = "Sandalye", Description = "", Price = 800 });
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var fresh = await ReadAsync<Product>(await admin.GetAsync($"/api/products/{product.Id}"));
        fresh.Name.Should().Be("Sandalye");
    }

    [Fact]
    public async Task GetById_AfterDelete_ReturnsNotFound()
    {
        var product = (await _api.SeedAsync(NewProduct("Masa", 1000)))[0];
        var admin = _api.CreateClient("Admin");
        await ReadAsync<Product>(await admin.GetAsync($"/api/products/{product.Id}"));

        await admin.DeleteAsync($"/api/products/{product.Id}");

        var response = await admin.GetAsync($"/api/products/{product.Id}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Categories_AfterCreate_IncludeNewCategory()
    {
        await _api.SeedAsync(NewProduct("Masa", 1000, category: "Ev"));
        var admin = _api.CreateClient("Admin");
        await ReadAsync<List<CategorySummaryDto>>(await admin.GetAsync("/api/products/categories"));

        var created = await ReadAsync<Product>(await admin.PostAsJsonAsync("/api/products",
            new CreateProductDto { Name = "Tencere", Description = "", Price = 300, Category = "Mutfak", InitialStock = 5 }));
        await _api.PublishStockChangedAsync(created.Id!, availableStock: 5, version: 0);

        var after = await ReadAsync<List<CategorySummaryDto>>(await admin.GetAsync("/api/products/categories"));
        after.Select(c => c.Name).Should().Contain("Mutfak");
    }
}
