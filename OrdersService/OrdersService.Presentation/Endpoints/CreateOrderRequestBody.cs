namespace OrdersService.Presentation.Endpoints;

public sealed record CreateOrderRequestBody(Guid UserId, decimal Amount);