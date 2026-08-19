namespace LogisticsHub.Infrastructure.Kafka.Abstractions;

/// <summary>
/// Contrato de consumo de la librería interna. Cada implementación atiende un
/// tipo de evento; el consumidor genérico despacha según el header 'event-type'.
/// </summary>
public interface IKafkaMessageHandler
{
    /// <summary>Valor del header 'event-type' que este handler atiende.</summary>
    string EventType { get; }

    /// <summary>Procesa el payload crudo del mensaje (JSON).</summary>
    Task HandleAsync(string payload, CancellationToken ct);
}
