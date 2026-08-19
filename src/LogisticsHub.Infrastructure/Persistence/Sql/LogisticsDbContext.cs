using LogisticsHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LogisticsHub.Infrastructure.Persistence.Sql;

/// <summary>
/// Store de escritura. Solo expone la raíz de agregado: los TrackingEvent se
/// alcanzan a través del Shipment, nunca por separado.
/// </summary>
public sealed class LogisticsDbContext : DbContext
{
    public LogisticsDbContext(DbContextOptions<LogisticsDbContext> options) : base(options) { }

    public DbSet<Shipment> Shipments => Set<Shipment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LogisticsDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
