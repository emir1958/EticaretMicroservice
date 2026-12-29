using EticaretMicroservice.Shared.Extensions;
using EticaretMicroservice.Shared.Events;
using EticaretMicroservice.Stock.Api.Data;
using EticaretMicroservice.Stock.Api.Models;
using MassTransit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EticaretMicroservice.Stock.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/stocks")]
public class StocksController : ControllerBase
{
    private readonly StockDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;

    public StocksController(StockDbContext context, IPublishEndpoint publishEndpoint)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
    }

    [AllowAnonymous]
    [HttpGet("{productId}")]
    public async Task<IActionResult> GetStockByProductId(string productId)
    {
        var stock = await _context.ProductStocks
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ProductId == productId);

        if (stock == null)
            return NotFound(new { Message = "Stok bilgisi bulunamadı." });

        return Ok(stock);
    }

    // Ürün listesi misafirlere de stok gösterir
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllStocks()
    {
        var stocks = await _context.ProductStocks.AsNoTracking().ToListAsync();
        return Ok(stocks);
    }

    // Kayıt yoksa oluşturulur (ProductCreatedEvent henüz işlenmemiş olabilir)
    [HttpPut("{productId}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> UpdateStock(string productId, [FromBody] UpdateStockDto dto)
    {
        var stock = await _context.ProductStocks.FirstOrDefaultAsync(x => x.ProductId == productId);

        if (stock == null)
        {
            stock = new ProductStock
            {
                ProductId = productId,
                AvailableStock = dto.AvailableStock,
                ReservedStock = 0
            };
            await _context.ProductStocks.AddAsync(stock);
        }
        else
        {
            stock.AvailableStock = dto.AvailableStock;
            stock.Version++;
        }

        // Bus outbox: mesaj, stok kaydıyla aynı SaveChanges'te kalıcı olur
        await _publishEndpoint.Publish(new StockChangedEvent
        {
            ProductId = stock.ProductId,
            AvailableStock = stock.AvailableStock,
            Version = stock.Version
        });

        await _context.SaveChangesAsync();
        return Ok(stock);
    }

    // Catalog'un stok okuma kopyasını baştan kurar (ilk geçiş, Catalog veritabanı sıfırlandığında).
    // Aynı sürüm tekrar gelirse Catalog yok sayar, bu yüzden birden çok kez çağırmak zararsızdır.
    [HttpPost("republish")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> Republish()
    {
        var stocks = await _context.ProductStocks.AsNoTracking().ToListAsync();

        foreach (var stock in stocks)
        {
            await _publishEndpoint.Publish(new StockChangedEvent
            {
                ProductId = stock.ProductId,
                AvailableStock = stock.AvailableStock,
                Version = stock.Version
            });
        }

        await _context.SaveChangesAsync();
        return Ok(new { Published = stocks.Count });
    }
}

public record UpdateStockDto(int AvailableStock);