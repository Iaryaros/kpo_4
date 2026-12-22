namespace PaymentsService.Models;

// Transactional Inbox: журнал обработанных сообщений. Уникальный ключ —
// MessageId из Kafka. Повторная доставка того же сообщения отбрасывается
// ещё до бизнес-обработки => effectively exactly once.
public sealed class ProcessedMessage
{
    private ProcessedMessage()
    {
    }

    public ProcessedMessage(Guid messageId, DateTimeOffset processedAt)
    {
        MessageId = messageId;
        ProcessedAt = processedAt;
    }

    public Guid MessageId { get; private set; }
    public DateTimeOffset ProcessedAt { get; private set; }
}