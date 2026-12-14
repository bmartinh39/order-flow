# Progress & learning log

Tick tasks off as you go. After each milestone, write 2–3 lines under **What I learned**,
in your own words.

---

## M0 · Orders.Api foundations

- [x] Minimal API endpoints with `MapGroup`, `TypedResults`, `Results<…>`
- [x] Validation with data annotations (`AddValidation`) and ProblemDetails
- [x] DI lifetimes: singleton store made thread-safe, `TimeProvider` injected
- [ ] *Carry-over (optional, can be folded into M2):* options pattern and structured logging (`ILogger<T>` in an endpoint)

**What I learned:**

---

## M1 · Tests for Orders.Api  ← current

**Goal:** prove the API works without clicking around, using real HTTP requests against an
in-memory test server. These tests are your safety net for every milestone after this one.

**Concepts:** xUnit (facts, theories, fixtures), `WebApplicationFactory<Program>`,
`ConfigureTestServices` for swapping dependencies, `FakeTimeProvider`, and asserting on ProblemDetails.

**Branch:** `m1-tests`

### Tasks

1. [ ] **Warm-up:** fix `OrderFlow.Api.http` so it places an order and then fetches it (it still points at `/weatherforecast`).
   *Done when:* both requests work from your IDE against a running API.
2. [ ] **Test project:** create `tests/OrderFlow.Api.Tests` (xUnit), add it to `OrderFlow.slnx`, reference the API project, and add `Microsoft.AspNetCore.Mvc.Testing`.
   *Done when:* `dotnet test` from the repo root runs one trivial passing test.
3. [ ] **Happy path:** `POST /orders` with a valid body returns **201**, a `Location` header, and a body whose `Status` is `Placed`.
4. [ ] **Round trip:** POST an order, then GET the `Location` URL; it returns the same order. A random GUID returns **404**.
5. [ ] **Bad input:** use a `[Theory]` to cover missing email, invalid email, empty `Lines`, quantity 0 and 101. Each returns **400** with a ProblemDetails body that names the field. Add a separate test showing that malformed JSON returns **400**, not 500 (that's why the `StatusCodeSelector` is in `Program.cs`).
6. [ ] **Control time:** replace `TimeProvider` with `FakeTimeProvider` (package `Microsoft.Extensions.TimeProvider.Testing`) for one test and assert `PlacedAt` exactly.

**Done when:** `dotnet test` is green, and you can explain what `WebApplicationFactory` actually starts.

**Check questions:**
- Your store is a singleton. Do two tests that share one factory see each other's orders? Is that a problem, and how would you isolate them?
- Why do integration tests over HTTP catch bugs that calling `PlaceOrder(...)` directly would miss?

**What I learned:**

---

## M2 · Real persistence (EF Core + PostgreSQL)
*Briefing comes when M1 is merged.*

## M3 · First message over RabbitMQ
## M4 · Reliable consuming
## M5 · Payments + Inventory workers
## M6 · Orders reacts back
## M7 · Transactional outbox
## M8 · Observability
## M9 · Stretch
