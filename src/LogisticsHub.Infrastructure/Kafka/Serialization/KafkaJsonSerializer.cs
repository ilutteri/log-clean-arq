using System.Text.Json;
using System.Text.Json.Serialization;

namespace LogisticsHub.Infrastructure.Kafka.Serialization;

/// <summary>
/// Contrato de serialización del bus, definido en un solo lugar. Productor y
/// consumidor comparten estas opciones; si divergen, los mensajes dejan de leerse.
/// </summary>
public static class KafkaJsonSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        // Los enums viajan como texto: un reordenamiento del enum no rompe
        // los mensajes ya publicados en el topic.
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Serialize<T>(T valor) => JsonSerializer.Serialize(valor, Options);

    public static T? Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);
}
