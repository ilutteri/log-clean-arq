namespace LogisticsHub.Infrastructure.Persistence.Mongo;

/// <summary>Configuración del read model, bindeada desde la sección "Mongo" de appsettings.</summary>
public sealed class MongoSettings
{
    public const string SectionName = "Mongo";

    public string ConnectionString { get; set; } = "mongodb://127.0.0.1:27017";
    public string Database { get; set; } = "logistics";
    public string ShipmentsCollection { get; set; } = "shipments";
}
