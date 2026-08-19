using LogisticsHub.Domain.Entities;
using LogisticsHub.Domain.Enums;
using LogisticsHub.Domain.ValueObjects;
using LogisticsHub.Infrastructure.Persistence.Sql;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LogisticsHub.Application.Tests;

/// <summary>
/// Prueba el mapeo contra una SQLite en memoria. Cubre el caso que los tests con
/// mocks no ven: que agregar un hito al agregado se traduzca en un INSERT y no
/// en un UPDATE sobre una fila inexistente.
/// </summary>
public class ShipmentPersistenceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<LogisticsDbContext> _options;

    public ShipmentPersistenceTests()
    {
        // La conexión se mantiene abierta: al cerrarla, SQLite descarta la base en memoria.
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<LogisticsDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var contexto = new LogisticsDbContext(_options);
        contexto.Database.EnsureCreated();
    }

    private static Shipment CrearEnvio() => Shipment.Create(
        new Address("Av. Corrientes 1000", "Buenos Aires", "AR", "C1043"),
        new Address("Rua Augusta 500", "Sao Paulo", "BR", "01304"),
        "DHL",
        12.5m);

    [Fact]
    public async Task Agregar_persisteElEnvioConSuPrimerHitoYLasDireccionesAplanadas()
    {
        var envio = CrearEnvio();

        await using (var contexto = new LogisticsDbContext(_options))
        {
            contexto.Shipments.Add(envio);
            await contexto.SaveChangesAsync();
        }

        await using var verificacion = new LogisticsDbContext(_options);
        var guardado = await verificacion.Shipments
            .Include(s => s.TrackingHistory)
            .FirstAsync(s => s.Id == envio.Id);

        Assert.Equal(ShipmentStatus.Created, guardado.Status);
        Assert.Equal("Buenos Aires", guardado.Origin.City);
        Assert.Equal("Sao Paulo", guardado.Destination.City);
        Assert.Single(guardado.TrackingHistory);
    }

    [Fact]
    public async Task ChangeStatus_sobreUnEnvioYaPersistido_insertaElHitoNuevo()
    {
        var envio = CrearEnvio();

        await using (var contexto = new LogisticsDbContext(_options))
        {
            contexto.Shipments.Add(envio);
            await contexto.SaveChangesAsync();
        }

        // Se recarga en un contexto nuevo, como hace el handler en producción.
        await using (var contexto = new LogisticsDbContext(_options))
        {
            var cargado = await contexto.Shipments
                .Include(s => s.TrackingHistory)
                .FirstAsync(s => s.Id == envio.Id);

            cargado.ChangeStatus(ShipmentStatus.PickedUp, "Hub Buenos Aires");

            // Si el hito nuevo se mapeara como UPDATE en vez de INSERT, esto explota
            // con DbUpdateConcurrencyException: 1 fila esperada, 0 afectadas.
            await contexto.SaveChangesAsync();
        }

        await using var verificacion = new LogisticsDbContext(_options);
        var guardado = await verificacion.Shipments
            .Include(s => s.TrackingHistory)
            .FirstAsync(s => s.Id == envio.Id);

        Assert.Equal(ShipmentStatus.PickedUp, guardado.Status);
        Assert.Equal(2, guardado.TrackingHistory.Count);
        Assert.Equal("Hub Buenos Aires", guardado.TrackingHistory.Last().Location);
    }

    [Fact]
    public void TrackingNumber_tieneIndiceUnico()
    {
        using var contexto = new LogisticsDbContext(_options);

        var indice = contexto.Model.FindEntityType(typeof(Shipment))!.GetIndexes().Single();

        Assert.True(indice.IsUnique);
        Assert.Equal(nameof(Shipment.TrackingNumber), indice.Properties.Single().Name);
    }

    public void Dispose() => _connection.Dispose();
}
