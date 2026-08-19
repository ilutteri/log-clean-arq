# LogisticsHub

Servicio de gestión de envíos construido con **Clean Architecture** sobre .NET 8.
Combina tres tecnologías de persistencia y mensajería, cada una con un rol definido:
**SQLite** como store transaccional de escritura, **MongoDB** como read model, y
**Kafka** como bus de eventos entre ambos.

---

## Arquitectura

```
┌─────────────────────────────────────────────────────────────┐
│  LogisticsHub.Api                                           │
│  Solo expone endpoints. Cada uno arma un mensaje y lo manda  │
│  al mediador. Sin lógica de negocio ni acceso a datos.       │
└───────────────────────────┬─────────────────────────────────┘
                            │  MediatR
┌───────────────────────────▼─────────────────────────────────┐
│  LogisticsHub.Application                                   │
│  Handlers (commands / queries), validadores y el pipeline.  │
│  Interfaces/ declara QUÉ necesita; no sabe cómo se resuelve. │
└───────────────────────────┬─────────────────────────────────┘
                            │
        ┌───────────────────┴───────────────────┐
        │                                       │
┌───────▼──────────────┐          ┌─────────────▼──────────────┐
│ LogisticsHub.Domain  │          │ LogisticsHub.Infrastructure│
│ Entidades, value     │◄─────────┤ Implementa las interfaces  │
│ objects y reglas.    │          │ de Application: EF Core,   │
│ No referencia nada.  │          │ MongoDB y la librería Kafka│
└──────────────────────┘          └────────────────────────────┘
```

Las dependencias apuntan siempre hacia adentro:

```
Api ─────► Application ─────► Domain
 └───────► Infrastructure ──► Application
```

### Responsabilidades por capa

| Capa | Contiene | No contiene |
|---|---|---|
| **Domain** | Agregado `Shipment`, `TrackingEvent`, `Address`, la máquina de estados, los eventos de integración | Nada de EF, Mongo, Kafka ni ASP.NET |
| **Application** | Handlers de MediatR, validadores de FluentValidation, DTOs y la carpeta `Interfaces/` | Ninguna implementación concreta |
| **Infrastructure** | EF Core + SQLite, MongoDB.Driver, la librería interna de Kafka, y el `Bootstrap/` que ata interfaces a implementaciones | Reglas de negocio |
| **Api** | Endpoints minimal API, Swagger, traducción de excepciones a HTTP | Lógica, queries, mensajería |

Cada capa tiene su carpeta **`Bootstrap/`** con el registro de sus propias dependencias.
`Program.cs` solo encadena `AddApplication()`, `AddInfrastructure()` y `AddApiServices()`.

---

## El flujo de un envío

```
POST /shipments
   │
   ├─► ValidationBehavior ............... FluentValidation, antes del handler
   ├─► CreateShipmentCommandHandler
   │      ├─► Shipment.Create() ......... Domain valida y genera el tracking number
   │      ├─► IShipmentRepository ....... INSERT en SQLite  (fuente de verdad)
   │      └─► IEventPublisher ........... publish en Kafka  (topic shipment-events)
   │
   ▼
KafkaConsumerService  (BackgroundService)
   ├─► lee el header 'event-type'
   ├─► despacha al IKafkaMessageHandler correspondiente
   └─► IShipmentReadStore ............... upsert en MongoDB (read model)

GET /shipments/{id}
   └─► GetShipmentByIdQueryHandler ...... lee de MongoDB, nunca de SQLite
```

**Por qué tres tecnologías y no una:** SQLite guarda el estado consistente y aplica
las reglas transaccionales. Mongo guarda el envío completo con su historial embebido,
así una consulta de tracking es una sola lectura por `_id` en vez de un join.
Kafka desacopla ambos: la escritura no espera a que la proyección termine, y el
historial de eventos permite reconstruir el read model desde cero.

---

## La librería de Kafka

`Infrastructure/Kafka/` es una librería interna que envuelve `Confluent.Kafka`.
Ningún otro archivo del proyecto ve los tipos del cliente de Confluent.

```
Kafka/
  Abstractions/     IKafkaProducer, IKafkaMessageHandler
  Configuration/    KafkaSettings
  Serialization/    KafkaJsonSerializer  (contrato compartido productor/consumidor)
  Producer/         KafkaProducer        (implementa IKafkaProducer)
  Consumer/         KafkaConsumerService (BackgroundService genérico)
  Publishing/       KafkaEventPublisher  (implementa IEventPublisher de Application)
  Handlers/         un handler por tipo de evento
  Bootstrap/        KafkaBootstrap
```

