namespace OrdersService.UseCases.Orders.CreateOrder;

public interface ICreateOrderRequestHandler
{
    Task<OrderResponse> HandleAsync(CreateOrderRequest request, CancellationToken cancellationToken);
}