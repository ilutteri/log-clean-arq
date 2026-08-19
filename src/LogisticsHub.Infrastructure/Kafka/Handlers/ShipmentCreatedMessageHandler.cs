using LogisticsHub.Application.Interfaces;
using LogisticsHub.Application.Shipments.Dtos;
using LogisticsHub.Domain.Enums;
using LogisticsHub.Domain.Events;
using LogisticsHub.Domain.ValueObjects;
using LogisticsHub.Infrastructure.Kafka.Abstractions;
using LogisticsHub.Infrastructure.Kafka.Serialization;
using Microsoft.Extensions.Logging;

namespace LogisticsHub.Infrastructure.Kafka.Handlers;

/// <summary>
/// Proyecta un envío recién creado al read model de Mongo.
/// Es la mitad "lectura" del CQRS: acá se cierra el ciclo SQL → Kafka → Mongo.
/// </summary>
public sealed class ShipmentCreatedMessageHandler : IKafkaMessageHandler
{
    private readonly IShipmentReadStore _readStore;
    private readonly ILogger<ShipmentCreatedMessageHandler> _logger;

    public ShipmentCreatedMessageHandler(
        IShipmentReadStore readStore,
        ILogger<ShipmentCreatedMessageHandler> logger)
    {
        _readStore = readStore;
        _logger = logger;
    }

    public string EventType => nameof(ShipmentCreatedEvent);

    public async Task HandleAsync(string payload, CancellationToken ct)
    {
        var evento = KafkaJsonSerializer.Deserialize<ShipmentCreatedEvent>(payload);

        if (evento is null)
        {
            _logger.LogWarning("Payload de {EventType} ilegible; se descarta", EventType);
            return;
        }

        var dto = new ShipmentDto(
            evento.ShipmentId,
            evento.TrackingNumber,
            MapearDireccion(evento.Origin),
            MapearDireccion(evento.Destination),
            evento.Carrier,
            ShipmentStatus.Created,
            evento.WeightKg,
            evento.OccurredAt,
            evento.OccurredAt,
            // El alta ya trae su primer hito: el envío nace registrado en origen.
            [new TrackingEventDto(ShipmentStatus.Created, evento.Origin.ToString(), evento.OccurredAt)]);

        await _readStore.UpsertAsync(dto, ct);

        _logger.LogInformation("Read model creado para el envío {ShipmentId}", evento.ShipmentId);
    }

    private static AddressDto MapearDireccion(Address direccion) =>
        new(direccion.Street, direccion.City, direccion.Country, direccion.PostalCode);
}
