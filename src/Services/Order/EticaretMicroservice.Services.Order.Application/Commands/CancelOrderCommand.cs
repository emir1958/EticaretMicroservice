using MediatR;

namespace EticaretMicroservice.Services.Order.Application.Commands;

// Müşterinin kendi siparişini iptali. Sipariş yoksa ya da başkasınınsa false döner.
public record CancelOrderCommand(int OrderId, string BuyerId) : IRequest<bool>;
