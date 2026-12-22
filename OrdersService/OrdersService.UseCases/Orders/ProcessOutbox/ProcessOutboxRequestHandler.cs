using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrdersService.Models;
using OrdersService.UseCases.Orders.CreateOrder;

namespace OrdersService.UseCases.Orders.ProcessOutbox;

// Фоновая задача: перекладывает необработанные outbox-сообщения в Kafka
// и помечает их обработанными. Гарантия at-least-once: продьюсер может
// отправить одно и то же сообщение дважды, получатель дедуплицирует по ключу.
//
// Конкурентный захват: строки берутся SELECT ... FOR UPDATE SKIP LOCKED
// внутри транзакции. Несколько экземпляров сервиса (масштабирование по
// горизонтали) одновременно читают outbox, но каждый захватывает только
// незалоченные строки — одна и та же запись не публикуется дважды одним
// циклом; если публикация упала до коммита, блокировка снимается и
// сообщение подберёт следующий проход (или другой экземпляр).
internal sealed class ProcessOutboxRequestHandler(
    IDataContext db,
    IMessagePublisher publisher,
    TimeProvider timeProvider) : IOutboxProcessor
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = false };

    public async Task ProcessAsync(CancellationToken cancellationToken)
    {
        await db.ExecuteInTransactionAsync(
            async () =>
            {
                // Каноничный паттерн очереди задач в Postgres: LIMIT и
                // SKIP LOCKED работают вместе — экземпляр идёт по created_at,
                // захватывает первые свободные 100 строк, залоченные
                // конкурентами пропускает, не блокируясь.
                var locked = await db.LockPendingOutboxAsync(take: 100, cancellationToken);

                if (locked.Count == 0)
                {
                    return;
                }

                foreach (var message in locked)
                {
                    await publisher.PublishAsync(message.Id, message.Type, message.Payload, cancellationToken);

                    message.MarkProcessed(timeProvider.GetUtcNow());
                }

                await db.SaveChangesAsync(cancellationToken);
            },
            cancellationToken);
    }
}