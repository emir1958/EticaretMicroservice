using Testcontainers.MongoDb;

namespace EticaretMicroservice.Catalog.IntegrationTests.Infrastructure;

// Tüm test sınıfları tek bir Mongo konteynerini paylaşır; her test kendi veritabanında çalışır (CreateApi).
// docker-compose ile aynı sürüm: Türkçe collation gibi davranışlar sunucu sürümüne bağlıdır.
public sealed class CatalogMongoFixture : IAsyncLifetime
{
    private readonly MongoDbContainer _container = new MongoDbBuilder("mongo:7.0").Build();

    public string ConnectionString => _container.GetConnectionString();

    public CatalogApi CreateApi() => new(ConnectionString, $"CatalogDb_{Guid.NewGuid():N}");

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

[CollectionDefinition(Name)]
public sealed class CatalogMongoCollection : ICollectionFixture<CatalogMongoFixture>
{
    public const string Name = "CatalogMongo";
}
