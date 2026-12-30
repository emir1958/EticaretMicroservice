using EticaretMicroservice.Catalog.Api.Models;
using EticaretMicroservice.Catalog.Api.Services;
using EticaretMicroservice.Shared.Events;
using EticaretMicroservice.Shared.SampleData;
using MassTransit;

namespace EticaretMicroservice.Catalog.Api.Seed;


public class SampleCatalogSeeder : BackgroundService
{
    private const int MaxPublishAttempts = 30;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IBus _bus;
    private readonly ILogger<SampleCatalogSeeder> _logger;

    private readonly TimeSpan _retryDelay;

    public SampleCatalogSeeder(IServiceScopeFactory scopeFactory, IBus bus, ILogger<SampleCatalogSeeder> logger, TimeSpan? retryDelay = null)
    {
        _retryDelay = retryDelay ?? TimeSpan.FromSeconds(5);
        _scopeFactory = scopeFactory;
        _bus = bus;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var productService = scope.ServiceProvider.GetRequiredService<IProductService>();

            var existing = await productService.GetAllAsync();
            if (!existing.Any(p => p.IsSample))
            {
                foreach (var sample in SampleCatalog.Products)
                {
                    await productService.CreateAsync(new Product
                    {
                        Id = sample.Id,
                        Name = sample.Name,
                        Description = sample.Description,
                        Price = sample.Price,
                        CompareAtPrice = sample.CompareAtPrice,
                        Category = sample.Category,
                        ImageUrl = sample.ImageUrl,
                        Material = sample.Material,
                        Dimensions = sample.Dimensions,
                        Color = sample.Color,
                        SpinFrames = sample.SpinFrames.ToList(),
                        IsSample = true
                    });
                }

                _logger.LogInformation("Örnek katalog eklendi: {Count} ürün.", SampleCatalog.Products.Count);
            }

            await PublishUntilStockedAsync(productService, stoppingToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Örnek katalog eklenemedi.");
        }
    }

    // İlk açılışta Stock kuyruğu henüz bağlanmamış olabilir; o sırada yayınlanan olay kaybolur.
    // Stok bilgisi gelmeyen örnek ürünler için olay yeniden yayınlanır (Stock tarafı idempotent).
    private async Task PublishUntilStockedAsync(IProductService productService, CancellationToken stoppingToken)
    {
        var samples = SampleCatalog.Products.ToDictionary(p => p.Id);

        for (var attempt = 0; attempt < MaxPublishAttempts; attempt++)
        {
            var pending = (await productService.GetAllAsync())
                .Where(p => p.IsSample && p.StockVersion is null && samples.ContainsKey(p.Id!))
                .ToList();
            if (pending.Count == 0)
                return;

            foreach (var product in pending)
            {
                var sample = samples[product.Id!];
                await _bus.Publish(new ProductCreatedEvent
                {
                    ProductId = sample.Id,
                    Name = sample.Name,
                    Price = sample.Price,
                    InitialStock = sample.Stock
                }, stoppingToken);
            }

            await Task.Delay(_retryDelay, stoppingToken);
        }

        _logger.LogWarning("Bazı örnek ürünler için stok bilgisi gelmedi; vitrinde görünmeyebilirler.");
    }
}
