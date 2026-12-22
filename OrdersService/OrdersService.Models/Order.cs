namespace OrdersService.Models;

public enum OrderStatus
{
    New = 0,
    PendingPayment = 1,
    Paid = 2,
    PaymentFailed = 3,
    Cancelled = 4,
}

public sealed class Order
{
    private Order()
    {
    }

    public Order(Guid id, Guid userId, decimal amount, DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        Amount = amount;
        Status = OrderStatus.PendingPayment;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public decimal Amount { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public void MarkPaid()
    {
        if (Status != OrderStatus.PendingPayment)
        {
            throw new InvalidOperationException("order is not awaiting payment");
        }

        Status = OrderStatus.Paid;
    }

    public void MarkPaymentFailed()
    {
        if (Status != OrderStatus.PendingPayment)
        {
            throw new InvalidOperationException("order is not awaiting payment");
        }

        Status = OrderStatus.PaymentFailed;
    }
}