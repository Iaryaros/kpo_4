using Microsoft.EntityFrameworkCore;
using OrdersService.Models;

namespace OrdersService.UseCases.Orders.GetOrder;

public sealed record GetOrderRequest(Guid UserId, Guid OrderId);

public interface IGetOrderRequestHandler
{
    Task<OrderResponseItem?> HandleAsync(GetOrderRequest request, CancellationToken cancellationToken);
}

public sealed record OrderResponseItem(
    Guid Id,
    Guid UserId,
    decimal Amount,
    string Status,
    DateTimeOffset CreatedAt);

internal sealed class GetOrderRequestHandler(IDataContext db) : IGetOrderRequestHandler
{
    public async Task<OrderResponseItem?> HandleAsync(GetOrderRequest request, CancellationToken cancellationToken)
    {
        return await db.Orders
            .Where(o => o.UserId == request.UserId && o.Id == request.OrderId)
            .Select(o => new OrderResponseItem(o.Id, o.UserId, o.Amount, o.Status.ToString(), o.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);
    }
}