namespace LogisticsHub.Application.Interfaces;

/// <summary>
/// Publicación de eventos de integración. La firma no menciona Kafka a propósito:
/// Application no sabe qué transporte hay del otro lado. La implementación vive
/// en Infrastructure/Kafka/Publishing.
/// </summary>
public interface IEventPublisher
{
    /// <summary>
    /// Publica el evento. La clave determina la partición, así que usar el id del
    /// envío garantiza que sus eventos se procesen en orden.
    /// </summary>
    Task PublishAsync<T>(string key, T evento, CancellationToken ct) where T : notnull;
}
