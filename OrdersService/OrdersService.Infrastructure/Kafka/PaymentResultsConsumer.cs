using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrdersService.Infrastructure.Kafka.Dtos;
using OrdersService.UseCases.Orders.UpdateOrderStatus;

namespace OrdersService.Infrastructure.Kafka;

// Консьюмер результатов оплаты: at-least-once + ручной коммит оффсета.
// Оффсет коммитится ТОЛЬКО после успешной обработки. Если обработка упала,
// сообщение не пропускается: делаем seek на его оффсет и повторяем с
// экспоненциальной паузой, пока не обработается. Обработчик идемпотентен
// по статусу заказа, поэтому повторная доставка безопасна.
internal sealed class PaymentResultsConsumer(
    IConsumer<Ignore, PaymentResultDto?> consumer,
    IServiceScopeFactory serviceScopeFactory,
    ILogger<PaymentResultsConsumer> logger,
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
                ConsumeResult<Ignore, PaymentResultDto?>? consumed = null;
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
                        var handler = scope.ServiceProvider.GetRequiredService<IUpdateOrderStatusRequestHandler>();

                        var dto = consumed.Message.Value;
                        await handler.HandleAsync(
                            new PaymentResultMessage(dto.OrderId, dto.UserId, dto.Success, dto.FailureReason),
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
                    logger.LogError(e, "payment result processing failed (attempt {Attempt})", attempts);

                    if (consumed is not null)
                    {
                        // Ошибка обработки: НЕ коммитим и НЕ читаем дальше —
                        // возвращаем позицию к упавшему сообщению, Kafka
                        // доставит его повторно после паузы.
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