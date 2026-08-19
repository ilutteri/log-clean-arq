using LogisticsHub.Domain.Enums;

namespace LogisticsHub.Application.Shipments.Dtos;

/// <summary>
/// Vista de lectura de un envío. Se arma en Mongo a partir de los eventos de
/// Kafka, así que no es la entidad de dominio sino su proyección desnormalizada.
/// </summary>
public sealed record ShipmentDto(
    Guid Id,
    string TrackingNumber,
    AddressDto Origin,
    AddressDto Destination,
    string Carrier,
    ShipmentStatus Status,
    decimal WeightKg,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<TrackingEventDto> Tracking);
