namespace PaymentsService.UseCases.Payments.CreateAccount;

public interface ICreateAccountRequestHandler
{
    Task<AccountResponse> HandleAsync(CreateAccountRequest request, CancellationToken cancellationToken);
}