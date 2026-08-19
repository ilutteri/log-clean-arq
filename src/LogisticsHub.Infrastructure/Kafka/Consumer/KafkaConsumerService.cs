using System.Text;
using Confluent.Kafka;
using LogisticsHub.Infrastructure.Kafka.Abstractions;
using LogisticsHub.Infrastructure.Kafka.Configuration;
using LogisticsHub.Infrastructure.Kafka.Producer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LogisticsHub.Infrastructure.Kafka.Consumer;

/// <summary>
/// Consumidor genérico de la librería interna. No sabe nada de envíos: lee el
/// header 'event-type' y despacha al IKafkaMessageHandler que lo declare.
/// Para atender un evento nuevo alcanza con registrar otro handler.
/// </summary>
public sealed class KafkaConsumerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly KafkaSettings _settings;
    private readonly ILogger<KafkaConsumerService> _logger;

    public KafkaConsumerService(
        IServiceScopeFactory scopeFactory,
        IOptions<KafkaSettings> settings,
        ILogger<KafkaConsumerService> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = settings.Value;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Consume() es bloqueante: va a un hilo propio para no frenar el arranque del host.
        return Task.Run(() => ConsumirAsync(stoppingToken), stoppingToken);
    }

    private async Task ConsumirAsync(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = _settings.BootstrapServers,
            GroupId = _settings.GroupId,
            // Earliest para que un consumidor nuevo reconstruya el read model desde el principio.
            AutoOffsetReset = AutoOffsetReset.Earliest,
            // Commit manual: solo se avanza el offset después de proyectar en Mongo.
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config)
            .SetErrorHandler((_, error) => _logger.LogError("Error del consumidor Kafka: {Reason}", error.Reason))
            .Build();

        consumer.Subscribe(_settings.Topic);
        _logger.LogInformation("Consumidor suscripto al topic {Topic} con grupo {GroupId}",
            _settings.Topic, _settings.GroupId);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var resultado = consumer.Consume(stoppingToken);
                if (resultado?.Message is null)
                    continue;

                await ProcesarAsync(resultado, stoppingToken);

                // ponytail: commit después de procesar (at-least-once). El upsert es
                // idempotente, pero el push del tracking puede duplicar en un redelivery.
                // Mejora: deduplicar por eventId dentro del array antes del push.
                consumer.Commit(resultado);
            }
            catch (OperationCanceledException)
            {
                break; // Apagado normal del host.
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Error al consumir del topic {Topic}", _settings.Topic);
            }
            catch (Exception ex)
            {
                // No se commitea: el mensaje se vuelve a entregar en el próximo ciclo.
                _logger.LogError(ex, "Error al procesar el mensaje; no se avanza el offset");
            }
        }

        consumer.Close();
    }

    private async Task ProcesarAsync(ConsumeResult<string, string> resultado, CancellationToken ct)
    {
        var eventType = LeerEventType(resultado.Message.Headers);

        if (eventType is null)
        {
            _logger.LogWarning("Mensaje sin header '{Header}' en offset {Offset}; se descarta",
                KafkaProducer.EventTypeHeader, resultado.Offset);
            return;
        }

        // Scope propio por mensaje: los handlers dependen de servicios scoped.
        using var scope = _scopeFactory.CreateScope();

        var handler = scope.ServiceProvider
            .GetServices<IKafkaMessageHandler>()
            .FirstOrDefault(h => h.EventType == eventType);

        if (handler is null)
        {
            _logger.LogWarning("Sin handler registrado para el evento {EventType}; se descarta", eventType);
            return;
        }

        await handler.HandleAsync(resultado.Message.Value, ct);
        _logger.LogInformation("Evento {EventType} procesado (key {Key})", eventType, resultado.Message.Key);
    }

    private static string? LeerEventType(Headers? headers)
    {
        if (headers is not null && headers.TryGetLastBytes(KafkaProducer.EventTypeHeader, out var bytes))
            return Encoding.UTF8.GetString(bytes);

        return null;
    }
}
