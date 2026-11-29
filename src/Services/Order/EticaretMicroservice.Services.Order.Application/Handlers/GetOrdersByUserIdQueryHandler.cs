using EticaretMicroservice.Services.Order.Application.Dtos;
using EticaretMicroservice.Services.Order.Application.Interfaces;
using EticaretMicroservice.Services.Order.Application.Queries;
using MediatR;

namespace EticaretMicroservice.Services.Order.Application.Handlers
{
    public class GetOrdersByUserIdQueryHandler : IRequestHandler<GetOrdersByUserIdQuery, List<OrderDto>>
    {
        private readonly IOrderRepository _orderRepository;

        public GetOrdersByUserIdQueryHandler(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public async Task<List<OrderDto>> Handle(GetOrdersByUserIdQuery request, CancellationToken cancellationToken)
        {
            var orders = await _orderRepository.GetOrdersByUserIdAsync(request.UserId);

            // Manuel dönüşüm
            return orders.Select(o => new OrderDto
            {
                Id = o.Id,
                BuyerId = o.BuyerId,
                CreatedDate = o.CreatedDate,
                OrderStatus = o.OrderStatus.ToString(),
                PaymentStatus = o.PaymentStatus.ToString(),
                RefundedAt = o.RefundedAt,
                FulfillmentStatus = o.FulfillmentStatus.ToString(),
                CanBeCanceledByCustomer = o.CanBeCanceledByCustomer,
                TotalPrice = o.GetTotalPrice,
                Address = new AddressDto
                {
                    ContactName = o.Address.ContactName,
                    Phone = o.Address.Phone,
                    City = o.Address.City,
                    District = o.Address.District,
                    Street = o.Address.Street,
                    ZipCode = o.Address.ZipCode,
                    Line = o.Address.Line
                },
                OrderItems = o.OrderItems.Select(i => new OrderItemDto
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    Price = i.Price,
                    Quantity = i.Quantity
                }).ToList()
            }).ToList();
        }
    }
}
