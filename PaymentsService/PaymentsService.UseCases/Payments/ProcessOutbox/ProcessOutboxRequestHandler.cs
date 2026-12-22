using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PaymentsService.Models;
using PaymentsService.UseCases.Payments.PublishPaymentResult;

namespace PaymentsService.UseCases.Payments.ProcessOutbox;

// Фоновая задача: публикует незобработанные outbox-сообщения в Kafka
// и помечает их обработанными. At-least-once: возможен дубль доставки,
// Orders дедуплицирует по статусу заказа (идемпотентный обработчик).
//
// Конкурентный захват: строки берутся SELECT ... FOR UPDATE SKIP LOCKED
// внутри транзакции. Несколько экземпляров сервиса одновременно читают
// outbox, но каждый захватывает только незалоченные строки — одна и та
// же запись не публикуется дважды; если публикация упала до коммита,
// блокировка снимается и сообщение подберёт следующий проход.
internal sealed class ProcessOutboxRequestHandler(
    IDataContext db,
    IPublishPaymentResultPublisher publisher,
    TimeProvider timeProvider) : IOutboxProcessor
{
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
                    await publisher.PublishAsync(
                        JsonSerializer.Deserialize<PaymentResult>(message.Payload) ?? throw new InvalidOperationException("bad outbox payload"),
                        cancellationToken);

                    message.MarkProcessed(timeProvider.GetUtcNow());
                }

                await db.SaveChangesAsync(cancellationToken);
            },
            cancellationToken);
    }
}