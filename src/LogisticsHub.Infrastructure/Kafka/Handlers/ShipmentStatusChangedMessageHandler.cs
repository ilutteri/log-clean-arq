using LogisticsHub.Application.Interfaces;
using LogisticsHub.Application.Shipments.Dtos;
using LogisticsHub.Domain.Events;
using LogisticsHub.Infrastructure.Kafka.Abstractions;
using LogisticsHub.Infrastructure.Kafka.Serialization;
using Microsoft.Extensions.Logging;

namespace LogisticsHub.Infrastructure.Kafka.Handlers;

/// <summary>
/// Aplica un cambio de estado sobre el documento ya existente: agrega el hito al
/// historial y actualiza el estado actual.
/// </summary>
public sealed class ShipmentStatusChangedMessageHandler : IKafkaMessageHandler
{
    private readonly IShipmentReadStore _readStore;
    private readonly ILogger<ShipmentStatusChangedMessageHandler> _logger;

    public ShipmentStatusChangedMessageHandler(
        IShipmentReadStore readStore,
        ILogger<ShipmentStatusChangedMessageHandler> logger)
    {
        _readStore = readStore;
        _logger = logger;
    }

    public string EventType => nameof(ShipmentStatusChangedEvent);

    public async Task HandleAsync(string payload, CancellationToken ct)
    {
        var evento = KafkaJsonSerializer.Deserialize<ShipmentStatusChangedEvent>(payload);

        if (evento is null)
        {
            _logger.LogWarning("Payload de {EventType} ilegible; se descarta", EventType);
            return;
        }

        var hito = new TrackingEventDto(evento.Status, evento.Location, evento.OccurredAt);

        await _readStore.AppendTrackingAsync(evento.ShipmentId, hito, evento.Status, ct);

        _logger.LogInformation("Envío {ShipmentId} proyectado en estado {Status}",
            evento.ShipmentId, evento.Status);
    }
}
