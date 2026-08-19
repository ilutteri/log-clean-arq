using LogisticsHub.Domain.Enums;

namespace LogisticsHub.Domain.Entities;

/// <summary>
/// Hito del recorrido de un envío. Se genera automáticamente en cada cambio de
/// estado del agregado; nunca se crea ni se modifica por fuera de <see cref="Shipment"/>.
/// </summary>
public sealed class TrackingEvent
{
    public Guid Id { get; private set; }
    public ShipmentStatus Status { get; private set; }
    public string Location { get; private set; } = string.Empty;
    public DateTime OccurredAt { get; private set; }

    // Constructor sin parámetros requerido por EF Core para materializar la entidad.
    private TrackingEvent() { }

    internal TrackingEvent(ShipmentStatus status, string location, DateTime occurredAt)
    {
        Id = Guid.NewGuid();
        Status = status;
        Location = location;
        OccurredAt = occurredAt;
    }
}
