using LogisticsHub.Application.Shipments.Dtos;
using LogisticsHub.Domain.Enums;

namespace LogisticsHub.Application.Interfaces;

/// <summary>
/// Acceso al read model (Mongo). Las queries leen de acá; el consumidor de Kafka
/// es quien lo mantiene actualizado. La implementación vive en Infrastructure/Persistence/Mongo.
/// </summary>
public interface IShipmentReadStore
{
    Task<ShipmentDto?> GetAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<TrackingEventDto>> GetTrackingAsync(Guid id, CancellationToken ct);

    /// <summary>Crea o reemplaza el documento completo del envío.</summary>
    Task UpsertAsync(ShipmentDto shipment, CancellationToken ct);

    /// <summary>Agrega un hito al historial y actualiza el estado actual del documento.</summary>
    Task AppendTrackingAsync(Guid id, TrackingEventDto evento, ShipmentStatus status, CancellationToken ct);
}
