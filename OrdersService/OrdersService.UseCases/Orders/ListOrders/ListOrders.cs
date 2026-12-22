using Microsoft.EntityFrameworkCore;
using OrdersService.Models;

namespace OrdersService.UseCases.Orders.ListOrders;

public sealed record ListOrdersRequest(Guid UserId);

public interface IListOrdersRequestHandler
{
    Task<IReadOnlyList<OrderResponseItem>> HandleAsync(ListOrdersRequest request, CancellationToken cancellationToken);
}

public sealed record OrderResponseItem(
    Guid Id,
    Guid UserId,
    decimal Amount,
    string Status,
    DateTimeOffset CreatedAt);

internal sealed class ListOrdersRequestHandler(IDataContext db) : IListOrdersRequestHandler
{
    public async Task<IReadOnlyList<OrderResponseItem>> HandleAsync(ListOrdersRequest request, CancellationToken cancellationToken)
    {
        return await db.Orders
            .Where(o => o.UserId == request.UserId)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderResponseItem(o.Id, o.UserId, o.Amount, o.Status.ToString(), o.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}