namespace PaymentsService.UseCases.Payments.GetBalance;

public interface IGetBalanceRequestHandler
{
    Task<BalanceResponse?> HandleAsync(GetBalanceRequest request, CancellationToken cancellationToken);
}