namespace PaymentsService.UseCases.Payments.ProcessOrderCreated;

// Контракт сообщения из Kafka (topic orders.created).
public sealed record OrderCreatedMessage(Guid MessageId, Guid OrderId, Guid UserId, decimal Amount)
{
    public const string MessageType = "order-created";
}