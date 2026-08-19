using LogisticsHub.Application.Interfaces;
using LogisticsHub.Infrastructure.Kafka.Abstractions;
using LogisticsHub.Infrastructure.Kafka.Configuration;
using Microsoft.Extensions.Options;

namespace LogisticsHub.Infrastructure.Kafka.Publishing;

/// <summary>
/// Puente entre la interfaz que declara Application (IEventPublisher) y la
/// librería interna de Kafka. Es el único punto donde se resuelve a qué topic va
/// cada evento, así que Application nunca conoce nombres de topics.
/// </summary>
public sealed class KafkaEventPublisher : IEventPublisher
{
    private readonly IKafkaProducer _producer;
    private readonly KafkaSettings _settings;

    public KafkaEventPublisher(IKafkaProducer producer, IOptions<KafkaSettings> settings)
    {
        _producer = producer;
        _settings = settings.Value;
    }

    public Task PublishAsync<T>(string key, T evento, CancellationToken ct) where T : notnull =>
        _producer.ProduceAsync(_settings.Topic, key, evento, ct);
}
