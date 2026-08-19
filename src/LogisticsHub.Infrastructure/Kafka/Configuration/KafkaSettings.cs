namespace LogisticsHub.Infrastructure.Kafka.Configuration;

/// <summary>Configuración del cluster, bindeada desde la sección "Kafka" de appsettings.</summary>
public sealed class KafkaSettings
{
    public const string SectionName = "Kafka";

    public string BootstrapServers { get; set; } = "127.0.0.1:9092";
    public string Topic { get; set; } = "shipment-events";
    public string GroupId { get; set; } = "logistics-projector";
}
