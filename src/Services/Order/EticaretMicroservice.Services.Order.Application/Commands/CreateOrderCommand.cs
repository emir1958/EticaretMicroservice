using EticaretMicroservice.Services.Order.Application.Dtos;
using MediatR;

namespace EticaretMicroservice.Services.Order.Application.Commands
{
    public class CreateOrderCommand : IRequest<int>
    {
        public string BuyerId { get; set; } = string.Empty;
        public string BuyerEmail { get; set; } = string.Empty;
        public AddressDto Address { get; set; }
        public List<OrderItemDto> OrderItems { get; set; }
        public string? CouponCode { get; set; }
    }

}
