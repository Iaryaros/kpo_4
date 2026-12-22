namespace PaymentsService.UseCases.Payments.GetBalance;

public sealed record GetBalanceRequest(Guid UserId);

public sealed record BalanceResponse(Guid AccountId, Guid UserId, decimal Balance);