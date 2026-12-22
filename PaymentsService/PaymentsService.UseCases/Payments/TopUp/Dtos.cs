namespace PaymentsService.UseCases.Payments.TopUp;

public sealed record TopUpRequest(Guid UserId, decimal Amount);

public sealed record TopUpResponse(Guid AccountId, Guid UserId, decimal NewBalance);