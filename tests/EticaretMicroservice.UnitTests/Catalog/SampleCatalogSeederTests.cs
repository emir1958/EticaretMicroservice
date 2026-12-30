using EticaretMicroservice.Catalog.Api.Models;
using EticaretMicroservice.Catalog.Api.Seed;
using EticaretMicroservice.Catalog.Api.Services;
using EticaretMicroservice.Shared.Events;
using EticaretMicroservice.Shared.SampleData;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EticaretMicroservice.UnitTests.Catalog;

public class SampleCatalogSeederTests
{
    private readonly List<Product> _products = new();
    private readonly List<ProductCreatedEvent> _published = new();
    private readonly Mock<IProductService> _productService = new();
    private readonly Mock<IBus> _bus = new();

    public SampleCatalogSeederTests()
    {
        _productService.Setup(s => s.GetAllAsync()).ReturnsAsync(() => _products.ToList());
        _productService.Setup(s => s.CreateAsync(It.IsAny<Product>()))
            .ReturnsAsync((Product p) => { _products.Add(p); return p; });
    }

    // stockListensFrom: Stock kuyruğunun hazır olduğu yayın sırası; daha önceki mesajlar kaybolur
    private async Task RunSeederAsync(int stockListensFrom)
    {
        _bus.Setup(b => b.Publish(It.IsAny<ProductCreatedEvent>(), It.IsAny<CancellationToken>()))
            .Callback((ProductCreatedEvent e, CancellationToken _) =>
            {
                _published.Add(e);
                var product = _products.SingleOrDefault(p => p.Id == e.ProductId);
                if (product is not null && _published.Count >= stockListensFrom)
                    product.StockVersion = 0;
            })
            .Returns(Task.CompletedTask);

        var services = new ServiceCollection().AddScoped(_ => _productService.Object).BuildServiceProvider();
        var seeder = new SampleCatalogSeeder(
            services.GetRequiredService<IServiceScopeFactory>(), _bus.Object,
            NullLogger<SampleCatalogSeeder>.Instance, TimeSpan.Zero);

        await seeder.StartAsync(CancellationToken.None);
        await seeder.ExecuteTask!;
    }

    [Fact]
    public async Task RepublishesEventsThatStockMissed()
    {
        await RunSeederAsync(stockListensFrom: SampleCatalog.Products.Count + 1);

        _products.Should().HaveCount(SampleCatalog.Products.Count)
            .And.OnlyContain(p => p.StockVersion != null);
        _published.Should().HaveCount(SampleCatalog.Products.Count * 2);
    }

    [Fact]
    public async Task PublishesOnceWhenStockIsAlreadyListening()
    {
        await RunSeederAsync(stockListensFrom: 1);

        _published.Should().HaveCount(SampleCatalog.Products.Count);
    }

    [Fact]
    public async Task RepairsExistingSampleProductsWithoutStock()
    {
        var sample = SampleCatalog.Products[0];
        _products.Add(new Product { Id = sample.Id, Name = sample.Name, IsSample = true });

        await RunSeederAsync(stockListensFrom: 1);

        _published.Should().ContainSingle().Which.InitialStock.Should().Be(sample.Stock);
        _productService.Verify(s => s.CreateAsync(It.IsAny<Product>()), Times.Never);
    }
}
