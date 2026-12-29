using Testcontainers.MongoDb;
using Testcontainers.Redis;

namespace EticaretMicroservice.Catalog.IntegrationTests.Infrastructure;

// Tüm test sınıfları tek bir Mongo ve tek bir Redis konteynerini paylaşır; her test kendi veritabanında
// ve kendi Redis önekinde çalışır (CreateApi). docker-compose ile aynı sürümler kullanılır.
public sealed class CatalogMongoFixture : IAsyncLifetime
{
    private readonly MongoDbContainer _container = new MongoDbBuilder("mongo:7.0").Build();
    private readonly RedisContainer _redis = new RedisBuilder("redis:7.2-alpine").Build();

    public string ConnectionString => _container.GetConnectionString();

    public string RedisConnectionString => _redis.GetConnectionString();

    public CatalogApi CreateApi() => new(ConnectionString, $"CatalogDb_{Guid.NewGuid():N}", RedisConnectionString);

    public Task InitializeAsync() => Task.WhenAll(_container.StartAsync(), _redis.StartAsync());

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
        await _redis.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class CatalogMongoCollection : ICollectionFixture<CatalogMongoFixture>
{
    public const string Name = "CatalogMongo";
}
