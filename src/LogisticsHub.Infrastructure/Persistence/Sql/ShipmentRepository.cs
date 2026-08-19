using LogisticsHub.Application.Interfaces;
using LogisticsHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LogisticsHub.Infrastructure.Persistence.Sql;

/// <summary>
/// Implementación del repositorio sobre EF Core. El DbContext ya es la unidad de
/// trabajo, así que no hace falta un IUnitOfWork aparte.
/// </summary>
public sealed class ShipmentRepository : IShipmentRepository
{
    private readonly LogisticsDbContext _context;

    public ShipmentRepository(LogisticsDbContext context) => _context = context;

    public Task<Shipment?> GetByIdAsync(Guid id, CancellationToken ct) =>
        // Include del historial: el agregado se carga completo o no se carga.
        _context.Shipments
            .Include(s => s.TrackingHistory)
            .FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task AddAsync(Shipment shipment, CancellationToken ct) =>
        await _context.Shipments.AddAsync(shipment, ct);

    public Task SaveChangesAsync(CancellationToken ct) => _context.SaveChangesAsync(ct);
}
