using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PaymentsService.UseCases.Payments.ProcessOutbox;

namespace PaymentsService.Infrastructure.Kafka;

// Фоновая задача: раз в секунду публикует незобработанный outbox в Kafka.
internal sealed class OutboxProcessorJob(
    IServiceScopeFactory serviceScopeFactory,
    ILogger<OutboxProcessorJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    using var scope = serviceScopeFactory.CreateScope();
                    var processor = scope.ServiceProvider.GetRequiredService<IOutboxProcessor>();
                    await processor.ProcessAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception e)
                {
                    logger.LogError(e, "outbox processing failed");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // нормальное завершение при остановке приложения
        }
    }
}