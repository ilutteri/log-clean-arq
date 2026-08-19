using LogisticsHub.Application.Interfaces;
using LogisticsHub.Infrastructure.Kafka.Bootstrap;
using LogisticsHub.Infrastructure.Persistence.Mongo;
using LogisticsHub.Infrastructure.Persistence.Sql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace LogisticsHub.Infrastructure.Bootstrap;

/// <summary>
/// Único punto donde las interfaces de Application se atan a sus implementaciones.
/// Si mañana el read model deja de ser Mongo, solo cambia esta clase.
/// </summary>
public static class InfrastructureBootstrap
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // --- Escritura: SQLite vía EF Core ---
        services.AddDbContext<LogisticsDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("Sqlite")));

        services.AddScoped<IShipmentRepository, ShipmentRepository>();

        // --- Lectura: Mongo ---
        // El driver 3.x no asume una representación de GUID: sin esto, cualquier
        // operación con un Guid falla con GuidRepresentation Unspecified.
        // Standard es el formato UUID que entiende cualquier cliente de Mongo.
        BsonSerializer.TryRegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));

        services.Configure<MongoSettings>(configuration.GetSection(MongoSettings.SectionName));

        services.AddSingleton<IMongoClient>(_ =>
        {
            var settings = configuration.GetSection(MongoSettings.SectionName).Get<MongoSettings>()
                           ?? new MongoSettings();
            return new MongoClient(settings.ConnectionString);
        });

        services.AddScoped<IShipmentReadStore, ShipmentReadStore>();

        // --- Mensajería: librería interna de Kafka (productor, consumidor y handlers) ---
        services.AddKafka(configuration);

        return services;
    }
}
