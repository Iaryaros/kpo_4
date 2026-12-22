using Microsoft.EntityFrameworkCore;
using PaymentsService.Models;

namespace PaymentsService.UseCases.Payments.CreateAccount;

internal sealed class CreateAccountRequestHandler(
    IDataContext db,
    TimeProvider timeProvider) : ICreateAccountRequestHandler
{
    public async Task<AccountResponse> HandleAsync(CreateAccountRequest request, CancellationToken cancellationToken)
    {
        var account = new Account(Guid.NewGuid(), request.UserId, 0, timeProvider.GetUtcNow());

        db.Add(account);
        await db.SaveChangesAsync(cancellationToken);

        return new AccountResponse(account.Id, account.UserId, account.Balance);
    }
}