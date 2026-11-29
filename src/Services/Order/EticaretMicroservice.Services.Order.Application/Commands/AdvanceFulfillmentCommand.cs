using MediatR;

namespace EticaretMicroservice.Services.Order.Application.Commands;

// Hedef durum açıkça verilir: aynı istek iki kez gelirse sipariş iki adım ilerlemez. Sipariş yoksa false döner.
public record AdvanceFulfillmentCommand(int OrderId, string TargetStatus) : IRequest<bool>;
