using System.Text;
using Confluent.Kafka;
using LogisticsHub.Infrastructure.Kafka.Abstractions;
using LogisticsHub.Infrastructure.Kafka.Serialization;
using Microsoft.Extensions.Logging;

namespace LogisticsHub.Infrastructure.Kafka.Producer;

/// <summary>
/// Implementación del productor sobre Confluent.Kafka. Es singleton y el
/// IProducer subyacente es thread-safe, así que se comparte entre requests.
/// </summary>
public sealed class KafkaProducer : IKafkaProducer, IDisposable
{
    /// <summary>Header con el nombre del tipo del evento, usado para el despacho en el consumidor.</summary>
    public const string EventTypeHeader = "event-type";

    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaProducer> _logger;

    public KafkaProducer(IProducer<string, string> producer, ILogger<KafkaProducer> logger)
    {
        _producer = producer;
        _logger = logger;
    }

    public async Task ProduceAsync<T>(string topic, string key, T mensaje, CancellationToken ct) where T : notnull
    {
        var eventType = typeof(T).Name;

        var message = new Message<string, string>
        {
            Key = key,
            Value = KafkaJsonSerializer.Serialize(mensaje),
            Headers = [new Header(EventTypeHeader, Encoding.UTF8.GetBytes(eventType))]
        };

        try
        {
            var resultado = await _producer.ProduceAsync(topic, message, ct);

            _logger.LogInformation(
                "Evento {EventType} publicado en {TopicPartitionOffset} (key {Key})",
                eventType, resultado.TopicPartitionOffset, key);
        }
        catch (ProduceException<string, string> ex)
        {
            _logger.LogError(ex, "Falló la publicación de {EventType} con key {Key}", eventType, key);
            throw;
        }
    }

    public void Dispose()
    {
        // Da tiempo a que se vacíe el buffer interno antes de cerrar.
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
