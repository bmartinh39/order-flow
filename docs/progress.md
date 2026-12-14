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

## M2 · Persistence + rich domain model
*Not started.*

## M3 · First message over RabbitMQ
## M4 · Reliable consuming
## M5 · Payments + Inventory workers
## M6 · Orders reacts back
## M7 · Transactional outbox
## M8 · Observability
