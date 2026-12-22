namespace PaymentsService.UseCases.Payments.TopUp;

public interface ITopUpRequestHandler
{
    Task<TopUpResponse> HandleAsync(TopUpRequest request, CancellationToken cancellationToken);
}