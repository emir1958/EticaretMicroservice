using System.Net;
using EticaretMicroservice.Catalog.Api.Dtos;
using EticaretMicroservice.Catalog.IntegrationTests.Infrastructure;
using FluentAssertions;
using static EticaretMicroservice.Catalog.IntegrationTests.Infrastructure.CatalogApi;

namespace EticaretMicroservice.Catalog.IntegrationTests;

// GET /api/products/search: Mongo'da çalışan filtre, arama, sıralama ve sayfalama
[Collection(CatalogMongoCollection.Name)]
public class ProductSearchTests : IAsyncLifetime
{
    private readonly CatalogApi _api;
    private HttpClient _client = null!;

    public ProductSearchTests(CatalogMongoFixture mongo) => _api = mongo.CreateApi();

    // Ekleme sırası önemlidir: varsayılan sıralama en yeni ürünü (_id) öne alır
    public async Task InitializeAsync()
    {
        _client = _api.CreateClient(role: null);
        await _api.SeedAsync(
            NewProduct("Işık Lamba", 500, "Aydınlatma", compareAtPrice: 1000, description: "Masa üstü"),
            NewProduct("Çanta", 2500, "Aksesuar", description: "Hakiki deri"),
            NewProduct("Şemsiye", 1000, "Aksesuar", compareAtPrice: 1250),
            NewProduct("Abajur (Mini)", 2499.99m, "Aydınlatma"),
            NewProduct("Zarf", 10),
            NewProduct("Defter", 20, "Diğer"));
    }

    public Task DisposeAsync() => _api.DisposeAsync().AsTask();

    [Theory]
    [InlineData("isik", "Işık Lamba")]
    [InlineData("IŞIK", "Işık Lamba")]
    [InlineData("canta", "Çanta")]
    [InlineData("semsiye", "Şemsiye")]
    public async Task Search_IgnoresTurkishCharactersAndCase(string q, string expected)
    {
        var names = await SearchNamesAsync($"q={Uri.EscapeDataString(q)}");

        names.Should().Equal(expected);
    }

    [Fact]
    public async Task Search_MatchesCategoryAndDescription()
    {
        (await SearchNamesAsync("q=aydinlatma")).Should().BeEquivalentTo("Işık Lamba", "Abajur (Mini)");
        (await SearchNamesAsync("q=deri")).Should().Equal("Çanta");
    }

    [Fact]
    public async Task Search_WithMultipleTerms_RequiresEveryTerm()
    {
        (await SearchNamesAsync("q=lamba%20masa")).Should().Equal("Işık Lamba");
        (await SearchNamesAsync("q=lamba%20deri")).Should().BeEmpty();
    }

    // Kullanıcının yazdığı regex olarak yorumlanırsa ".*" her ürünü döndürür, "(" ise Mongo'da hata (500) verir
    [Theory]
    [InlineData("(mini)", new[] { "Abajur (Mini)" })]
    [InlineData("(", new[] { "Abajur (Mini)" })]
    [InlineData(".*", new string[0])]
    public async Task Search_TreatsRegexCharactersAsPlainText(string q, string[] expected)
    {
        var names = await SearchNamesAsync($"q={Uri.EscapeDataString(q)}");

        names.Should().Equal(expected);
    }

    [Fact]
    public async Task Filter_ByCategory_IsExactAndTrimmed()
    {
        (await SearchNamesAsync("category=Aksesuar")).Should().BeEquivalentTo("Çanta", "Şemsiye");
        (await SearchNamesAsync("category=%20Aksesuar%20")).Should().BeEquivalentTo("Çanta", "Şemsiye");
        (await SearchNamesAsync("category=aksesuar")).Should().BeEmpty();
    }

    // Kategorisi boş ürünler ile kategorisi "Diğer" olanlar aynı grupta listelenir
    [Fact]
    public async Task Filter_ByUncategorized_IncludesEmptyCategory()
    {
        (await SearchNamesAsync("category=Di%C4%9Fer")).Should().BeEquivalentTo("Zarf", "Defter");
    }

    // Üst sınır dahil değildir: 2500 TL'lik ürün 1000-2500 aralığında değil, 2500-5000 aralığındadır
    [Fact]
    public async Task Filter_ByPriceRange_ExcludesUpperBound()
    {
        (await SearchNamesAsync("minPrice=1000&maxPrice=2500")).Should().BeEquivalentTo("Şemsiye", "Abajur (Mini)");
        (await SearchNamesAsync("minPrice=2500&maxPrice=5000")).Should().Equal("Çanta");
    }

