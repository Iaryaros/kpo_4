namespace PaymentsService.Infrastructure.Kafka.Dtos;

// Producer-контракт payments.results.
internal sealed record PaymentResultDto(
    Guid MessageId,
    Guid OrderId,
    Guid UserId,
    bool Success,
    string? FailureReason);