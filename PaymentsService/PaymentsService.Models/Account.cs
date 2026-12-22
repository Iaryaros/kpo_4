namespace PaymentsService.Models;

// Счёт пользователя. Balance изменяется только атомарной инструкцией
// Compare-and-Save (UPDATE ... WHERE balance = expected) — параллельные
// операции не ломают учёт.
public sealed class Account
{
    private Account()
    {
    }

    public Account(Guid id, Guid userId, decimal balance, DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        Balance = balance;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public decimal Balance { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
}