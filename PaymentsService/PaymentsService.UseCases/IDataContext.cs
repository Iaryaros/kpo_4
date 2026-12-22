using PaymentsService.Models;

namespace PaymentsService.UseCases;

public sealed class AccountAlreadyExistsException : Exception { }

public interface IDataContext
{
    IQueryable<Account> Accounts { get; }
    IQueryable<Transaction> Transactions { get; }
    IQueryable<ProcessedMessage> ProcessedMessages { get; }
    IQueryable<OutboxMessage> Outbox { get; }

    void Add<TEntity>(TEntity entity) where TEntity : class;
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken cancellationToken = default);
    Task CreditAsync(Guid accountId, decimal amount, CancellationToken cancellationToken = default);
    Task<int> DebitAsync(Guid accountId, decimal amount, CancellationToken cancellationToken = default);

    /// <summary>
    /// Захватывает до <paramref name="take"/> необработанных outbox-сообщений
    /// блокировкой FOR UPDATE SKIP LOCKED: конкурентные экземпляры сервиса
    /// получают непересекающиеся наборы строк. Вызывать внутри транзакции.
    /// </summary>
    Task<List<OutboxMessage>> LockPendingOutboxAsync(int take, CancellationToken cancellationToken = default);
}