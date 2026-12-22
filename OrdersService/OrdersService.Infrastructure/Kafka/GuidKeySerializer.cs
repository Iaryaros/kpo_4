using System.Text;
using Confluent.Kafka;

namespace OrdersService.Infrastructure.Kafka;

// Сериализатор Guid-ключа: стабильное строковое представление.
internal sealed class GuidKeySerializer : ISerializer<Guid>
{
    public byte[] Serialize(Guid data, SerializationContext context)
    {
        return Encoding.UTF8.GetBytes(data.ToString());
    }
}

// Outbox-payload уже сериализован в JSON заранее: отправляем как сырой UTF-8.
internal sealed class StringValueSerializer : ISerializer<string>
{
    public byte[] Serialize(string data, SerializationContext context)
    {
        return Encoding.UTF8.GetBytes(data);
    }
}