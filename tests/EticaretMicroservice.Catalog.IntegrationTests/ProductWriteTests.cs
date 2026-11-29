using System.Net;
using System.Net.Http.Json;
using EticaretMicroservice.Catalog.Api.Dtos;
using EticaretMicroservice.Catalog.Api.Models;
using EticaretMicroservice.Catalog.IntegrationTests.Infrastructure;
using EticaretMicroservice.Shared.Events;
using FluentAssertions;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using static EticaretMicroservice.Catalog.IntegrationTests.Infrastructure.CatalogApi;

namespace EticaretMicroservice.Catalog.IntegrationTests;

// Admin'in ürün yazma uç noktaları: Mongo'ya ne kaydedildiği, kimin yazabildiği ve Stock'a giden event
[Collection(CatalogMongoCollection.Name)]
public class ProductWriteTests : IAsyncLifetime
{
    private readonly CatalogApi _api;

    public ProductWriteTests(CatalogMongoFixture mongo) => _api = mongo.CreateApi();

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _api.DisposeAsync().AsTask();

    [Fact]
    public async Task Create_AsAdmin_StoresSearchFieldsAndPublishesProductCreated()
    {
        var admin = _api.CreateClient("Admin");

        var response = await admin.PostAsJsonAsync("/api/products", new CreateProductDto
        {
            Name = "Işıklı Ayna",
            Description = "Banyo",
            Price = 750,
            CompareAtPrice = 1000,
            Category = "  Ev  ",
            InitialStock = 8
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await ReadAsync<Product>(response);
        response.Headers.Location!.AbsolutePath.Should().BeEquivalentTo($"/api/products/{created.Id}");

        var stored = await _api.Products.Find(p => p.Id == created.Id).SingleAsync();
        stored.Category.Should().Be("Ev");
        stored.SearchText.Should().Be("isikli ayna ev banyo");
        stored.DiscountPercent.Should().Be(25);

        var harness = _api.Services.GetRequiredService<ITestHarness>();
        (await harness.Published.Any<ProductCreatedEvent>(m =>
            m.Context.Message.ProductId == created.Id && m.Context.Message.InitialStock == 8)).Should().BeTrue();
    }

    // Satış fiyatından yüksek olmayan "liste fiyatı" indirim sayılmaz; ürün "indirimde" filtresine girmemeli
    [Fact]
    public async Task Create_WithCompareAtPriceNotAbovePrice_IsNotOnSale()
    {
        var admin = _api.CreateClient("Admin");

        var created = await ReadAsync<Product>(await admin.PostAsJsonAsync("/api/products",
            new CreateProductDto { Name = "Kupa", Description = "", Price = 100, CompareAtPrice = 100 }));

        created.CompareAtPrice.Should().BeNull();
        var onSale = await ReadAsync<PagedProductsDto>(await admin.GetAsync("/api/products/search?onSale=true"));
        onSale.Items.Should().BeEmpty();
    }

    // Ürün adı değişince eski adla bulunmamalı, yeni adla bulunmalı (SearchText güncellemede yeniden hesaplanır)
    [Fact]
    public async Task Update_RecomputesSearchFields()
    {
        var product = (await _api.SeedAsync(NewProduct("Masa", 1000)))[0];
        var admin = _api.CreateClient("Admin");

        var response = await admin.PutAsJsonAsync($"/api/products/{product.Id}", new UpdateProductDto
        {
            Name = "Sandalye",
            Description = "Ahşap",
            Price = 800,
            CompareAtPrice = 1000
        });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await SearchNamesAsync(admin, "q=masa")).Should().BeEmpty();
        (await SearchNamesAsync(admin, "q=ahsap")).Should().Equal("Sandalye");
        (await SearchNamesAsync(admin, "onSale=true")).Should().Equal("Sandalye");
    }

    [Fact]
    public async Task Delete_RemovesProductFromMongo()
    {
        var product = (await _api.SeedAsync(NewProduct("Masa", 1000)))[0];

        var response = await _api.CreateClient("Admin").DeleteAsync($"/api/products/{product.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _api.Products.CountDocumentsAsync(p => p.Id == product.Id)).Should().Be(0);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("User", HttpStatusCode.Forbidden)]
    public async Task Create_WithoutAdminRole_IsRejectedAndNothingIsStored(string? role, HttpStatusCode expected)
    {
        var response = await _api.CreateClient(role).PostAsJsonAsync("/api/products",
            new CreateProductDto { Name = "Kupa", Description = "", Price = 100 });

        response.StatusCode.Should().Be(expected);
        (await _api.Products.CountDocumentsAsync(FilterDefinition<Product>.Empty)).Should().Be(0);
    }

    // ObjectId biçiminde olmayan id Mongo sürücüsünde FormatException'a (500) yol açardı
    [Theory]
    [InlineData("not-an-object-id")]
    [InlineData("507f1f77bcf86cd799439011")]
    public async Task GetById_WithUnknownId_ReturnsNotFound(string id)
    {
        var response = await _api.CreateClient(role: null).GetAsync($"/api/products/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static async Task<List<string>> SearchNamesAsync(HttpClient client, string query) =>
        (await ReadAsync<PagedProductsDto>(await client.GetAsync($"/api/products/search?{query}")))
            .Items.Select(p => p.Name).ToList();
}
