# OrderFlow

An event-driven order-processing system built with **ASP.NET Core (.NET 10)**, **PostgreSQL**
and **RabbitMQ**. A customer places an order over HTTP; payment, inventory and notification
services react to events instead of being called directly.

> **Status:** in progress. Orders.Api persists orders and publishes `OrderPlaced` to RabbitMQ;
> the Notifications worker consumes it. Payments and Inventory are next.
> See [docs/progress.md](docs/progress.md).

## Architecture

```
            HTTP                    RabbitMQ (topic exchange "orderflow.events")
 client ──────────► Orders.Api ──── OrderPlaced ────► Payments.Worker ── PaymentSucceeded / PaymentFailed
                        ▲                        └──► Inventory.Worker ── StockReserved / StockUnavailable
                        │                                                     │
                        └──────────── status updates (consumes events) ◄──────┘
                                     Notifications.Worker consumes everything it cares about
```

*Target design. Orders.Api and Notifications.Worker exist so far.*

## Running it

Requirements: .NET 10 SDK, Docker.

**Everything in containers:**

```powershell
docker compose up --build
```

Then place an order with the requests in
[`src/OrderFlow.Api/OrderFlow.Api.http`](src/OrderFlow.Api/OrderFlow.Api.http) (or `POST
http://localhost:5252/orders`) and watch the `notifications` container log the confirmation.
The RabbitMQ management UI is at http://localhost:15672 (user and password `orderflow`).

**Services from your IDE, infrastructure in Docker:**

```powershell
docker compose up -d postgres rabbitmq
dotnet run --project src/OrderFlow.Api              # http://localhost:5252
dotnet run --project src/OrderFlow.Notifications
```

In Development the API applies database migrations on startup; the OpenAPI document is at
`/openapi/v1.json`.

```powershell
dotnet test    # needs Docker running: integration tests start their own PostgreSQL and RabbitMQ
```

## Design decisions

**Vertical slices with a light DDD core, not layered Clean Architecture projects.**
Each service is one project, organized by feature, with a `Domain/` folder for its model.
For services this size, splitting into Domain/Application/Infrastructure projects adds
ceremony without adding clarity; the service boundary already does most of that work.

**A rich `Order` aggregate.** State changes go through methods (`Place`, `MarkPaid`, `Cancel`)
that enforce the rules, such as "a cancelled order can't be paid". Properties have private
setters, so the model can't be put into an invalid state from outside. `OrderLine` is an
immutable value object.

**API contracts are separate from the domain model.** Requests and responses are their own
records, so the database model and the public API can change independently.

**EF Core's `DbContext` is the unit of work; there is no repository layer.** Endpoints use it
directly. A repository would mostly forward calls to EF Core without adding behavior.

**Input validation at the edge, business rules in the domain.** Malformed or invalid requests
get a 400 with RFC 9457 ProblemDetails. A business-rule violation becomes a 422.

**Time-ordered IDs.** Orders use UUIDv7 (`Guid.CreateVersion7`), which keeps index inserts
sequential and makes IDs sortable by creation time.

**Integration tests run against real PostgreSQL** (Testcontainers), not an in-memory fake.
This caught a real bug: PostgreSQL stores timestamps to the microsecond, .NET to 100 ns, so
an order read back differed from the one returned on creation.

**Messaging on raw `RabbitMQ.Client`, not MassTransit.** The plumbing is small and visible in
`OrderFlow.Messaging`: one long-lived connection per service, publisher confirms (a publish
completes only once the broker has accepted the message), persistent messages on durable
queues, and manual acks sent only after the handler succeeds.

**One topic exchange, queues owned by consumers.** Publishers send to `orderflow.events` with a
routing key like `orders.order-placed` and don't know who listens. Each consumer declares its
own queue (`notifications.order-placed`) and binding, so adding a subscriber never touches the
publisher.

**Integration events are a separate, additive-only contract** (`OrderFlow.Contracts`), mapped
from the domain model. Each carries a `MessageId` for de-duplication and a `CorrelationId`
(the order id) that ties together every message in one order's flow.

**Known gap, on purpose for now:** the order is saved and the event published as two separate
steps. If the process dies between them, the event is lost. The transactional outbox
(milestone 7) closes this gap.

## Repository layout

```
src/OrderFlow.Api/              Orders service: Domain/, Orders/ (endpoints + API contracts), Persistence/
src/OrderFlow.Notifications/    Worker: consumes order events, sends (simulated) emails
src/OrderFlow.Contracts/        Integration events shared between services
src/OrderFlow.Messaging/        RabbitMQ connection, publisher, consumer host
tests/OrderFlow.Api.Tests/      Domain unit tests; HTTP + publishing integration tests
tests/OrderFlow.Messaging.Tests/ Publish/consume tests against a real broker
docs/progress.md            Milestones
```
