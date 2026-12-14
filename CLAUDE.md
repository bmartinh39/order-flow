# OrderFlow

A **portfolio project**: an event-driven order-processing system built with **ASP.NET Core**
and **RabbitMQ** microservices. It should show deliberate, production-minded design to
someone reading the repo. Code quality, clear design choices and a working one-command
demo matter more than feature count.

## Domain

A customer places an order; payment, inventory and notifications react to events, not to
direct calls.

```
            HTTP                    RabbitMQ (topic exchange "orderflow.events")
 client ──────────► Orders.Api ──── OrderPlaced ────► Payments.Worker ── PaymentSucceeded / PaymentFailed
                        ▲                        └──► Inventory.Worker ── StockReserved / StockUnavailable
                        │                                                     │
                        └──────────── status updates (consumes events) ◄──────┘
                                     Notifications.Worker consumes everything it cares about
```

## Scope: milestones

Build in order, through M8. Don't bring in a later milestone's tech early.

| # | Milestone | What it demonstrates |
|---|-----------|----------------------|
| 0 | **Orders.Api foundations** (done) | Minimal APIs, DI, TypedResults, validation, ProblemDetails |
| 1 | **Integration tests** for Orders.Api | xUnit, `WebApplicationFactory`, test doubles via DI |
| 2 | **Persistence + rich domain model** | EF Core + PostgreSQL, migrations, `Order` aggregate with invariants |
| 3 | **First message**: Orders.Api publishes `OrderPlaced`; a worker consumes it | `docker compose`, RabbitMQ.Client v7 (async), exchanges/queues/bindings, `BackgroundService` |
| 4 | **Reliable consuming** | manual acks, prefetch, retries, dead-letter exchange |
| 5 | **Payments + Inventory workers** | choreography, shared `Contracts` project, message versioning |
| 6 | **Orders reacts back** (status → Paid / Cancelled) | eventual consistency, idempotent consumers, correlation IDs |
| 7 | **Transactional outbox** | solving the dual-write problem, at-least-once delivery |
| 8 | **Observability** | OpenTelemetry traces across HTTP + RabbitMQ, health checks, structured logs |

**Throughout:** a `README.md` (architecture diagram, how to run, design decisions and trade-offs,
what each part demonstrates), a single `docker compose up` that runs everything, and GitHub
Actions CI running build and tests.

**Out of scope:** front end, Kubernetes, cloud deploy, a real payment provider, saga
orchestration, MassTransit, API gateway, auth.

**Library rule:** use `RabbitMQ.Client` directly, not MassTransit or similar. Showing the
mechanics (acks, DLX, outbox) is the point of the portfolio.

## Architecture

**Vertical slices + light DDD. Not Clean Architecture's layered projects.**

- **Each service is a bounded context** with its own model and its own database. Services
  communicate only through integration events defined in `OrderFlow.Contracts`. No shared
  database, and no synchronous calls between services.
- **One project per service**, organized by feature folder (`Orders/`), with a `Domain/` folder
  for the model. Don't split services into Domain/Application/Infrastructure/Api projects: for
  services this size that adds ceremony without clarity. The README states this choice.
- **Rich domain model where there are real rules.** `Order` is an aggregate: private setters,
  factory method for creation, behavior methods (`MarkPaid()`, `Cancel()`) that enforce valid
  state transitions and raise domain events. Endpoints and consumers orchestrate; they don't
  hold business rules.
- **Value objects only where they enforce something** (e.g. a quantity range, an email), not
  wrappers around every primitive.
- **Domain events ≠ integration events.** Domain events are internal to a service. Integration
  events are the public contract on RabbitMQ, mapped from domain events (via the outbox from M7).
- **Keep it simple:** no repository-per-entity or generic-repository layer over EF Core,
  no MediatR. The `DbContext` is the unit of work. Add an abstraction only when a test or a
  second implementation needs it.

## Division of labor

**Claude builds; the user steers and reviews.**

- **Claude** implements each milestone end to end: code, tests, Docker and CI config, README
  updates. It runs the build and tests and confirms things work before saying a milestone is done.
- **The user** decides scope and design questions, reviews each milestone, and asks for changes.
- **Decisions:** for choices with a clear default, Claude picks, proceeds, and mentions the choice.
  For choices that change scope or the public design (new service, dropping a milestone,
  contract shape), Claude asks first.
