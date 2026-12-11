using System.Net;
using EticaretMicroservice.Catalog.Api.Models;
using EticaretMicroservice.Catalog.IntegrationTests.Infrastructure;
using FluentAssertions;
using MongoDB.Bson;
using static EticaretMicroservice.Catalog.IntegrationTests.Infrastructure.CatalogApi;

namespace EticaretMicroservice.Catalog.IntegrationTests;

// Sepet tazelemesi için batch uç noktası: silinmiş (bulunmayan) ürünler sonuçta yer almaz
[Collection(CatalogMongoCollection.Name)]
public class ProductByIdsTests : IAsyncLifetime
{
    private readonly CatalogApi _api;

    public ProductByIdsTests(CatalogMongoFixture mongo) => _api = mongo.CreateApi();

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _api.DisposeAsync().AsTask();

    [Fact]
    public async Task GetByIds_ReturnsOnlyExistingProducts()
    {
        var seeded = await _api.SeedAsync(NewProduct("Masa", 1000), NewProduct("Sandalye", 500));
        var missingId = ObjectId.GenerateNewId().ToString();
        var client = _api.CreateClient(role: null);

        var response = await client.GetAsync($"/api/products/by-ids?ids={seeded[0].Id},{missingId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var products = await ReadAsync<List<Product>>(response);
        products.Select(p => p.Id).Should().Equal(seeded[0].Id);
    }

    [Fact]
    public async Task GetByIds_IgnoresInvalidObjectIds()
    {
        var seeded = await _api.SeedAsync(NewProduct("Masa", 1000));
        var client = _api.CreateClient(role: null);

        var response = await client.GetAsync($"/api/products/by-ids?ids=not-an-id,{seeded[0].Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var products = await ReadAsync<List<Product>>(response);
        products.Select(p => p.Id).Should().Equal(seeded[0].Id);
    }

    [Fact]
    public async Task GetByIds_MoreThanLimit_ReturnsBadRequest()
    {
        var client = _api.CreateClient(role: null);
        var ids = string.Join(",", Enumerable.Range(0, 101).Select(_ => ObjectId.GenerateNewId().ToString()));

        var response = await client.GetAsync($"/api/products/by-ids?ids={ids}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