El consumidor no conoce el dominio: lee el header `event-type` y busca el
`IKafkaMessageHandler` que lo declare. **Para atender un evento nuevo alcanza con
escribir otro handler y registrarlo** — el consumidor no se toca.

---

## Máquina de estados

Las transiciones las valida el agregado, no la API ni la base:

```
Created ──► PickedUp ──► InTransit ──► OutForDelivery ──► Delivered
   │            │            │               │
   └────────────┴────────────┴───────────────┴──────────► Failed
```

`Delivered` y `Failed` son terminales. Una transición inválida lanza
`InvalidShipmentTransitionException`, que la API traduce a **409 Conflict**.

---

## Cómo levantarlo

Requisitos: .NET 8 SDK y Docker.

```bash
docker compose up -d                        # MongoDB + Redpanda (Kafka)
dotnet run --project src/LogisticsHub.Api   # http://localhost:5080
```

SQLite no necesita contenedor: el archivo `logistics.db` lo crea la propia API al
arrancar aplicando las migraciones de EF Core.

Swagger queda en `http://localhost:5080/swagger`.

### Tests

```bash
dotnet test
```

18 tests: reglas del agregado, handlers con las interfaces mockeadas, validadores,
y mapeo de EF contra una SQLite en memoria.

---

## Endpoints

| Método | Ruta | Descripción | Respuestas |
|---|---|---|---|
| `POST` | `/shipments` | Registra un envío | `201`, `400` |
| `PATCH` | `/shipments/{id}/status` | Avanza el estado | `204`, `400`, `404`, `409` |
| `GET` | `/shipments/{id}` | Consulta el envío (Mongo) | `200`, `404` |
| `GET` | `/shipments/{id}/tracking` | Historial de hitos (Mongo) | `200` |

### Ejemplo punta a punta

```bash
# 1. Crear un envío → escribe en SQLite y publica en Kafka
ID=$(curl -s -X POST localhost:5080/shipments -H 'Content-Type: application/json' \
  -d '{"origin":{"street":"Av. Corrientes 1000","city":"Buenos Aires","country":"AR","postalCode":"C1043"},
       "destination":{"street":"Rua Augusta 500","city":"Sao Paulo","country":"BR","postalCode":"01304"},
       "carrier":"DHL","weightKg":12.5}' | jq -r .id)

# 2. Leer → viene de Mongo, proyectado por el consumidor de Kafka
sleep 2 && curl -s localhost:5080/shipments/$ID | jq

# 3. Avanzar el estado → nueva publicación en Kafka
curl -s -X PATCH localhost:5080/shipments/$ID/status \
  -H 'Content-Type: application/json' -d '{"status":"PickedUp","location":"Hub Buenos Aires"}'

# 4. Historial de tracking → dos hitos en Mongo
sleep 2 && curl -s localhost:5080/shipments/$ID/tracking | jq

# 5. Transición inválida → 409
curl -s -X PATCH localhost:5080/shipments/$ID/status \
  -H 'Content-Type: application/json' -d '{"status":"Delivered","location":"Sao Paulo"}' | jq

# 6. Entrada inválida → 400 con los errores por campo
curl -s -X POST localhost:5080/shipments -H 'Content-Type: application/json' \
  -d '{"carrier":"","weightKg":0}' | jq
```

### Verificar cada store por separado

```bash
# SQLite: estado transaccional
sqlite3 src/LogisticsHub.Api/logistics.db 'select TrackingNumber, Status from Shipments;'

# Mongo: read model con el historial embebido
docker compose exec mongo mongosh logistics --eval 'db.shipments.find().pretty()'

# Kafka: eventos publicados
docker compose exec redpanda rpk topic consume shipment-events --offset start --num 5
```

---

## Decisiones y limitaciones conocidas

- **Doble escritura sin Outbox.** El commit en SQLite y el publish en Kafka no son
  atómicos. Si el publish falla después del commit, Mongo queda desincronizado.
  Está marcado en los command handlers; la solución es una tabla Outbox drenada
  por un `BackgroundService`.
- **Entrega at-least-once.** El consumidor commitea el offset después de proyectar.
  El upsert es idempotente, pero un redelivery puede duplicar un hito del historial.
- **Sin `IRepository<T>` genérico ni `IUnitOfWork`.** Hay un solo agregado y el
  `DbContext` ya es la unidad de trabajo.
- **Sin AutoMapper.** Los mapeos son cuatro y están escritos a mano.
- **Sin autenticación.** El proyecto demuestra arquitectura, no seguridad.

## Stack

.NET 8 · MediatR 12 · FluentValidation 11 · EF Core 8 + SQLite · MongoDB.Driver 3 ·
Confluent.Kafka 2 (sobre Redpanda) · xUnit + NSubstitute
# log-clean-arq