    [Fact]
    public async Task Filter_OnSale_ReturnsOnlyDiscountedProducts()
    {
        (await SearchNamesAsync("onSale=true")).Should().BeEquivalentTo("Işık Lamba", "Şemsiye");
    }

    [Fact]
    public async Task Filters_AreCombined()
    {
        (await SearchNamesAsync("category=Aksesuar&onSale=true&maxPrice=2000")).Should().Equal("Şemsiye");
    }

    // Collation olmadan Mongo ikili karşılaştırma yapar ve "Çanta", "Şemsiye" listenin sonuna düşer
    [Fact]
    public async Task Sort_ByName_UsesTurkishAlphabet()
    {
        (await SearchNamesAsync("sort=name")).Should().Equal("Abajur (Mini)", "Çanta", "Defter", "Işık Lamba", "Şemsiye", "Zarf");
    }

    [Theory]
    [InlineData("price-asc", new[] { "Zarf", "Defter", "Işık Lamba", "Şemsiye", "Abajur (Mini)", "Çanta" })]
    [InlineData("price-desc", new[] { "Çanta", "Abajur (Mini)", "Şemsiye", "Işık Lamba", "Defter", "Zarf" })]
    [InlineData("discount", new[] { "Işık Lamba", "Şemsiye", "Çanta", "Abajur (Mini)", "Zarf", "Defter" })]
    [InlineData(null, new[] { "Defter", "Zarf", "Abajur (Mini)", "Şemsiye", "Çanta", "Işık Lamba" })]
    [InlineData("unknown", new[] { "Defter", "Zarf", "Abajur (Mini)", "Şemsiye", "Çanta", "Işık Lamba" })]
    public async Task Sort_OrdersProducts(string? sort, string[] expected)
    {
        var query = sort is null ? string.Empty : $"sort={sort}";

        (await SearchNamesAsync(query)).Should().Equal(expected);
    }

    // İndirimsiz dört ürün aynı DiscountPercent'e (0) sahip; _id ikincil sıralaması olmasa sayfalar arası tekrar/atlama olabilirdi
    [Fact]
    public async Task Paging_WithTiedSortValues_ReturnsEachProductExactlyOnce()
    {
        var pages = new List<PagedProductsDto>();
        for (var page = 1; page <= 3; page++)
            pages.Add(await SearchAsync($"sort=discount&pageSize=2&page={page}"));

        pages.Should().AllSatisfy(p => p.TotalCount.Should().Be(6));
        pages.SelectMany(p => p.Items).Select(p => p.Name)
            .Should().Equal("Işık Lamba", "Şemsiye", "Çanta", "Abajur (Mini)", "Zarf", "Defter");
    }

    [Fact]
    public async Task Paging_BeyondLastPage_ReturnsEmptyItemsWithTotalCount()
    {
        var result = await SearchAsync("pageSize=4&page=3");

        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(6);
        result.Page.Should().Be(3);
        result.PageSize.Should().Be(4);
    }

    [Fact]
    public async Task TotalCount_CountsFilteredProducts_NotPageSize()
    {
        var result = await SearchAsync("category=Aksesuar&pageSize=1");

        result.Items.Should().HaveCount(1);
        result.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Search_DoesNotExposeInternalSearchFields()
    {
        var json = await _client.GetStringAsync("/api/products/search?pageSize=1");

        json.Should().NotContain("searchText").And.NotContain("discountPercent");
    }

    [Theory]
    [InlineData("pageSize=51")]
    [InlineData("pageSize=0")]
    [InlineData("page=0")]
    [InlineData("minPrice=-1")]
    public async Task InvalidQuery_ReturnsBadRequest(string query)
    {
        var response = await _client.GetAsync($"/api/products/search?{query}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task TooLongSearchText_ReturnsBadRequest()
    {
        var response = await _client.GetAsync($"/api/products/search?q={new string('a', 101)}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task<PagedProductsDto> SearchAsync(string query) =>
        await ReadAsync<PagedProductsDto>(await _client.GetAsync($"/api/products/search?{query}"));

    private async Task<List<string>> SearchNamesAsync(string query) =>
        (await SearchAsync(query)).Items.Select(p => p.Name).ToList();
}
