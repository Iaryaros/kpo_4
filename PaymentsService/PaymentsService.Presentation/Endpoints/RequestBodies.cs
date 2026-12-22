namespace PaymentsService.Presentation.Endpoints;

public sealed record CreateAccountRequestBody(Guid UserId);

public sealed record TopUpRequestBody(Guid UserId, decimal Amount);