# E-Commerce Microservices

[![CI](https://github.com/emir1958/EticaretMicroservice/actions/workflows/ci.yml/badge.svg)](https://github.com/emir1958/EticaretMicroservice/actions/workflows/ci.yml)

**Live demo:** https://frontend.proudsky-3908b795.northeurope.azurecontainerapps.io (payments are simulated)

**English** | [Türkçe](README.tr.md)

An e-commerce platform built as a set of .NET 10 microservices with a React + TypeScript storefront and admin panel.
The core of the project is the order flow: a distributed transaction across the Order, Stock and Payment services,
coordinated by a saga and kept consistent with the transactional outbox pattern, including timeouts, late payments
and automatic refunds.

## Architecture

```mermaid
flowchart LR
    UI["React + TypeScript<br/>storefront & admin"] -->|HTTPS + JWT| GW["API Gateway<br/>YARP · rate limiting"]
    UI <-.->|SignalR<br/>live order status| ORD

    GW --> ID["Identity<br/>JWT issuer"]
    GW --> CAT["Catalog"]
    GW --> BAS["Basket"]
    GW --> ORD["Order<br/>saga orchestrator"]
    GW --> STK["Stock"]

    ORD -->|HTTP + Polly<br/>price check| CAT

    ORD <--> MQ{{"RabbitMQ<br/>MassTransit"}}
    STK <--> MQ
    PAY["Payment"] <--> MQ
    CAT <-->|ProductCreated / StockChanged| MQ

    ID --- SQL1[("SQL Server")]
    ORD --- SQL2[("SQL Server")]
    STK --- SQL3[("SQL Server")]
    PAY --- SQL4[("SQL Server")]
    CAT --- MDB[("MongoDB")]
    BAS --- RDS[("Redis")]
```

| Service | Responsibility | Storage |
|---|---|---|
| **Gateway** | Single entry point (YARP), rate limiting, CORS, health dashboard | — |
| **Identity** | Registration, login, RS256 JWT issuing (role-based: `Admin`, `User`), refresh-token cookie, JWKS | SQL Server |
| **Catalog** | Products; publishes product events and keeps a stock read model fed by Stock's events | MongoDB |
| **Basket** | Per-user basket (the guest basket is merged into it on login) | Redis |
| **Order** | Orders (Clean Architecture + CQRS), the order saga, live status via SignalR | SQL Server |
| **Stock** | Stock levels and reservations | SQL Server |
| **Payment** | Charges and refunds through a pluggable provider (iyzico hosted checkout form or a local fake) | SQL Server |

Services with a public API validate the JWT themselves, so the gateway is not the only line of defence.
Only Identity holds the signing (private) key; every other service verifies tokens with the public key it fetches
from Identity's JWKS endpoint, so a compromised service cannot mint tokens.
Payment has no public API: it only consumes messages from the bus.

## The order flow

```mermaid
stateDiagram-v2
    [*] --> AwaitingStock: OrderCreated
    AwaitingStock --> AwaitingPayment: StockReserved
    AwaitingStock --> Canceled: StockFailed
    AwaitingPayment --> Completed: PaymentCompleted
    AwaitingPayment --> Canceled: PaymentFailed
    AwaitingStock --> Canceled: payment timeout
    AwaitingPayment --> Canceled: payment timeout
    AwaitingStock --> Canceled: customer cancellation
    AwaitingPayment --> Canceled: customer cancellation
    Completed --> Canceled: customer cancellation → refund
    Canceled --> Canceled: late PaymentCompleted → refund
```

1. The client posts the basket with an `Idempotency-Key`. Order re-validates every price against Catalog: the client's prices are never trusted.
2. The order and `OrderCreatedEvent` are written **in one transaction** (transactional outbox). Stock reserves the items, Payment charges the card.
3. The saga (MassTransit state machine) completes or cancels the order and notifies the customer over SignalR.
4. A payment timeout is scheduled with RabbitMQ's delayed exchange. If a payment arrives **after** the order was canceled, the saga issues a refund. The refund is recorded on the order and shown to the customer.
5. Every step is written to the order's history and displayed as a timeline on the order page.
6. An admin moves a paid order through **Preparing → Shipped → Delivered**. The customer can cancel until it is shipped: the saga releases the stock and refunds the payment. A cancellation racing with shipment is resolved by the order's row version.

## Engineering highlights

**Reliability and consistency**
- **Saga orchestration** with an explicit decision for every state/event pair, including duplicates and out-of-order events (for example, payment arriving before the stock result).
- **Transactional outbox and inbox** (MassTransit + EF Core) in Order, Stock and Payment: no lost or duplicated messages, no "saved but not published" states.
- **Idempotency** at every level: an `Idempotency-Key` filter on order creation, idempotent consumers, refunds guarded by `UPDLOCK`.
- **Concurrency**: the saga uses pessimistic row locks (an earlier optimistic setup caused SQL deadlocks under concurrent events). Stock is reserved with a single conditional `UPDATE`, so it can never go negative.
- **Timeout safety net**: a background sweeper re-triggers timeouts whose delayed message was lost.
- **Resilience**: Polly (standard resilience handler) on the Order → Catalog HTTP call; retries and dead-letter queues on the bus.

**Authentication**
- Short-lived access tokens (15 min, RS256) live only in the browser's memory. The session is kept alive by a **refresh token**
  in an `HttpOnly; SameSite=Strict` cookie (path `/api/auth`). It is a signed JWT with a different audience (so it cannot be used
  as an access token) and carries the user's `TokenVersion`; signing out bumps that version, which invalidates every refresh token
  of the user without storing anything per token. Trade-off: no per-device sign-out and no replay detection.
- Rate limits are per user / per IP at the gateway.

**Domain and API design**
- The Order service follows **Clean Architecture** (Domain / Application / Infrastructure / WebApi) with **CQRS via MediatR** and **FluentValidation**.
- A rich domain model: state changes go through aggregate methods, which also append the history entry, so status and history cannot diverge.
- Validation mirrors the database constraints, so invalid input returns `400` instead of failing at SQL with `500`.
- The storefront catalog is **paged, filtered and sorted in MongoDB** (`GET /api/products/search`), not in the browser. Search folds Turkish characters into a stored `SearchText` field and matches it with an escaped regex, so `isik` finds `Işık` and user input cannot inject a pattern.

**Frontend (React 19 + TypeScript, strict)**
- Feature-based structure with documented dependency rules ([ARCHITECTURE.md](src/Clients/ecommerce-ui/ARCHITECTURE.md)).
- Typed API layer, a race-condition-safe `useAsync` hook, guest/user basket merging, stock-aware cart, live order status over SignalR.

**Testing and delivery**
- Unit tests plus integration tests against **real SQL Server via Testcontainers**: saga transitions, timeouts, concurrency, refunds.
- **GitHub Actions** CI runs the backend and frontend jobs and builds every backend service image; on `master` the images are pushed to GHCR (`ghcr.io/emir1958/eticaret-*:latest`). `master` is protected and requires green checks.
- **Observability**: OpenTelemetry traces and logs, viewable in the Aspire dashboard.

## Tech stack

| Area | Technologies |
|---|---|
| Backend | .NET 10, ASP.NET Core, EF Core 10, MassTransit 8, MediatR, FluentValidation, SignalR, YARP |
| Data and messaging | SQL Server, MongoDB, Redis, RabbitMQ (delayed message exchange) |
| Frontend | React 19, TypeScript, Vite, React Router, CSS Modules |
| Testing | xUnit, FluentAssertions, Moq, Testcontainers, MassTransit test harness |
| DevOps | Docker Compose, GitHub Actions, OpenTelemetry, Aspire dashboard |

## Running locally

**Requirements:** Docker, Node.js 24 (for the frontend), .NET 10 SDK (only to run the tests).

```bash
# 1. Configuration: copy the template and fill in the passwords and the JWT key
cp .env.example .env

# 2. Backend: all services and infrastructure (databases are migrated on startup)
docker compose up -d --build

# 3. Frontend
cd src/Clients/ecommerce-ui
npm ci
npm run dev        # http://localhost:5173
```

| URL | |
|---|---|
| http://localhost:5173 | Storefront and admin panel (`/admin`, sign in with `ADMIN_SEED_EMAIL` / `ADMIN_SEED_PASSWORD`) |
| http://localhost:5000 | API gateway |
| http://localhost:5000/health-dashboard | Service health |
| http://localhost:18888 | Aspire dashboard (traces, logs) |
| http://localhost:15672 | RabbitMQ management |

**Sample data:** set `SEED_SAMPLE_DATA=true` in `.env` and the services add sample products, customers and orders spread over
the last 60 days, once, on startup. Existing records are never modified. Sample customers use `@ornek.test` e-mails and cannot
log in; sample orders do not go through the saga. The admin *System status* page shows sample and real record counts separately.

**Payments:** with `PAYMENT_PROVIDER=Fake` (the default) checkout opens a local test page that always succeeds.
With `PAYMENT_PROVIDER=Iyzico` and sandbox keys (`Iyzico__ApiKey`, `Iyzico__SecretKey`) checkout redirects to iyzico's hosted form;
card `5528790000000008` succeeds and `4111111111111129` is declined.

## Tests

```bash
dotnet test tests/EticaretMicroservice.UnitTests
dotnet test tests/EticaretMicroservice.IntegrationTests          # Order: saga, timeouts, concurrency
dotnet test tests/EticaretMicroservice.Stock.IntegrationTests
dotnet test tests/EticaretMicroservice.Payment.IntegrationTests
dotnet test tests/EticaretMicroservice.Catalog.IntegrationTests  # Mongo: search, filters, sorting, paging
dotnet test tests/EticaretMicroservice.Basket.IntegrationTests   # Redis
```

Integration tests start SQL Server, MongoDB or Redis in a container (Testcontainers), so Docker must be running.

Browser smoke test (Playwright, Chromium): start the backend stack with `docker compose up -d`, then run `npm run e2e` in `src/Clients/ecommerce-ui`. It checks the home page, product list and detail, and add-to-cart. CI runs it in the `e2e` job.

### Load test (k6)

`loadtests/k6/catalog.js` sends search and product-detail reads through the gateway (`localhost:5000`) at a fixed rate for 60 seconds. Run it from PowerShell with the stack up:

```powershell
docker run --rm -e RATE=100 -v "C:\path\to\EticaretMicroservices\loadtests\k6:/scripts" grafana/k6 run /scripts/catalog.js
```

Local results on Docker Desktop (not a cloud benchmark): at 100 req/s, p95 9.3 ms, 0 failed requests; at 400 req/s, p95 9.4 ms, 0 failed requests. The 400 req/s run did not find the throughput ceiling. The test covers catalog reads only; the order flow is not load-tested yet.

### Catalog cache (HybridCache)

Search, category and product-detail reads are cached with `HybridCache` (memory L1 + Redis L2). `loadtests/k6/catalog-search.js` at 200 req/s for 60 s, 20,027 products, 3 runs each, local Docker Desktop:

| Scenario | p95 run 1 / 2 / 3 |
|---|---|
| Cache on | 10.1 / 52.4 / 71.4 ms |
| Cache off | 246 / 1190 / 1200 ms |

0% failed requests in both. Variance is high (n=3). Design and trade-offs: [ADR 0008](docs/adr/0008-katalog-onbellek.md).

## Known limitations

These are deliberate trade-offs, documented rather than hidden:
- **SignalR Redis backplane is configured for Order** (`ConnectionStrings__Redis`). Verified with two SignalR hosts sharing Redis (a message sent from one host reached a client connected to the other; without Redis it did not). Not yet verified with two Order containers in docker compose.
- **Catalog search scans the collection.** The substring regex cannot use an index; fine for a demo catalog, a large one needs Atlas Search or Elasticsearch. Availability reaches Catalog as a read model fed by Stock's `StockChangedEvent`, and the storefront hides sold-out products. It is eventually consistent: a product can stay listed for a moment after selling out (the cache is also invalidated only when a product flips between in and out of stock), and Stock still has the final word at checkout. Ranking by availability is not implemented.
- **iyzico runs against the sandbox only.** The buyer's identity number and IP are sandbox placeholders, and the same-day cancel refund was tested end to end against the sandbox. The amount-based refund fallback has not been exercised yet.

## Documentation

- [Frontend architecture](src/Clients/ecommerce-ui/ARCHITECTURE.md)
- [Order saga: deployment order and risks](docs/order-saga/step4-deploy-risks.md)
- [Order saga: error queue runbook](docs/order-saga/error-queue-runbook.md)
- [Architecture decision records](docs/adr/README.md)
