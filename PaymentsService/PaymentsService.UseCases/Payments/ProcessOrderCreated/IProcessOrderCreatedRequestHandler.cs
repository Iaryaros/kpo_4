namespace PaymentsService.UseCases.Payments.ProcessOrderCreated;

public interface IProcessOrderCreatedRequestHandler
{
    Task HandleAsync(OrderCreatedMessage message, CancellationToken cancellationToken);
}