using System.Text;
using Confluent.Kafka;

namespace PaymentsService.Infrastructure.Kafka;

// Сериализатор Guid-ключа: стабильное строковое представление.
internal sealed class GuidKeySerializer : ISerializer<Guid>
{
    public byte[] Serialize(Guid data, SerializationContext context)
    {
        return Encoding.UTF8.GetBytes(data.ToString());
    }
}