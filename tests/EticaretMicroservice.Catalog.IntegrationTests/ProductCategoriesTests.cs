using EticaretMicroservice.Catalog.Api.Dtos;
using EticaretMicroservice.Catalog.IntegrationTests.Infrastructure;
using FluentAssertions;
using static EticaretMicroservice.Catalog.IntegrationTests.Infrastructure.CatalogApi;

namespace EticaretMicroservice.Catalog.IntegrationTests;

// GET /api/products/categories: Mongo aggregation ($match + $group) ile kategori adetleri
[Collection(CatalogMongoCollection.Name)]
public class ProductCategoriesTests : IAsyncLifetime
{
    private readonly CatalogApi _api;
    private HttpClient _client = null!;

    public ProductCategoriesTests(CatalogMongoFixture mongo) => _api = mongo.CreateApi();

    public async Task InitializeAsync()
    {
        _client = _api.CreateClient(role: null);
        await _api.SeedAsync(
            NewProduct("Işık Lamba", 500, "Aydınlatma", compareAtPrice: 1000),
            NewProduct("Abajur", 2400, "Aydınlatma"),
            NewProduct("Çanta", 2500, "Aksesuar"),
            NewProduct("Şemsiye", 1000, "Aksesuar", compareAtPrice: 1250),
            NewProduct("Kemer", 300, "Aksesuar"),
            NewProduct("Zarf", 10),
            NewProduct("Defter", 20, "Diğer"));
    }

    public Task DisposeAsync() => _api.DisposeAsync().AsTask();

    // Çok üründen aza; "Diğer" her zaman sonda ve boş kategorili ürünleri de sayar
    [Fact]
    public async Task Categories_AreOrderedByCount_WithUncategorizedLast()
    {
        var categories = await GetCategoriesAsync(string.Empty);

        categories.Select(c => (c.Name, c.Count)).Should().Equal(
            ("Aksesuar", 3), ("Aydınlatma", 2), ("Diğer", 2));
    }

    [Fact]
    public async Task Categories_WithSameCount_AreOrderedByTurkishName()
    {
        await _api.SeedAsync(NewProduct("Saat", 900, "Çocuk"), NewProduct("Kalem", 15, "Çocuk"));

        var categories = await GetCategoriesAsync(string.Empty);

        categories.Select(c => c.Name).Should().Equal("Aksesuar", "Aydınlatma", "Çocuk", "Diğer");
    }

    // Seçili kategori sayımı daraltmaz: kullanıcı kategori değiştirirken diğer kategorilerin adetlerini görmeye devam eder
    [Fact]
    public async Task Categories_IgnoreSelectedCategory_ButApplyOtherFilters()
    {
        (await GetCategoriesAsync("category=Aksesuar")).Should().HaveCount(3);

        var onSale = await GetCategoriesAsync("category=Aksesuar&onSale=true");
        onSale.Select(c => (c.Name, c.Count)).Should().Equal(("Aksesuar", 1), ("Aydınlatma", 1));

        var search = await GetCategoriesAsync("q=lamba");
        search.Select(c => (c.Name, c.Count)).Should().Equal(("Aydınlatma", 1));
    }

    [Fact]
    public async Task Categories_IncludeAnImageFromTheCategory()
    {
        var lighting = (await GetCategoriesAsync(string.Empty)).Single(c => c.Name == "Aydınlatma");

        lighting.ImageUrl.Should().BeOneOf("/img/Işık Lamba.jpg", "/img/Abajur.jpg");
    }

    private async Task<List<CategorySummaryDto>> GetCategoriesAsync(string query) =>
        await ReadAsync<List<CategorySummaryDto>>(await _client.GetAsync($"/api/products/categories?{query}"));
}
