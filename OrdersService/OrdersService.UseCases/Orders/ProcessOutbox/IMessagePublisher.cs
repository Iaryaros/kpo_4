namespace OrdersService.UseCases.Orders.ProcessOutbox;

public interface IMessagePublisher
{
    Task PublishAsync(Guid messageId, string type, string payload, CancellationToken cancellationToken);
}