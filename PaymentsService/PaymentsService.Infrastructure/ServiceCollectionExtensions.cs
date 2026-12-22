using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PaymentsService.Infrastructure.Data;
using PaymentsService.Infrastructure.Kafka;
using PaymentsService.Infrastructure.Kafka.Dtos;
using PaymentsService.UseCases;
using PaymentsService.UseCases.Payments.PublishPaymentResult;

namespace PaymentsService.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<PaymentsServiceDbContext>((serviceProvider, builder) =>
        {
            var connectionString = serviceProvider.GetRequiredService<IConfiguration>()
                .GetConnectionString("Default");

            builder.UseNpgsql(connectionString);
        });

        services.AddScoped<IDataContext>(sp => sp.GetRequiredService<PaymentsServiceDbContext>());

        // Consumer: Kafka (orders.created) -> списание (inbox).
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

            return new ConsumerBuilder<Ignore, OrderCreatedDto?>(config)
                .SetValueDeserializer(new JsonValueDeserializer<OrderCreatedDto>())
                .Build();
        });

        services.AddHostedService<OrdersConsumer>();

        // Producer: outbox (payment results) -> Kafka.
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

            return new ProducerBuilder<Guid, PaymentResultDto>(config)
                .SetKeySerializer(new GuidKeySerializer())
                .SetValueSerializer(new JsonValueSerializer<PaymentResultDto>())
                .Build();
        });

        services.AddSingleton<IPublishPaymentResultPublisher, PaymentResultPublisher>();
        services.AddHostedService<OutboxProcessorJob>();

        return services;
    }
}