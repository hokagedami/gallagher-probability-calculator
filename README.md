# Probability Calculator

A small tool for investment consultants to enter two probabilities and run basic
calculations. Built as a **C# (ASP.NET Core) API** plus a **React + TypeScript** frontend.

The maths is deliberately trivial; the code is structured the way a slice of a mid-size
enterprise application would be — clean separation, easy to extend, validated on both ends,
unit + integration tested, and with an explicit production/scaling story below.

> 📘 For a deep architectural walkthrough — design decisions, component interconnectivity,
> trade-offs, and testing strategy — see
> [docs/TECHNICAL_OVERVIEW.md](docs/TECHNICAL_OVERVIEW.md).

## Operations

| Operation      | Formula                       | Example (0.5, 0.5) |
| -------------- | ----------------------------- | ------------------ |
| `combinedWith` | P(A) · P(B)                   | `0.25`             |
| `either`       | P(A) + P(B) − P(A) · P(B)     | `0.75`             |

Both inputs must be valid probabilities in the inclusive range **[0, 1]**.

---

## Solution layout

```
ProbabilityCalculator.slnx
├── src/
│   ├── ProbabilityCalculator.Core   # Domain: calculations, registry, validation (no web deps)
│   └── ProbabilityCalculator.Api    # ASP.NET Core Minimal API — thin HTTP layer + Serilog
├── tests/
│   └── ProbabilityCalculator.Tests  # xUnit: Core unit tests + API integration tests
├── frontend/                        # Vite + React + TypeScript SPA (Vitest + RTL + Playwright)
├── postman/                         # Postman collection + local environment (Newman-runnable)
├── docs/                            # TECHNICAL_OVERVIEW.md (architecture & design deep dive)
└── docker-compose.yml               # Full stack: API + nginx SPA + Seq (structured logs)
```

---

## Running it locally

**Prerequisites:** .NET 10 SDK and Node.js 20+.

### 1. API

```bash
dotnet run --project src/ProbabilityCalculator.Api --urls http://localhost:5284
```

- API base: `http://localhost:5284`
- Swagger UI (interactive API docs): `http://localhost:5284/swagger`
- OpenAPI document: `http://localhost:5284/openapi/v1.json`
- Health probe: `http://localhost:5284/health`

### 2. Frontend

```bash
cd frontend
npm install
npm run dev
```

Open the printed URL (default `http://localhost:5173`). The API base URL is configurable via
the `API_BASE_URL` env var (see `frontend/.env.example`); it defaults to `http://localhost:5284`.

### 3. With Docker (API + SPA + Seq)

A [`docker-compose.yml`](docker-compose.yml) runs the whole stack — the API, the SPA (built
and served by nginx), and **Seq** as the structured-log server:

```bash
docker compose up --build
```

| Service | URL |
| --- | --- |
| Frontend | `http://localhost:8080` |
| API (+ Swagger at `/swagger`) | `http://localhost:5284` |
| Seq (live application logs) | `http://localhost:5341` |

The API container logs to the console, a rolling file, **and Seq** (`Seq__ServerUrl=http://seq`
is set in compose); calculation audit lines and app logs persist in the `api-logs` volume. Seq
runs with authentication disabled (`SEQ_FIRSTRUN_NOAUTHENTICATION=true`) for frictionless local
log viewing — open `http://localhost:5341` and watch events arrive as you use the app.

---

## Testing

The suite is layered:

| Layer | Tool | What it covers |
| ----- | ---- | -------------- |
| Backend unit | xUnit | Calculations (worked examples, boundaries, `decimal` exactness, commutativity, unit-interval), validator (range/precision boundaries, messages), registry (resolution, case-insensitivity, duplicate rejection), `FileCalculationLogger` (format, append, dir creation, relative-path resolution, **best-effort on failure**, concurrency), `GlobalExceptionHandler` (400/500 envelopes) |
| Backend integration | xUnit + `WebApplicationFactory` | Real API over HTTP: results + input echo, 400s (range/missing/non-numeric/unknown op/both-fields), operations contract, health, case-insensitive keys, JSON content-type, 405/404 routing, and the **audit log being written** through DI |
| Frontend unit/component | Vitest + RTL | Validation rules; form renders operations, submits, shows result (network mocked) |
| Full-stack e2e | Playwright | Real Chromium against the real API: both operations with boundary (0/1) and `decimal`-precision cases, operation switching, range/required/invalid-character/paste guarding, envelope error surfacing, and the offline banner **plus automatic recovery** |

```bash
# Backend — unit + integration tests
dotnet test

# Frontend — component + validation tests
cd frontend && npm test

# Full-stack e2e — Playwright launches the API + frontend (dev servers) and drives a real browser
cd frontend && npm run test:e2e

# Full-stack e2e against the Docker stack — brings up docker compose (API + nginx SPA + Seq),
# runs the browser tests against the containers, then tears the stack down
cd frontend && npm run test:e2e:docker
```

