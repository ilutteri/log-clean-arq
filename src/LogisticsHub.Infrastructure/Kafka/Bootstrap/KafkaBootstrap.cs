using Confluent.Kafka;
using LogisticsHub.Application.Interfaces;
using LogisticsHub.Infrastructure.Kafka.Abstractions;
using LogisticsHub.Infrastructure.Kafka.Configuration;
using LogisticsHub.Infrastructure.Kafka.Consumer;
using LogisticsHub.Infrastructure.Kafka.Handlers;
using LogisticsHub.Infrastructure.Kafka.Publishing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LogisticsHub.Infrastructure.Kafka.Bootstrap;

/// <summary>
/// Registro de la librería interna de Kafka. Para atender un evento nuevo alcanza
/// con sumar otro IKafkaMessageHandler acá: el consumidor lo despacha solo.
/// </summary>
public static class KafkaBootstrap
{
    public static IServiceCollection AddKafka(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<KafkaSettings>(configuration.GetSection(KafkaSettings.SectionName));

        // El IProducer de Confluent es thread-safe y caro de crear: uno solo para toda la app.
        services.AddSingleton<IProducer<string, string>>(sp =>
        {
            var settings = configuration.GetSection(KafkaSettings.SectionName).Get<KafkaSettings>()
                           ?? new KafkaSettings();

            return new ProducerBuilder<string, string>(new ProducerConfig
            {
                BootstrapServers = settings.BootstrapServers,
                // Espera el ack de todas las réplicas: no se pierde un evento por caída de un broker.
                Acks = Acks.All,
                EnableIdempotence = true
            }).Build();
        });

        services.AddSingleton<IKafkaProducer, Producer.KafkaProducer>();
        services.AddSingleton<IEventPublisher, KafkaEventPublisher>();

        // Handlers de consumo: scoped porque dependen del read store.
        services.AddScoped<IKafkaMessageHandler, ShipmentCreatedMessageHandler>();
        services.AddScoped<IKafkaMessageHandler, ShipmentStatusChangedMessageHandler>();

        services.AddHostedService<KafkaConsumerService>();

        return services;
    }
}
