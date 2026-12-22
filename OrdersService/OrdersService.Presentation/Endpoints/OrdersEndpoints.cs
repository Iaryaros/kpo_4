using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OrdersService.UseCases;
using OrdersService.UseCases.Orders.CreateOrder;
using OrdersService.UseCases.Orders.GetOrder;
using OrdersService.UseCases.Orders.ListOrders;

namespace OrdersService.Presentation.Endpoints;

public static class OrdersEndpoints
{
    public static WebApplication MapOrdersEndpoints(this WebApplication app)
    {
        var orders = app.MapGroup("/orders").WithTags("Orders");

        orders.MapPost("", async (CreateOrderRequestBody body, ICreateOrderRequestHandler handler, CancellationToken ct) =>
        {
            if (body.UserId == Guid.Empty)
            {
                return Results.BadRequest(new { error = "userId is required" });
            }

            if (body.Amount <= 0)
            {
                return Results.BadRequest(new { error = "amount must be positive" });
            }

            try
            {
                var response = await handler.HandleAsync(new CreateOrderRequest(body.UserId, body.Amount), ct);
                return Results.Ok(response);
            }
            catch (ArgumentOutOfRangeException)
            {
                return Results.BadRequest(new { error = "amount must be positive" });
            }
        }).WithName("CreateOrder").WithSummary("Create order (asynchronously starts payment)");

        orders.MapGet("", async (Guid userId, IListOrdersRequestHandler handler, CancellationToken ct) =>
        {
            if (userId == Guid.Empty)
            {
                return Results.BadRequest(new { error = "userId query parameter is required" });
            }

            var ordersList = await handler.HandleAsync(new ListOrdersRequest(userId), ct);
            return Results.Ok(ordersList);
        }).WithName("ListOrders").WithSummary("List user orders");

        orders.MapGet("{orderId:guid}", async (Guid orderId, Guid userId, IGetOrderRequestHandler handler, CancellationToken ct) =>
        {
            if (userId == Guid.Empty)
            {
                return Results.BadRequest(new { error = "userId query parameter is required" });
            }

            var order = await handler.HandleAsync(new GetOrderRequest(userId, orderId), ct);
            return order is null
                ? Results.NotFound(new { error = "order not found" })
                : Results.Ok(order);
        }).WithName("GetOrder").WithSummary("Get order status");

        return app;
    }
}