> The default e2e config (`frontend/playwright.config.ts`) starts the dev servers automatically.
> The Docker variant (`frontend/playwright.docker.config.ts`) runs `docker compose up --build`,
> waits for the API to be healthy, tests the dockerized SPA on `:8080`, and runs
> `docker compose down` on completion. Both need the browser binary once: `npx playwright install chromium`.

---

## API reference

All endpoints are versioned under `/api/v1`.

### Uniform response envelope

Every endpoint returns the same shape, so clients only parse one thing. `success` indicates
the outcome; `data` carries the payload on success; `error` carries a structured error on
failure (the other is `null`). HTTP status codes are still set correctly.

```jsonc
// success
{ "success": true, "data": { /* payload */ }, "error": null }

// failure
{ "success": false, "data": null, "error": { "message": "…", "fields": { /* optional */ } } }
```

### `GET /api/v1/operations`

Lists available operations (this drives the frontend dropdown, so adding an operation
server-side requires no frontend change).

```json
{
  "success": true,
  "data": [
    { "key": "combinedWith", "displayName": "Combined with" },
    { "key": "either", "displayName": "Either" }
  ],
  "error": null
}
```

### `POST /api/v1/calculations`

Request:

```json
{ "operation": "either", "a": 0.5, "b": 0.5 }
```

Success (`200 OK`):

```json
{
  "success": true,
  "data": { "operation": "either", "a": 0.5, "b": 0.5, "result": 0.75 },
  "error": null
}
```

Validation error (`400 Bad Request`) — the offending field is named under `error.fields` so
integrating tools can react programmatically:

```json
{
  "success": false,
  "data": null,
  "error": {
    "message": "One or more validation errors occurred.",
    "fields": { "A": ["'A' must be a probability between 0 and 1 inclusive."] }
  }
}
```

The same envelope is returned for a missing field, a non-numeric/unparseable value, an
unknown operation, and unexpected (`500`) errors.

> Results are returned as numbers by the API and formatted in the UI.

### Postman collection

A ready-to-run collection lives in [`postman/`](postman/):

- `ProbabilityCalculator.postman_collection.json` — every endpoint with success, boundary,
  `decimal`-precision, validation-error, and HTTP-semantics (405/404) requests. Each request
  has test scripts asserting the status code and the uniform envelope.
- `ProbabilityCalculator.local.postman_environment.json` — sets `baseUrl` to `http://localhost:5284`.

