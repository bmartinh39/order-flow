# Progress

Task lists per milestone. Scope and rules are in `CLAUDE.md`.

## M0 · Orders.Api foundations ✅

- [x] Minimal API endpoints with `MapGroup`, `TypedResults`, `Results<…>`
- [x] Validation with data annotations (`AddValidation`) and ProblemDetails
- [x] Thread-safe in-memory store, injected `TimeProvider`
- [x] `.http` file with place, fetch, 404 and 400 examples

## M1 · Integration tests ✅ (branch `m1-tests`)

- [x] `tests/OrderFlow.Api.Tests` (xUnit + `WebApplicationFactory`) wired into the solution
- [x] Place order: 201, `Location` header, body matches request
- [x] Round trip: GET via `Location` returns the same order; unknown id and non-GUID id return 404
- [x] Validation: missing/invalid email, empty lines, quantity 0 and 101, missing SKU each return 400 naming the field
- [x] Malformed JSON returns 400, not 500
- [x] `FakeTimeProvider` swapped in via `ConfigureTestServices` to assert `PlacedAt`

## M2 · Persistence + rich domain model ✅ (branch `m2-persistence`)

- [x] `docker-compose.yml` with PostgreSQL 17
- [x] `Order` aggregate (`Place`, `MarkPaid`, `Cancel`) and `OrderLine` value object, with domain unit tests
- [x] API DTOs (`OrderResponse`) separated from the domain model
- [x] EF Core + Npgsql, snake_case naming, lines as an owned collection, `InitialCreate` migration
- [x] In-memory store removed; endpoints async with `CancellationToken`
- [x] Integration tests run against PostgreSQL via Testcontainers
- [x] `DomainException` mapped to 422
- [x] README and GitHub Actions CI (build with warnings as errors, then test)

## M3 · First message over RabbitMQ ✅ (branch `m3-first-message`)

- [x] `OrderFlow.Contracts` with `IIntegrationEvent` and `OrderPlaced` (pulled forward from M5: both sides need it)
- [x] `OrderFlow.Messaging`: shared connection, publisher with confirms, `EventConsumer` hosted service with manual acks
- [x] Orders.Api publishes `OrderPlaced` after saving (dual-write gap documented; fixed in M7)
- [x] `OrderFlow.Notifications` worker consumes `notifications.order-placed` and logs a simulated email
- [x] RabbitMQ (+ management UI) in compose; Dockerfiles so `docker compose up --build` runs the whole system
- [x] Tests: API publishes the right message and properties; consumer receives, fans out to every bound queue, survives a handler failure
- [x] `.gitattributes` for consistent line endings
## M4 · Reliable consuming
## M5 · Payments + Inventory workers
## M6 · Orders reacts back
## M7 · Transactional outbox
## M8 · Observability
