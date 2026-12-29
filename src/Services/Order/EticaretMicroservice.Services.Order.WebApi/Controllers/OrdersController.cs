using EticaretMicroservice.Shared.Extensions;
using EticaretMicroservice.Services.Order.Application.Commands;
using EticaretMicroservice.Services.Order.Application.Queries;
using EticaretMicroservice.Services.Order.Infrastructure.Filters;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EticaretMicroservice.Services.Order.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IMediator _mediator;

    public OrdersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Admin sipariş listesi: sayfalı, durum/arama/müşteri filtreli. Yanıt: { items, totalCount, page, pageSize, statusCounts }
    [HttpGet]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> SearchOrders(
        [FromQuery] string? q, [FromQuery] string? status, [FromQuery] string? buyerId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 15)
    {
        return Ok(await _mediator.Send(new SearchOrdersQuery(q, status, buyerId, page, pageSize)));
    }

    // Raporlar: from (dahil) ve to (hariç) kesin birer an olarak gelir (örn. 2026-11-15T21:00:00Z); istemci kendi gün sınırını belirler
    [HttpGet("stats/summary")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> GetSalesSummary([FromQuery] DateTimeOffset from, [FromQuery] DateTimeOffset to)
        => Ok(await _mediator.Send(new GetSalesSummaryQuery(from, to)));

    [HttpGet("stats/daily")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> GetDailySales([FromQuery] DateTimeOffset from, [FromQuery] DateTimeOffset to)
        => Ok(await _mediator.Send(new GetDailySalesQuery(from, to)));

    [HttpGet("stats/products")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> GetProductSales([FromQuery] DateTimeOffset from, [FromQuery] DateTimeOffset to, [FromQuery] int limit = 100)
        => Ok(await _mediator.Send(new GetProductSalesQuery(from, to, limit)));

    [HttpGet("stats/customers")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> GetCustomerStats([FromQuery] string[]? buyerIds)
        => Ok(await _mediator.Send(new GetCustomerStatsQuery(buyerIds is { Length: > 0 } ? buyerIds : null)));

    [HttpGet("stats/customers/summary")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> GetCustomerSummary()
        => Ok(await _mediator.Send(new GetCustomerSummaryQuery()));

    [HttpGet("{id}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> GetOrderById(int id)
    {
        var order = await _mediator.Send(new GetOrderByIdQuery(id));
        if (order == null)
            return NotFound(new { message = "Sipariş bulunamadı." });

        return Ok(order);
    }

    // Teslimat durumunu bir adım ilerletir. Body: { "status": "Hazirlaniyor" | "Kargoda" | "TeslimEdildi" }
    [HttpPost("{id:int}/fulfillment")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> AdvanceFulfillment(int id, [FromBody] AdvanceFulfillmentRequest request, CancellationToken cancellationToken)
    {
        if (!await _mediator.Send(new AdvanceFulfillmentCommand(id, request.Status), cancellationToken))
            return NotFound(new { message = "Sipariş bulunamadı." });

        return NoContent();
    }

    [HttpPost]
    [Idempotent]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderCommand command)
    {
        if (User.IsInRole("Admin"))
        {
            return BadRequest(new { message = "Yönetici (Admin) hesapları üzerinden sipariş verilemez." });
        }

        var userIdFromToken = GetUserIdFromToken();

        if (string.IsNullOrEmpty(userIdFromToken))
        {
            return Unauthorized(new { message = "Geçersiz token veya kullanıcı kimliği bulunamadı." });
        }

        command.BuyerId = userIdFromToken;
        command.BuyerEmail = User.FindFirst(ClaimTypes.Email)?.Value ?? User.FindFirst("email")?.Value ?? string.Empty;

        var orderId = await _mediator.Send(command);
        return Ok(new { OrderId = orderId });
    }

    [HttpGet("user")]
    public async Task<IActionResult> GetOrdersByUser()
    {
        var userIdFromToken = GetUserIdFromToken();

        if (string.IsNullOrEmpty(userIdFromToken))
        {
            return Unauthorized(new { message = "Geçersiz token veya kullanıcı kimliği bulunamadı." });
        }

        var result = await _mediator.Send(new GetOrdersByUserIdQuery(userIdFromToken));
        return Ok(result);
    }

    // Başka kullanıcının siparişi için 403 değil 404 döner: siparişin var olduğu bilgisi de sızdırılmaz (IDOR).
    [HttpGet("user/{id:int}")]
    public async Task<IActionResult> GetOrderByIdForUser(int id)
    {
        var userIdFromToken = GetUserIdFromToken();

        if (string.IsNullOrEmpty(userIdFromToken))
        {
            return Unauthorized(new { message = "Geçersiz token veya kullanıcı kimliği bulunamadı." });
        }

        var order = await _mediator.Send(new GetOrderByIdQuery(id));
        if (order == null || order.BuyerId != userIdFromToken)
            return NotFound(new { message = "Sipariş bulunamadı." });

        return Ok(order);
    }

    // Kargoya verilmemiş siparişi iptal eder; ödeme alındıysa iade arka planda yapılır
    [HttpPost("user/{id:int}/cancel")]
    public async Task<IActionResult> CancelOrder(int id, CancellationToken cancellationToken)
    {
        var userIdFromToken = GetUserIdFromToken();

        if (string.IsNullOrEmpty(userIdFromToken))
        {
            return Unauthorized(new { message = "Geçersiz token veya kullanıcı kimliği bulunamadı." });
        }

        if (!await _mediator.Send(new CancelOrderCommand(id, userIdFromToken), cancellationToken))
            return NotFound(new { message = "Sipariş bulunamadı." });

        return NoContent();
    }

    private string? GetUserIdFromToken() =>
        User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value;
}

public record AdvanceFulfillmentRequest(string Status);