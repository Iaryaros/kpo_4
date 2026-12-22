namespace PaymentsService.UseCases.Payments.ProcessOutbox;

public interface IOutboxProcessor
{
    Task ProcessAsync(CancellationToken cancellationToken);
}