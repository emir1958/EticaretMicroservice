using EticaretMicroservice.Catalog.Api.Models;
using EticaretMicroservice.Catalog.Api.Settings;
using MongoDB.Driver;

namespace EticaretMicroservice.Catalog.Api.Services;

// Açılışta index'leri oluşturur ve SearchText/DiscountPercent alanı olmayan eski ürünleri doldurur
public class CatalogIndexInitializer : BackgroundService
{
    private readonly IMongoCollection<Product> _products;
    private readonly ILogger<CatalogIndexInitializer> _logger;

    public CatalogIndexInitializer(IMongoClient client, IDatabaseSettings settings, ILogger<CatalogIndexInitializer> logger)
    {
        _products = client.GetDatabase(settings.DatabaseName).GetCollection<Product>(settings.ProductsCollectionName);
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var keys = Builders<Product>.IndexKeys;
            await _products.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<Product>(keys.Ascending(p => p.Category).Ascending(p => p.Price)),
                new CreateIndexModel<Product>(keys.Ascending(p => p.Price))
            }, stoppingToken);

            var missing = Builders<Product>.Filter.Exists(p => p.SearchText, false);
            var stale = await _products.Find(missing).ToListAsync(stoppingToken);
            if (stale.Count == 0)
                return;

            // Filtrede "alan yok" koşulu tekrar edilir: arada admin ürünü güncellediyse onun yazdığı ezilmez
            var updates = stale.Select(product =>
            {
                ProductSearchFields.Apply(product);
                return new UpdateOneModel<Product>(
                    Builders<Product>.Filter.And(Builders<Product>.Filter.Eq(p => p.Id, product.Id), missing),
                    Builders<Product>.Update
                        .Set(p => p.SearchText, product.SearchText)
                        .Set(p => p.DiscountPercent, product.DiscountPercent));
            });
            await _products.BulkWriteAsync(updates, cancellationToken: stoppingToken);

            _logger.LogInformation("Arama alanları {Count} ürün için dolduruldu.", stale.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Katalog index'leri hazırlanamadı.");
        }
    }
}
