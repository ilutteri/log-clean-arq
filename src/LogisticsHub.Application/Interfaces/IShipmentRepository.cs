using LogisticsHub.Domain.Entities;

namespace LogisticsHub.Application.Interfaces;

/// <summary>
/// Acceso al store de escritura (SQL). Trabaja con la entidad de dominio, no con DTOs.
/// La implementación vive en Infrastructure/Persistence/Sql.
/// </summary>
public interface IShipmentRepository
{
    /// <summary>Trae el envío con su historial de tracking, o null si no existe.</summary>
    Task<Shipment?> GetByIdAsync(Guid id, CancellationToken ct);

    Task AddAsync(Shipment shipment, CancellationToken ct);

    /// <summary>Confirma los cambios pendientes de la unidad de trabajo.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}
