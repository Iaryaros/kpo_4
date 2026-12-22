using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PaymentsService.Models;
using PaymentsService.UseCases.Payments.PublishPaymentResult;

namespace PaymentsService.UseCases.Payments.ProcessOrderCreated;

internal sealed class ProcessOrderCreatedRequestHandler(
    IDataContext db,
    TimeProvider timeProvider) : IProcessOrderCreatedRequestHandler
{
    public async Task HandleAsync(OrderCreatedMessage message, CancellationToken cancellationToken)
    {
        if (message.OrderId == Guid.Empty || message.MessageId == Guid.Empty ||
            message.UserId == Guid.Empty || message.Amount <= 0)
        {
            throw new ArgumentException("Invalid order event");
        }

        await db.ExecuteInTransactionAsync(async () =>
        {
            // Один исход на заказ, включая отказы. Уникальные ключи защищают
            // от гонки между проверкой и записью, откатывая всю транзакцию.
            if (await db.ProcessedMessages.AnyAsync(m => m.MessageId == message.MessageId, cancellationToken)
                || await db.Outbox.AnyAsync(m => m.Id == message.OrderId, cancellationToken)
                || await db.Transactions.AnyAsync(t => t.OrderId == message.OrderId, cancellationToken))
            {
                return;
            }

            var account = await db.Accounts.SingleOrDefaultAsync(a => a.UserId == message.UserId, cancellationToken);
            var paid = account != null && await db.DebitAsync(account.Id, message.Amount, cancellationToken) == 1;
            var now = timeProvider.GetUtcNow();
            if (paid)
            {
                db.Add(new Transaction(Guid.NewGuid(), account!.Id, message.OrderId, -message.Amount, now));
            }

            var reason = paid ? null : account == null ? "account not found" : "insufficient funds";
            var result = new PaymentResult(message.MessageId, message.OrderId, message.UserId, paid, reason);
            db.Add(new ProcessedMessage(message.MessageId, now));
            db.Add(new OutboxMessage(message.OrderId, PaymentResultMessage.Type, JsonSerializer.Serialize(result), now));
            await db.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }
}