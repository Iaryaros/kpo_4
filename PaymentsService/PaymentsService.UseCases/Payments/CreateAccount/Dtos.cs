namespace PaymentsService.UseCases.Payments.CreateAccount;

public sealed record CreateAccountRequest(Guid UserId);

public sealed record AccountResponse(Guid AccountId, Guid UserId, decimal Balance);