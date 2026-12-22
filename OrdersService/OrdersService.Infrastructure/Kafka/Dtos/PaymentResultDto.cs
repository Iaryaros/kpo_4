namespace OrdersService.Infrastructure.Kafka.Dtos;

// Контракт результата оплаты (consumer side, topic payments.results).
internal sealed record PaymentResultDto(
    Guid MessageId,
    Guid OrderId,
    Guid UserId,
    bool Success,
    string? FailureReason);