using Confluent.Kafka;
using Microsoft.Extensions.Options;
using OrdersService.Infrastructure.Kafka.Dtos;
using OrdersService.UseCases.Orders.ProcessOutbox;

namespace OrdersService.Infrastructure.Kafka;

// Реализация IMessagePublisher: публикует outbox-сообщения в Kafka.
// Ключ сообщения = MessageId, по нему Payments дедуплицирует.
internal sealed class OutboxPublisher(
    IProducer<Guid, string> producer,
    IOptions<KafkaProducerOptions> options) : IMessagePublisher
{
    public async Task PublishAsync(Guid messageId, string type, string payload, CancellationToken cancellationToken)
    {
        await producer.ProduceAsync(
            options.Value.Topic,
            new Message<Guid, string> { Key = messageId, Value = payload },
            cancellationToken);
    }
}