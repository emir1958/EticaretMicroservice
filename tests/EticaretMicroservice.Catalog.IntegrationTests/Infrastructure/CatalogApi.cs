using System.Net.Http.Json;
using EticaretMicroservice.Catalog.Api.Models;
using EticaretMicroservice.Catalog.Api.Services;
using EticaretMicroservice.Shared.Events;
using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;

namespace EticaretMicroservice.Catalog.IntegrationTests.Infrastructure;

// Catalog.Api'yi gerçek Mongo ile başlatır. RabbitMQ yerine in-memory test transport, JWT yerine test kimliği kullanılır.
public sealed class CatalogApi : WebApplicationFactory<Program>
{
    private static readonly string TestPublicKeyBase64 =
        Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(System.Security.Cryptography.RSA.Create(2048).ExportSubjectPublicKeyInfoPem()));

    private const string CollectionName = "Products";

    private readonly string _connectionString;
    private readonly string _databaseName;
    private readonly string _redisConnectionString;

    public CatalogApi(string connectionString, string databaseName, string redisConnectionString)
    {
        _connectionString = connectionString;
        _databaseName = databaseName;
        _redisConnectionString = redisConnectionString;
        Database = new MongoClient(connectionString).GetDatabase(databaseName);
    }

    // Host başlamadan önce de (ör. eski şemadaki belgeleri hazırlamak için) kullanılabilir
    public IMongoDatabase Database { get; }

    public IMongoCollection<Product> Products => Database.GetCollection<Product>(CollectionName);

    public IMongoCollection<BsonDocument> RawProducts => Database.GetCollection<BsonDocument>(CollectionName);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("DatabaseSettings:ConnectionString", _connectionString);
        builder.UseSetting("DatabaseSettings:DatabaseName", _databaseName);
        builder.UseSetting("DatabaseSettings:ProductsCollectionName", CollectionName);
        builder.UseSetting("Redis:ConnectionString", _redisConnectionString);
        // Önbellek anahtarları test veritabanı adıyla ayrışır; paylaşılan Redis'te testler birbirinin önbelleğini görmez
        builder.UseSetting("Redis:InstanceName", $"{_databaseName}:");
        builder.UseSetting("Seed:SampleData", "false");
        builder.UseSetting("Jwt:PublicKey", TestPublicKeyBase64);
        // Açık OTLP exporter her host kapanışında erişilemeyen collector'ı bekler (test başına saniyeler)
        builder.UseSetting("OTEL_SDK_DISABLED", "true");

        builder.ConfigureTestServices(services =>
        {
            services.AddMassTransitTestHarness();

            services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
        });
    }

    public HttpClient CreateClient(string? role)
    {
        var client = CreateClient();
        if (role is not null)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, "test-user");
            client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, role);
        }
        return client;
    }

    // Ürünler production'daki yazma yolundan (ProductService.CreateAsync) geçer; SearchText ve DiscountPercent orada hesaplanır
    public async Task<List<Product>> SeedAsync(params Product[] products)
    {
        using var scope = Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IProductService>();
        foreach (var product in products)
            await service.CreateAsync(product);
        return products.ToList();
    }

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public static Product NewProduct(string name, decimal price, string category = "", decimal? compareAtPrice = null, string description = "") =>
        new()
        {
            Name = name,
            Description = description,
            Price = price,
            Category = category,
            CompareAtPrice = compareAtPrice,
            ImageUrl = $"/img/{name}.jpg",
            // Mağaza yalnızca stokta olan ürünü listeler; stoksuz senaryolar testte açıkça AvailableStock = 0 verir
            AvailableStock = 10,
            StockVersion = 1
        };

    // Stock'un yayınladığı olayı bus'a verir ve Catalog consumer'ı işleyene kadar bekler
    public async Task PublishStockChangedAsync(string productId, int availableStock, long version)
    {
        var harness = Services.GetRequiredService<ITestHarness>();
        await harness.Bus.Publish(new StockChangedEvent { ProductId = productId, AvailableStock = availableStock, Version = version });

        var consumed = await harness.Consumed.Any<StockChangedEvent>(m =>
            m.Context.Message.ProductId == productId && m.Context.Message.Version == version);
        if (!consumed)
            throw new TimeoutException("StockChangedEvent Catalog consumer'ı tarafından işlenmedi.");
    }
}
