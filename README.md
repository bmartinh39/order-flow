# OrderFlow

An event-driven order-processing system built with **ASP.NET Core (.NET 10)**, **PostgreSQL**
and **RabbitMQ**. A customer places an order over HTTP; payment, inventory and notification
services react to events instead of being called directly.

> **Status:** in progress. The Orders API with PostgreSQL persistence is done; messaging is next.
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

*Target design. Only Orders.Api exists so far.*

## Running it

Requirements: .NET 10 SDK, Docker.

```powershell
docker compose up -d                              # PostgreSQL
dotnet run --project src/OrderFlow.Api            # http://localhost:5252
```

In Development the API applies database migrations on startup. Example requests are in
[`src/OrderFlow.Api/OrderFlow.Api.http`](src/OrderFlow.Api/OrderFlow.Api.http); the OpenAPI
document is at `/openapi/v1.json`.

```powershell
dotnet test    # needs Docker running: integration tests start their own PostgreSQL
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

## Repository layout

```
src/OrderFlow.Api/          Orders service: Domain/, Orders/ (endpoints + contracts), Persistence/
tests/OrderFlow.Api.Tests/  Domain unit tests and HTTP integration tests
docs/progress.md            Milestones
```
