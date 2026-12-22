namespace PaymentsService.Models;

// Запись о движении денег по счёту. Для списаний OrderId задан и уникален
// (unique-индекс даёт exactly-once: второй insert того же заказа падает).
// Для пополнений OrderId = null (Postgres допускает много NULL в unique-индексе).
public sealed class Transaction
{
    private Transaction()
    {
    }

    public Transaction(Guid id, Guid accountId, Guid? orderId, decimal amount, DateTimeOffset createdAt)
    {
        Id = id;
        AccountId = accountId;
        OrderId = orderId;
        Amount = amount; // отрицательное = списание, положительное = пополнение
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid AccountId { get; private set; }
    public Guid? OrderId { get; private set; }
    public decimal Amount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}