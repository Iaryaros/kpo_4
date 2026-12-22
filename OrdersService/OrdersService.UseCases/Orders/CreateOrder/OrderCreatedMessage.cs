namespace OrdersService.UseCases.Orders.CreateOrder;

// Контракт сообщения Kafka orders.created (producer side).
// MessageId = id outbox-записи и ключ сообщения: по нему Payments дедуплицирует.
public sealed record OrderCreatedMessage(Guid MessageId, Guid OrderId, Guid UserId, decimal Amount)
{
    public const string MessageType = "order-created";
}