- **Explanations:** after each milestone, a short summary of what changed and any design
  decisions worth knowing. More detail only on request.
- Claude doesn't commit or push unless asked.

## Workflow per milestone

1. Claude lists the milestone's tasks in `docs/progress.md`.
2. Claude builds on branch `m<N>-<short-name>`, with tests, and runs `dotnet test` (and the
   compose stack once it exists) before calling it done.
3. Claude updates the README if the milestone changes how to run the system or adds a design decision.
4. The user reviews; Claude makes requested changes.
5. Merge into `main`.

## Coding practices

**General**
- .NET 10, C# latest, `Nullable` and `ImplicitUsings` enabled. No warnings left in the build.
- Feature folders (`Orders/OrderEndpoints.cs`…), not `Controllers/Models/Services`.
- Minimal APIs with `TypedResults` and `Results<…>` return types. `MapGroup` per feature, one
  `Map<Feature>Endpoints` extension method each.
- Records for API DTOs and messages. API DTOs are separate from domain entities.
- Inject `TimeProvider`, never `DateTime.Now`. Times are UTC `DateTimeOffset`.
- Errors come back as ProblemDetails (RFC 9457). Input validation at the edge; business rules in the domain.
- Async all the way down: no `.Result` or `.Wait()`. Pass `CancellationToken` through.
- Config via the options pattern (`IOptions<T>` + a settings record), never hard-coded hosts or passwords.
- Comments explain *why*, not *what*.
- Pin NuGet packages to versions that support `net10.0` (newer majors may target a later .NET).

**Messaging**
- Contracts live in `src/OrderFlow.Contracts`: plain records, past-tense event names
  (`OrderPlaced`), each with `MessageId`, `CorrelationId` and `OccurredAt`.
- Contracts change only additively. A breaking change means a new message type or version.
- Consumers are **idempotent**: every message may arrive more than once.
- Manual acks only, after the work is done. Unprocessable messages go to a dead-letter exchange.
- One topic exchange, `orderflow.events`. Routing key = `<service>.<event>` (e.g. `orders.order-placed`).
  One queue per consumer per purpose (e.g. `payments.order-placed`).

**Testing**
- xUnit. Integration tests over HTTP for endpoints (`WebApplicationFactory`); unit tests for
  domain logic. Testcontainers for Postgres and RabbitMQ once they exist.
- Test names say what they check: `PlaceOrder_WithNoLines_Returns400`.
- **Dispose hosts and factories asynchronously in tests**: `await ((IAsyncDisposable)host).DisposeAsync()`,
  never `host.Dispose()`. Synchronous dispose blocks on async RabbitMQ cleanup and deadlocks
  against xUnit's synchronization context until a timeout fires (it cost 45s per test in M3).
  The same goes for anything else holding RabbitMQ channels or connections, and for
  `.Result`/`.Wait()` anywhere in tests.
- **Watch test durations, not just pass/fail.** Each suite runs in seconds (plus container
  startup). If one suddenly takes much longer, or the time varies between runs, look for a
  hidden timeout: time setup, test body and teardown separately before changing library code.
- Test with more than one of a thing when the code looks it up by type: two consumers of the
  same event, two handlers, two queues. Lookups by interface silently pick the last registration.

## Layout (target)

```
src/
  OrderFlow.Api/              # Orders service (HTTP)
  OrderFlow.Contracts/        # integration event records
  OrderFlow.Messaging/        # RabbitMQ connection, publisher, consumer host (shared plumbing)
  OrderFlow.Payments/         # worker (from M5)
  OrderFlow.Inventory/        # worker (from M5)
  OrderFlow.Notifications/    # worker
tests/
  OrderFlow.Api.Tests/
  OrderFlow.Messaging.Tests/
docs/
  progress.md                 # milestone task lists
.github/workflows/ci.yml
docker-compose.yml            # postgres, rabbitmq (+ management UI on :15672), services
README.md
```

## Commands

```powershell
dotnet build OrderFlow.slnx
dotnet run --project src/OrderFlow.Api          # http://localhost:5252, OpenAPI at /openapi/v1.json
dotnet test
docker compose up --build                       # whole system
docker compose up -d postgres rabbitmq          # infrastructure only, run services from the IDE
```

Environment: Windows 11, PowerShell, .NET SDK 10.0.402, Docker 28. Main branch is `main`.
