using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentsService.Infrastructure.Kafka.Dtos;
using PaymentsService.UseCases.Payments.ProcessOrderCreated;

namespace PaymentsService.Infrastructure.Kafka;

// Консьюмер заказов: at-least-once доставка + ручной коммит оффсета.
// Оффсет коммитится ТОЛЬКО после успешной обработки. Если обработка упала,
// сообщение не пропускается: делаем seek на его оффсет и повторяем с
// экспоненциальной паузой. Идемпотентность обеспечивает
// ProcessOrderCreatedRequestHandler (inbox + unique по order_id).
internal sealed class OrdersConsumer(
    IConsumer<Ignore, OrderCreatedDto?> consumer,
    IServiceScopeFactory serviceScopeFactory,
    ILogger<OrdersConsumer> logger,
    IOptions<KafkaConsumerOptions> options) : BackgroundService
{
    private const int MaxRetryShift = 6; // 100мс -> .. -> 5с (кап)
    private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        consumer.Subscribe(options.Value.Topic);
        var attempts = 0;

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<Ignore, OrderCreatedDto?>? consumed = null;
                try
                {
                    consumed = consumer.Consume(stoppingToken);

                    if (consumed.IsPartitionEOF)
                    {
                        continue;
                    }

                    if (consumed.Message.Value is null)
                    {
                        continue;
                    }

                    using (var scope = serviceScopeFactory.CreateScope())
                    {
                        var handler = scope.ServiceProvider.GetRequiredService<IProcessOrderCreatedRequestHandler>();

                        var dto = consumed.Message.Value;
                        await handler.HandleAsync(
                            new OrderCreatedMessage(dto.MessageId, dto.OrderId, dto.UserId, dto.Amount),
                            stoppingToken);
                    }

                    consumer.Commit(consumed); // коммит только после успешной обработки
                    attempts = 0;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception e)
                {
                    ++attempts;
                    logger.LogError(e, "order created processing failed (attempt {Attempt})", attempts);

                    if (consumed is not null)
                    {
                        // Ошибка обработки: НЕ коммитим и НЕ читаем дальше —
                        // возвращаем позицию к упавшему сообщению.
                        TrySeek(consumed.TopicPartitionOffset);
                    }

                    await Task.Delay(RetryDelay(attempts), stoppingToken);
                }
            }
        }
        finally
        {
            consumer.Close();
        }
    }

    private static TimeSpan RetryDelay(int attempts)
    {
        var delay = TimeSpan.FromMilliseconds(100 << Math.Min(attempts, MaxRetryShift));
        return delay > MaxRetryDelay ? MaxRetryDelay : delay;
    }

    private void TrySeek(TopicPartitionOffset topicPartitionOffset)
    {
        try
        {
            consumer.Seek(topicPartitionOffset);
        }
        catch (Exception e)
        {
            // Партицию могли отозвать ребалансом: не страшно, после
            // перераспределения чтение продолжится с закоммиченного оффсета,
            // т.е. упавшее сообщение всё равно придёт повторно.
            logger.LogWarning(e, "seek to {TopicPartitionOffset} failed", topicPartitionOffset);
        }
    }
}