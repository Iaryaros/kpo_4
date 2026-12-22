using System.Text.Json;
using OrdersService.Models;

namespace OrdersService.UseCases.Orders.CreateOrder;

internal sealed class CreateOrderRequestHandler(
    IDataContext db,
    TimeProvider timeProvider) : ICreateOrderRequestHandler
{
    public async Task<OrderResponse> HandleAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        if (request.Amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request.Amount), "amount must be positive");
        }

        var order = new Order(Guid.NewGuid(), request.UserId, request.Amount, timeProvider.GetUtcNow());
        var messageId = Guid.NewGuid();

        // Transactional Outbox: заказ и сообщение о необходимости оплаты
        // фиксируются атомарно в одной транзакции.
        var message = new OutboxMessage(
            messageId,
            OrderCreatedMessage.MessageType,
            JsonSerializer.Serialize(new OrderCreatedMessage(messageId, order.Id, order.UserId, order.Amount)),
            timeProvider.GetUtcNow());

        await db.ExecuteInTransactionAsync(
            async () =>
            {
                db.Add(order);
                db.Add(message);
                await db.SaveChangesAsync(cancellationToken);
            },
            cancellationToken);

        return new OrderResponse(order.Id, order.UserId, order.Amount, order.Status.ToString(), order.CreatedAt);
    }
}