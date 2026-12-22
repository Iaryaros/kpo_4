namespace PaymentsService.UseCases.Payments.PublishPaymentResult;

public sealed record PaymentResult(
    Guid MessageId,
    Guid OrderId,
    Guid UserId,
    bool Success,
    string? FailureReason);

// Контракт сообщения в Kafka (topic payments.results).
public sealed record PaymentResultMessage
{
    public const string Type = "payment-result";
}

public interface IPublishPaymentResultPublisher
{
    Task PublishAsync(PaymentResult result, CancellationToken cancellationToken);
}