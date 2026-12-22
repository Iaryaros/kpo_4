using Microsoft.EntityFrameworkCore;
using PaymentsService.Models;

namespace PaymentsService.UseCases.Payments.GetBalance;

internal sealed class GetBalanceRequestHandler(IDataContext db) : IGetBalanceRequestHandler
{
    public async Task<BalanceResponse?> HandleAsync(GetBalanceRequest request, CancellationToken cancellationToken)
    {
        var account = await db.Accounts
            .SingleOrDefaultAsync(a => a.UserId == request.UserId, cancellationToken);

        return account is null
            ? null
            : new BalanceResponse(account.Id, account.UserId, account.Balance);
    }
}