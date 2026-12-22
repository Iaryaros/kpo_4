using Microsoft.EntityFrameworkCore;
using PaymentsService.Models;

namespace PaymentsService.UseCases.Payments.TopUp;

internal sealed class TopUpRequestHandler(
    IDataContext db,
    TimeProvider timeProvider) : ITopUpRequestHandler
{
    public async Task<TopUpResponse> HandleAsync(TopUpRequest request, CancellationToken cancellationToken)
    {
        if (request.Amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request.Amount), "amount must be positive");
        }

        var account = await db.Accounts
            .SingleOrDefaultAsync(a => a.UserId == request.UserId, cancellationToken)
            ?? throw new KeyNotFoundException("account not found");

        // Пополнение: атомарный инкремент + запись в журнал — в ОДНОЙ транзакции.
        // Инкремент не зависит от прочитанного значения, конкурентные операции
        // не ломают учёт. Баланс для ответа перечитываем из БД проекцией.

        await db.ExecuteInTransactionAsync(
            async () =>
            {
                await db.CreditAsync(account.Id, request.Amount, cancellationToken);
                db.Add(new Transaction(Guid.NewGuid(), account.Id, null, request.Amount, timeProvider.GetUtcNow()));
                await db.SaveChangesAsync(cancellationToken);
            },
            cancellationToken);

        var newBalance = await db.Accounts
            .Where(a => a.Id == account.Id)
            .Select(a => a.Balance)
            .FirstAsync(cancellationToken);

        return new TopUpResponse(account.Id, account.UserId, newBalance);
    }
}