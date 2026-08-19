using LogisticsHub.Domain.Enums;

namespace LogisticsHub.Domain.Events;

/// <summary>
/// Se publica en cada cambio de estado. Es un delta: el consumidor solo agrega
/// el hito al historial y actualiza el estado del documento.
/// </summary>
public sealed record ShipmentStatusChangedEvent(
    Guid EventId,
    Guid ShipmentId,
    ShipmentStatus Status,
    string Location,
    DateTime OccurredAt);
