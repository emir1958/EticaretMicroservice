using EticaretMicroservice.Catalog.Api.Services;
using EticaretMicroservice.Shared.Events;
using MassTransit;
using MongoDB.Bson;

namespace EticaretMicroservice.Catalog.Api.Consumers;

// Stock'taki stok değişikliğini mağaza aramasının okuma kopyasına yansıtır
public class StockChangedEventConsumer : IConsumer<StockChangedEvent>
{
    private readonly IProductService _productService;
    private readonly ILogger<StockChangedEventConsumer> _logger;

    public StockChangedEventConsumer(IProductService productService, ILogger<StockChangedEventConsumer> logger)
    {
        _productService = productService;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<StockChangedEvent> context)
    {
        var message = context.Message;

        // Stock'a admin elle ürün id'si verebilir; Catalog'da var olamayacak id'yi retry'a sokmadan atla
        if (!ObjectId.TryParse(message.ProductId, out _))
        {
            _logger.LogWarning("Geçersiz ürün id'si olan stok olayı atlandı: {ProductId}", message.ProductId);
            return;
        }

        await _productService.ApplyStockAsync(message.ProductId, message.AvailableStock, message.Version, context.CancellationToken);
    }
}