Import both into Postman, or run headless with [Newman](https://github.com/postmanlabs/newman):

```bash
npx newman run postman/ProbabilityCalculator.postman_collection.json \
  -e postman/ProbabilityCalculator.local.postman_environment.json
# 18 requests, 61 assertions
```

---

## Design decisions

- **Core / API split.** All calculation and validation logic lives in
  `ProbabilityCalculator.Core` with no web dependencies, so it is trivially unit-testable and
  reusable from any host (API, batch job, another service). The API is a thin HTTP adapter.

- **Strategy + registry for extensibility.** Each operation implements
  `IProbabilityCalculation` (`Key`, `DisplayName`, `Calculate`). `CalculationRegistry`
  dispatches by key via a dictionary lookup rather than a growing `switch`/`if-else`.
  **Adding a new calculation is a new class plus a one-line DI registration** in
  `DependencyInjection.cs` — nothing else changes, including the frontend (it reads the
  operation list from the API).

- **`decimal`, not `double`.** This is a fintech tool, so probabilities and results use
  `decimal`. It avoids binary floating-point drift (which could push a result a hair outside
  `[0, 1]`) and lets tests assert exact equality rather than tolerances. The arithmetic is
  simple, so `decimal`'s cost is irrelevant here.

- **Uniform response envelope.** Every response — success, validation error, and unexpected
  error — uses the same `{ success, data, error }` shape (`ApiResponse<T>`), so any client or
  integrating tool parses one contract. Errors are enveloped centrally in
  `GlobalExceptionHandler`; correct HTTP status codes are preserved alongside the envelope.

- **Global exception handling on both sides.**
  - *Backend:* `GlobalExceptionHandler` (an `IExceptionHandler`) is the single catch-all —
    malformed request bodies become a `400`, anything unexpected a logged `500`, both in the
    envelope.
  - *Frontend:* a React `ErrorBoundary` at the root catches render/lifecycle errors and shows
    a recoverable fallback (instead of a blank screen); a global `unhandledrejection` listener
    nets stray async errors. Expected, operational errors are still handled where they occur —
    the API client surfaces `error.fields` from the envelope, and the connection banner covers
    an unreachable backend.

- **Validation on both ends, backend is the source of truth.** The frontend mirrors the
  `[0, 1]` rule for instant feedback (UX only); the API re-validates every request. Request
  DTO fields are nullable (`decimal?`) so a missing or non-numeric value is caught and
  reported as a named field error instead of silently binding to `0`.

- **Thin `Program.cs`.** Endpoint mapping lives in a `MapCalculatorEndpoints()` extension and
  service wiring in `AddCalculatorServices()`, keeping the bootstrap small as the app grows.

- **Best-effort audit log (bonus).** Each calculation is appended to a text file
  (`logs/calculations.log`, path configurable via `appsettings.json`) with UTC timestamp,
  operation, inputs and result. Writes are serialised and **never block or fail a
  calculation** — any IO error is caught and logged via `ILogger`, and the result is still
  returned. This is the *business audit trail*, distinct from application logging below.

- **Structured application logging with Serilog.** Serilog is wired in as the backend for
  `Microsoft.Extensions.Logging` (`builder.Host.UseSerilog(...)`), so every `ILogger<T>` call —
  including the global exception handler and request logging (`UseSerilogRequestLogging`) —
  flows through configured sinks: **Console**, a **rolling File** (`logs/app-.log`), and
  **Seq** when `Seq:ServerUrl` is set (it is, in `docker compose`). Sinks/levels are
  configured in the `Serilog` section of `appsettings.json` — no code change to add or retune
  a sink. Seq gives searchable, structured logs locally; in production the same Serilog
  pipeline points at a managed sink (Application Insights / CloudWatch / Datadog / ELK).

- **No auth, no database.** Per the brief. CORS allowed origins come from configuration
  (never hardcoded) so dev and production origins are environment-driven.

- **Backend connectivity awareness.** The frontend polls the API (`useBackendStatus`). When
  the backend is unreachable it shows a fixed red banner across the top, and disables the
  operation selector and Calculate button with an explanatory tooltip; everything clears
  automatically once the backend is reachable again — no page refresh needed.

---

## Cloud & DevOps (how this would run in production)

The brief asks for an explanation rather than infrastructure files, so this is the intended
production shape.

### Deploy
- **Containerise** the API (multi-stage `dotnet publish` image — see
  [`src/ProbabilityCalculator.Api/Dockerfile`](src/ProbabilityCalculator.Api/Dockerfile)) and
  build the frontend to static assets served by nginx / a CDN (e.g. Azure Static Web Apps,
  S3 + CloudFront). The provided [`docker-compose.yml`](docker-compose.yml) runs the full
  stack — API, SPA, and Seq — locally, and is the template for the production topology.
- Run the API on a managed container platform — **Azure Container Apps / AWS ECS Fargate /
  Kubernetes** — fronted by a load balancer. The service is **stateless**, which makes
  horizontal scaling and rolling deploys straightforward.

### Scale & performance
- **Horizontal autoscaling** on CPU / request-rate / latency. Because the API holds no
  per-instance state, instances are interchangeable and scale to zero/many freely.
- Put the static frontend and (optionally) cacheable GET responses behind a **CDN** to keep
  latency low and offload the origin.
- **Global / multi-region (future option, not in this submission):** for users across regions
  and a 99.99% availability target, run the API **active-active in multiple regions** behind a
  global load balancer / front door with health-based routing and failover. Trade-off: real
  cost and operational complexity, only justified once usage and SLA demand it.

### Update (CI/CD)
- Pipeline (GitHub Actions / Azure DevOps): **build → run `dotnet test` and `npm test` →
  containerise → push → deploy**. Deploys are **gated on the `/health` probe** and rolled out
  via **rolling or blue-green** so a bad build never takes traffic. Easy, fast rollback.

### Monitoring, logging & troubleshooting
- **Health probe** (`/health`) for load-balancer liveness and uptime monitoring. (The service
  has no external dependencies, so a single liveness check is sufficient; a readiness check
  would be added if it gained dependencies.)
- **Structured logging is already in place via Serilog** (Console + rolling File + **Seq**).
  `docker compose up` brings up Seq at `http://localhost:5341` for searchable, structured logs
  in development. In production the *same* Serilog pipeline swaps the Seq sink for a managed
  central platform — **Application Insights / CloudWatch / Datadog / the ELK stack** — by
  configuration only. Add metrics + distributed tracing (OpenTelemetry) alongside. The
  file-based *calculation audit* log is fine for this exercise; at scale its synchronous append
  moves **off the request hot path** to an in-process queue (`System.Threading.Channels`)
  draining to a background writer, or becomes a structured Serilog event to the central sink.
- **Alerting** on error rate, p99 latency, and availability (SLO burn-rate) so issues surface
  before users report them. ASP.NET Core's per-request `traceId` correlates a user report to
  logs/traces; if clients need it in the body, the envelope can be extended with a `meta` block.

### Trade-offs summary
Start simple (single region, container platform, CDN, file log) and add complexity —
multi-region, queued logging, richer readiness checks — **only when usage, latency, and the
availability SLA justify the extra cost and operational burden**.
