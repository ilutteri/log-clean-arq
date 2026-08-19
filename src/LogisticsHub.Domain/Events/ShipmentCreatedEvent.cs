using LogisticsHub.Domain.ValueObjects;

namespace LogisticsHub.Domain.Events;

/// <summary>
/// Se publica al dar de alta un envío. Lleva el estado completo porque el
/// consumidor lo usa para crear el documento del read model desde cero.
/// </summary>
public sealed record ShipmentCreatedEvent(
    Guid EventId,
    Guid ShipmentId,
    string TrackingNumber,
    Address Origin,
    Address Destination,
    string Carrier,
    decimal WeightKg,
    DateTime OccurredAt);
