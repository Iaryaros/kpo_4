using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrdersService.Infrastructure.Data;
using OrdersService.Infrastructure.Kafka;
using OrdersService.Infrastructure.Kafka.Dtos;
using OrdersService.UseCases;
using OrdersService.UseCases.Orders.ProcessOutbox;

namespace OrdersService.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<OrdersServiceDbContext>((serviceProvider, builder) =>
        {
            var connectionString = serviceProvider.GetRequiredService<IConfiguration>()
                .GetConnectionString("Default");

            builder.UseNpgsql(connectionString);
        });

        services.AddScoped<IDataContext>(sp => sp.GetRequiredService<OrdersServiceDbContext>());

        // Producer: outbox -> Kafka.
        services.AddOptions<KafkaProducerOptions>()
            .BindConfiguration("KafkaProducer")
            .ValidateOnStart();

        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<KafkaProducerOptions>>();

            var config = new ProducerConfig
            {
                BootstrapServers = options.Value.BootstrapServers,
                Acks = Acks.All,
                EnableIdempotence = true,
            };

            return new ProducerBuilder<Guid, string>(config)
                .SetKeySerializer(new GuidKeySerializer())
                .SetValueSerializer(new StringValueSerializer())
                .Build();
        });

        services.AddSingleton<IMessagePublisher, OutboxPublisher>();
        services.AddHostedService<OutboxProcessorJob>();

        // Consumer: Kafka (payments results) -> статус заказа.
        services.AddOptions<KafkaConsumerOptions>()
            .BindConfiguration("KafkaConsumer")
            .ValidateOnStart();

        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<KafkaConsumerOptions>>();

            var config = new ConsumerConfig
            {
                BootstrapServers = options.Value.BootstrapServers,
                GroupId = options.Value.GroupId,
                AutoOffsetReset = AutoOffsetReset.Earliest,
                EnableAutoCommit = false, // ручной коммит: сначала обработка, потом commit
            };

            return new ConsumerBuilder<Ignore, PaymentResultDto?>(config)
                .SetValueDeserializer(new JsonValueDeserializer<PaymentResultDto>())
                .Build();
        });

        services.AddHostedService<PaymentResultsConsumer>();

        return services;
    }
}