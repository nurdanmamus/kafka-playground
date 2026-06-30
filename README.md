# Kafka Playground

A hands-on .NET 10 playground for learning **Apache Kafka** with the
[Confluent.Kafka](https://github.com/confluentinc/confluent-kafka-dotnet) client.

It contains two layers:

1. **Learning apps** — small console programs that exercise core Kafka concepts
   (topics, partitions, retention, acknowledgements, custom serialization).
2. **A realistic event-driven example** — two ASP.NET Core services
   (`Order.API` → `Stock.API`) communicating asynchronously through Kafka.

Everything runs locally via Docker Compose (Kafka in **KRaft** mode — no ZooKeeper).

---

## Architecture

```
                    publish "order.created.event"
 ┌────────────┐      ┌──────────────────────┐      ┌────────────┐
 │ HTTP POST  │ ───► │      Order.API       │ ───► │   Kafka    │
 │ /api/order │      │  (producer)          │      │  (broker)  │
 └────────────┘      └──────────────────────┘      └─────┬──────┘
                                                          │ consume
                                                          ▼
                                              ┌──────────────────────┐
                                              │      Stock.API        │
                                              │ (background consumer)  │
                                              └──────────────────────┘
```

- `Order.API` receives an order request, builds an `OrderCreatedEvent`, and
  publishes it to the `order.created.event` topic.
- `Stock.API` runs a `BackgroundService` that subscribes to the same topic and
  processes each event (e.g. would decrease stock).
- Both share event contracts and custom (de)serializers from the
  **SharedEvents** library.

---

## Projects

| Project | Type | Description |
| --- | --- | --- |
| **SharedEvents** | Class library | Shared event records (`OrderCreatedEvent`) and custom JSON-based key/value serializers and deserializers used across services. |
| **Order.API** | ASP.NET Core Web API | Producer service. Exposes `POST /api/order`, creates the topic on startup, and publishes `OrderCreatedEvent` messages. |
| **Stock.API** | ASP.NET Core Web API | Consumer service. Hosts a `BackgroundService` that consumes `OrderCreatedEvent` and processes it. |
| **Kafka.Producer** | Console app | Learning sandbox for producer-side features: creating topics, retention config, sending with acknowledgements, custom serialization. |
| **Kafka.Consumer** | Console app | Learning sandbox for consumer-side features: consuming from a specific partition, custom deserialization. |

---

## Tech Stack

- [.NET 10](https://dotnet.microsoft.com/) (`net10.0`)
- [Confluent.Kafka](https://www.nuget.org/packages/Confluent.Kafka) 2.14.2
- Apache Kafka 3.7.0 (KRaft mode)
- [Scalar](https://github.com/scalar/scalar) for OpenAPI/API reference UI
- [Kafka UI (provectus)](https://github.com/provectus/kafka-ui) for browsing topics & messages
- Docker / Docker Compose

---

## Getting Started

### Prerequisites

- [Docker](https://docs.docker.com/get-docker/) & Docker Compose
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (only needed to run the apps outside Docker)

### 1. Start the infrastructure

Start Kafka and the Kafka UI:

```bash
docker compose up -d kafka kafka-ui
```

- Kafka broker (external listener): `localhost:9094`
- Kafka UI: <http://localhost:8080>

> The broker advertises two listeners:
> - `kafka:9092` — for other **containers** on the Compose network
> - `localhost:9094` — for apps running on your **host** machine

### 2. Run the services

You can run everything in Docker:

```bash
docker compose up --build
```

…or run the API services from your IDE / CLI against the Dockerized broker:

```bash
dotnet run --project Order.API
dotnet run --project Stock.API
```

`Order.API` reads the broker address from configuration
(`appsettings.Development.json`):

```json
{
  "BusSettings": {
    "Kafka": {
      "BootstrapServers": "localhost:9094"
    }
  }
}
```

### 3. Send an order

Open the Order.API in your browser (it redirects to the Scalar UI) or POST directly:

```bash
curl -X POST http://localhost:5000/api/order \
  -H "Content-Type: application/json" \
  -d '{ "userId": "user-123", "totalPrice": 99.90 }'
```

`Order.API` publishes an `OrderCreatedEvent` to `order.created.event`, and
`Stock.API` logs the consumed event to its console. You can also watch the
message land in **Kafka UI** at <http://localhost:8080>.

---

## Event Contract

```csharp
public record OrderCreatedEvent(string OrderCode, string UserId, decimal TotalPrice);
```

Topic: `order.created.event` — created automatically on `Order.API` startup
(6 partitions, replication factor 1).

---

## Configuration Notes

- **Host apps** connect to Kafka via `localhost:9094`.
- **Containerized apps** must connect via `kafka:9092` — inside a container
  `localhost` refers to the container itself, not the broker.
- The single-broker setup forces replication factor `1` for internal topics
  (offsets / transaction state), which is required when running one node.

---

## License

This is a personal learning project. Feel free to use it as a reference.
