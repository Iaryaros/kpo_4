using Microsoft.EntityFrameworkCore;
using OrdersService.Models;

namespace OrdersService.UseCases.Orders.UpdateOrderStatus;

// Результат оплаты приходит из Payments через Kafka. Обработчик идемпотентен:
// повторная доставка не меняет статус (MarkPaid/MarkPaymentFailed игнорируют
// уже переведённые в финальный статус заказы).
public sealed record PaymentResultMessage(
    Guid OrderId,
    Guid UserId,
    bool Success,
    string? FailureReason)
{
    public const string MessageType = "payment-result";
}

public interface IUpdateOrderStatusRequestHandler
{
    Task HandleAsync(PaymentResultMessage message, CancellationToken cancellationToken);
}

internal sealed class UpdateOrderStatusRequestHandler(IDataContext db) : IUpdateOrderStatusRequestHandler
{
    public async Task HandleAsync(PaymentResultMessage message, CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .SingleOrDefaultAsync(o => o.Id == message.OrderId, cancellationToken);

        if (order is null)
        {
            return;
        }

        if (order.Status != OrderStatus.PendingPayment)
        {
            // Дубликат доставки: статус уже финализирован, ничего не делаем.
            return;
        }

        if (message.Success)
        {
            order.MarkPaid();
        }
        else
        {
            order.MarkPaymentFailed();
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}