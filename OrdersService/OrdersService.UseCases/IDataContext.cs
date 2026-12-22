using OrdersService.Models;

namespace OrdersService.UseCases;

public interface IDataContext
{
    IQueryable<Order> Orders { get; }
    IQueryable<OutboxMessage> Outbox { get; }

    void Add<TEntity>(TEntity entity) where TEntity : class;
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken cancellationToken = default);

    /// <summary>
    /// Захватывает до <paramref name="take"/> необработанных outbox-сообщений
    /// блокировкой FOR UPDATE SKIP LOCKED: конкурентные экземпляры сервиса
    /// получают непересекающиеся наборы строк. Вызывать внутри транзакции.
    /// </summary>
    Task<List<OutboxMessage>> LockPendingOutboxAsync(int take, CancellationToken cancellationToken = default);
}