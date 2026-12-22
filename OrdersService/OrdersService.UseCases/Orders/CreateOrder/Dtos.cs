namespace OrdersService.UseCases.Orders.CreateOrder;

public sealed record CreateOrderRequest(Guid UserId, decimal Amount);

public sealed record OrderResponse(
    Guid Id,
    Guid UserId,
    decimal Amount,
    string Status,
    DateTimeOffset CreatedAt);