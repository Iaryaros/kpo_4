namespace PaymentsService.Infrastructure.Kafka.Dtos;

// Consumer-контракт orders.created.
internal sealed record OrderCreatedDto(
    Guid MessageId,
    Guid OrderId,
    Guid UserId,
    decimal Amount);