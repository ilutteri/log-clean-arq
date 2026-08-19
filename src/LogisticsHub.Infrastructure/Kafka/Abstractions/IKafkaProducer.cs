namespace LogisticsHub.Infrastructure.Kafka.Abstractions;

/// <summary>
/// Contrato de publicación de la librería interna de Kafka. Aísla al resto de
/// Infrastructure de los tipos de Confluent.Kafka: si mañana cambia el cliente,
/// solo se reescribe KafkaProducer.
/// </summary>
public interface IKafkaProducer
{
    /// <summary>
    /// Serializa el mensaje a JSON y lo publica en el topic. El nombre del tipo
    /// viaja en el header 'event-type' para que el consumidor sepa a quién despachar.
    /// </summary>
    Task ProduceAsync<T>(string topic, string key, T mensaje, CancellationToken ct) where T : notnull;
}
