using Confluent.Kafka;
using Microsoft.Extensions.Options;
using PaymentsService.Infrastructure.Kafka.Dtos;
using PaymentsService.UseCases.Payments.PublishPaymentResult;

namespace PaymentsService.Infrastructure.Kafka;

// Публикация результатов оплаты из outbox в Kafka.
// Ключ = MessageId: Orders дедуплицирует по нему при повторной доставке.
internal sealed class PaymentResultPublisher(
    IProducer<Guid, PaymentResultDto> producer,
    IOptions<KafkaProducerOptions> options) : IPublishPaymentResultPublisher
{
    public async Task PublishAsync(PaymentResult result, CancellationToken cancellationToken)
    {
        await producer.ProduceAsync(
            options.Value.Topic,
            new Message<Guid, PaymentResultDto>
            {
                Key = result.MessageId,
                Value = new PaymentResultDto(result.MessageId, result.OrderId, result.UserId, result.Success, result.FailureReason)
            },
            cancellationToken);
    }
}