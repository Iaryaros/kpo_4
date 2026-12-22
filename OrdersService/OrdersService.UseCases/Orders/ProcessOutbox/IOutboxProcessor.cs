namespace OrdersService.UseCases.Orders.ProcessOutbox;

public interface IOutboxProcessor
{
    Task ProcessAsync(CancellationToken cancellationToken);
}