using LogisticsHub.Domain.Enums;

namespace LogisticsHub.Application.Shipments.Dtos;

/// <summary>Hito del recorrido, tal como se devuelve al cliente.</summary>
public sealed record TrackingEventDto(ShipmentStatus Status, string Location, DateTime OccurredAt);
