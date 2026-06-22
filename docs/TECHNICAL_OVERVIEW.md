# Probability Calculator — Technical Overview

A deep, self-contained reference for the codebase: architecture, design decisions,
component interconnectivity, trade-offs, testing, and operations. Read top-to-bottom, or jump
via the table of contents.

> Companion docs: [root README](../README.md) (run/setup + DevOps story),
> [frontend README](../frontend/README.md), and the [Postman collection](../postman/).

---

## Table of contents

1. [The brief, and how the solution maps to it](#1-the-brief-and-how-the-solution-maps-to-it)
2. [Technology choices & versions](#2-technology-choices--versions)
3. [Solution structure](#3-solution-structure)
4. [Architecture at a glance](#4-architecture-at-a-glance)
5. [Backend deep dive](#5-backend-deep-dive)
6. [Frontend deep dive](#6-frontend-deep-dive)
7. [End-to-end interconnectivity](#7-end-to-end-interconnectivity)
8. [Design decisions & trade-offs](#8-design-decisions--trade-offs)
9. [Testing strategy](#9-testing-strategy)
10. [Cloud, scaling, HA & DevOps](#10-cloud-scaling-ha--devops)
11. [Extending the system](#11-extending-the-system)
12. [Security posture](#12-security-posture)
13. [Known limitations & next steps](#13-known-limitations--next-steps)
14. [Quick reference](#14-quick-reference)

---

## 1. The brief, and how the solution maps to it

**Brief:** a tool for investment consultants to enter two probabilities (each in `[0, 1]`)
and run one of two operations — `CombinedWith` = `P(A)·P(B)`, `Either` =
`P(A)+P(B)−P(A)·P(B)` — built as a C# backend + React/TypeScript frontend, with input
validation, unit tests, and (bonus) a calculation log and a documented scaling story. The
brief explicitly *excludes* auth and databases and warns against overengineering, while
asking the design to be credible for a small-to-medium enterprise app that may go global
with high usage, integrations, and 99.99% uptime.

| Requirement | Where it lives |
| --- | --- |
| Two valid probabilities `[0, 1]` | `ProbabilityValidator` (backend, source of truth) + `validation.ts` & `ProbabilityInput` (frontend UX) |
| `CombinedWith` / `Either` | `CombinedWithCalculation`, `EitherCalculation` (Core) |
| C# backend doing the calculation | `ProbabilityCalculator.Core` + `ProbabilityCalculator.Api` (ASP.NET Core Minimal API) |
| React/TS frontend | `frontend/` (Vite + React + TypeScript) |
| Input validation | Both ends; backend authoritative |
| Unit tests | xUnit (Core + API), Vitest/RTL (frontend), Playwright (e2e), Postman/Newman (API contract) |
| Bonus: calculation log (text file) | `FileCalculationLogger` |
| Bonus: cloud/DevOps writeup | [README — Cloud & DevOps](../README.md) + [§10](#10-cloud-scaling-ha--devops) |
| No auth, no DB, no overengineering | Honored — stateless API, file log, lean dependency set |

---

## 2. Technology choices & versions

| Layer | Choice | Why |
| --- | --- | --- |
| Backend runtime | **.NET 10** (current LTS, Nov 2025) | Longest support runway; modern Minimal API + native OpenAPI |
| Backend style | **ASP.NET Core Minimal API** | Right-sized for a small surface; thin HTTP layer; fast cold start |
| Numeric type | **`decimal`** | Fintech: avoids binary-float drift, exact equality in tests, results never land just outside `[0,1]` |
| Unit testing | **xUnit** + `WebApplicationFactory` | De-facto .NET standard; in-memory integration tests |
| API docs | **OpenAPI** (`Microsoft.AspNetCore.OpenApi`) + **Swagger UI** | Discoverable contract for integrating tools |
| Logging | **Serilog** behind `Microsoft.Extensions.Logging` (Console + File + **Seq** sinks) | Structured, config-driven logging; same pipeline targets a managed sink in prod |
| Containers | **Docker** (multi-stage API image, nginx SPA image) + **docker-compose** (API + SPA + Seq) | One-command full stack; production-shaped topology |
| Frontend | **Vite + React 19 + TypeScript** | Fast dev loop, typed contracts, lightweight SPA |
| Frontend testing | **Vitest + React Testing Library** | Vite-native, fast, behavior-focused |
| E2E | **Playwright** | Real-browser, full-stack confidence |
| API contract tests | **Postman + Newman** | Shareable, CI-runnable contract suite |

All three .NET projects target `net10.0`. No database, no auth libraries, no state store —
deliberately minimal.

---

## 3. Solution structure

```
ada-gallagher/
├── ProbabilityCalculator.slnx
├── src/
│   ├── ProbabilityCalculator.Core/          # Domain — no web dependencies
│   │   ├── Interfaces/
│   │   │   ├── IProbabilityCalculation.cs    # Strategy contract (Key, DisplayName, Calculate)
│   │   │   └── ICalculationRegistry.cs        # Lookup + listing contract
│   │   ├── Calculations/
│   │   │   ├── CombinedWithCalculation.cs     # a * b
│   │   │   ├── EitherCalculation.cs           # a + b - a*b
│   │   │   ├── CalculationRegistry.cs         # keyed dispatch, dup-key guard
│   │   │   └── OperationDescriptor.cs         # (key, displayName) DTO for listing
│   │   └── Validation/
│   │       └── ProbabilityValidator.cs        # [0,1] rule → structured result
│   └── ProbabilityCalculator.Api/            # Thin HTTP adapter
│       ├── Program.cs                         # Composition + middleware pipeline
│       ├── DependencyInjection.cs             # DI extension members + CORS
│       ├── Endpoints/CalculatorEndpoints.cs   # /api/v1 routes
│       ├── Contracts/                         # ApiResponse<T>, ApiError, request/response DTOs
│       ├── Logging/                           # ICalculationLogger + FileCalculationLogger (+ options)
│       ├── GlobalExceptionHandler.cs          # All errors → uniform envelope
│       └── Dockerfile                          # Multi-stage API image
├── docker-compose.yml                         # Full stack: API + SPA + Seq
├── frontend/Dockerfile, nginx.conf            # SPA build + static serving
├── tests/
│   └── ProbabilityCalculator.Tests/          # xUnit: Core unit + API integration
│       ├── Core/                              # CalculationTests, RegistryTests, ValidatorTests
│       └── Api/                               # CalculatorApiTests, FileCalculationLoggerTests,
│                                              #   GlobalExceptionHandlerTests, CalculationLoggingTests
├── frontend/                                  # Vite + React + TS SPA
│   ├── src/
│   │   ├── main.tsx                           # Root: ErrorBoundary + unhandledrejection net
│   │   ├── App.tsx                            # Wires status hook → banner + form
│   │   ├── api/calculatorApi.ts               # Typed client; unwraps the envelope
│   │   ├── hooks/useBackendStatus.ts          # Polls API; online/offline + operations
│   │   ├── components/
│   │   │   ├── CalculatorForm.tsx             # Orchestrates inputs, submit, result
│   │   │   ├── ProbabilityInput.tsx           # Guarded numeric input + clear (×)
│   │   │   ├── ConnectionBanner.tsx           # Red offline banner
│   │   │   └── ErrorBoundary.tsx              # Global UI exception handler
│   │   └── validation.ts                      # Client-side [0,1] mirror (UX only)
│   ├── e2e/                                   # Playwright specs + CalculatorPage + docker.teardown
│   ├── playwright.config.ts                   # e2e: self-launched dev servers (:5173)
│   ├── playwright.docker.config.ts            # e2e: dockerized stack (:8080), compose up/down
│   ├── Dockerfile, nginx.conf                 # SPA build + static serving
│   └── .dockerignore
├── postman/                                   # Collection + local environment
└── docs/                                      # This document
```

**The one rule that governs the layout:** *dependencies point inward.* `Api` depends on
`Core`; `Core` depends on nothing (no ASP.NET, no IO). That keeps the math/validation pure
and trivially testable, and means the engine could be reused from a batch job, a queue
consumer, or another service without dragging in the web stack.

---

## 4. Architecture at a glance

```mermaid
flowchart LR
    subgraph Browser
      UI[React SPA<br/>Vite build]
    end
    subgraph API["ProbabilityCalculator.Api (ASP.NET Core)"]
      MW[Middleware:<br/>ExceptionHandler → CORS]
      EP["/api/v1 endpoints<br/>+ /health + /swagger"]
      LOG[FileCalculationLogger]
    end
    subgraph Core["ProbabilityCalculator.Core (pure domain)"]
      REG[CalculationRegistry]
      CALC[IProbabilityCalculation<br/>CombinedWith / Either]
      VAL[ProbabilityValidator]
    end
    FILE[(calculations.log<br/>text file)]

    UI -- "HTTP JSON<br/>{success,data,error}" --> MW --> EP
    EP --> REG --> CALC
    EP --> VAL
    EP --> LOG --> FILE
```

Three tiers, one direction of dependency. The API is a thin translation layer between HTTP
and the domain; the domain holds all business rules; the log file is the only side effect.

---

## 5. Backend deep dive

### 5.1 Core domain — Strategy + Registry

Each operation is a **Strategy**: a self-contained class implementing
`IProbabilityCalculation` (`Key`, `DisplayName`, `decimal Calculate(decimal a, decimal b)`).

```csharp
public sealed class CombinedWithCalculation : IProbabilityCalculation
{
    public string Key => "combinedWith";
    public string DisplayName => "Combined with";
    public decimal Calculate(decimal a, decimal b) => a * b;
}
```

`CalculationRegistry` is the **dispatcher**: it receives all registered strategies from DI,
indexes them by key in a case-insensitive dictionary (rejecting duplicate keys *eagerly* so
misconfiguration fails fast at startup), and exposes:

- `TryGet(key, out calc)` — resolve by key, returns `false` (not throw) for unknown/blank
  keys so the endpoint can map that to a clean `400`.
- `List()` — `OperationDescriptor`s for clients, ordered by display name.

**Why this matters (the headline extensibility story):** adding an operation is *one new
class + one DI line*. The engine dispatches via dictionary lookup, so there is no growing
`switch`/`if-else`, and the frontend needs no change because it reads the operation list
from `/api/v1/operations`. This is the Open/Closed Principle in practice.

### 5.2 Validation

`ProbabilityValidator.Validate(decimal? value, string fieldName)` returns a structured
`ProbabilityValidationResult` (`IsValid`, `Value`, `FieldName`, `ErrorMessage`) instead of
throwing — an out-of-range input is an *expected* client error, not an exceptional
condition. The value is **nullable** so a missing/unparseable field is reported explicitly
("required") rather than silently becoming `0`.

### 5.3 The HTTP layer — Minimal API, versioned, thin

`Program.cs` is intentionally tiny (compose services → build → pipeline → run). Routes live
in `CalculatorEndpoints.MapCalculatorEndpoints()` so the bootstrap stays clean as the
surface grows. All business routes are under **`/api/v1`** for a stable, versioned contract.

| Method & path | Purpose |
| --- | --- |
| `GET /health` | Liveness probe (`{ "status": "healthy" }`) for load balancers/monitoring |
| `GET /api/v1/operations` | Lists operations (drives the UI dropdown) |
| `POST /api/v1/calculations` | Runs an operation over two probabilities |
| `GET /openapi/v1.json`, `GET /swagger` | OpenAPI document + Swagger UI |

The `POST` handler validates operation key + both probabilities, accumulates **all** errors
(so the client can fix everything at once), and on success resolves the strategy, computes,
writes the audit entry, and returns the result — all wrapped in the envelope.

### 5.4 Uniform response envelope

Every response uses `ApiResponse<T>`:

```jsonc
// success
{ "success": true,  "data": { "operation": "either", "a": 0.5, "b": 0.5, "result": 0.75 }, "error": null }
// failure
{ "success": false, "data": null, "error": { "message": "…", "fields": { "A": ["…"] } } }
```

One shape for everything means a client writes one parser. `ApiResponse<T>.Ok(data)` /
`.Fail(message, fields)` are the only ways to construct it.

### 5.5 Global exception handling

`GlobalExceptionHandler` (an `IExceptionHandler`) is the single catch-all: a malformed/
unparseable body (`BadHttpRequestException`) → `400` envelope naming the `request` field; any
other unhandled exception → logged `500` envelope with a generic message (no internal leak).
`AddProblemDetails()` is registered only to satisfy the exception-handler middleware's
required fallback; since the handler returns `true` for everything, that fallback never fires.

### 5.6 Audit logging — best-effort, non-blocking contract

`FileCalculationLogger` appends one line per calculation — **date, operation, inputs,
result** — to a configurable text file (`CalculationLog:FilePath`, default
`logs/calculations.log`; relative paths resolve against the content root).

Design points worth highlighting:

- **Best-effort:** any IO failure is caught and surfaced via `ILogger` — it *never* breaks a
  calculation. The `ICalculationLogger` contract documents "never throws."
- **Thread-safe:** writes are serialised with a `SemaphoreSlim` so concurrent requests don't
  interleave or corrupt lines.
- **Testable clock:** the timestamp comes from an injected `TimeProvider` (not
  `DateTime.UtcNow`), so tests assert exact timestamps.
- **Scale path:** the synchronous append still sits on the request path; at scale it moves to
  an in-process queue (`System.Threading.Channels`) draining to a background writer, or to a
  centralised logging sink. The interface stays the same — callers don't change.

> **Audit log vs application logging — two distinct things.** `FileCalculationLogger` is the
> *business audit trail* (one line per calculation). *Application/diagnostic* logging goes
> through **Serilog** (next section). They're intentionally separate concerns.

### 5.6a Application logging — Serilog behind `Microsoft.Extensions.Logging`

Serilog is registered as the logging backend in `Program.cs`
(`builder.Host.UseSerilog(...)`), so it doesn't replace the `ILogger<T>` API — it *implements*
it. Every existing `ILogger<T>` call (the global exception handler, the audit logger's failure
path, framework logs) flows through Serilog's sinks. `app.UseSerilogRequestLogging()` adds one
tidy structured line per HTTP request (method, path, status, elapsed ms).

Sinks and levels are configured in the **`Serilog` section of `appsettings.json`** (so adding
or retuning a sink is config, not code):

- **Console** — human-readable dev output.
- **Rolling File** — `logs/app-.log`, daily roll, 7 files retained, structured output template.
- **Seq** — added in code when `Seq:ServerUrl` is set (it is, in `docker compose`); gives a
  searchable, structured log UI at `http://localhost:5341`.

In production the *same* pipeline points the network sink at a managed platform (Application
Insights / CloudWatch / Datadog / ELK) by configuration alone. `Seq:ServerUrl` is deliberately
**not** set in `appsettings.json`, so local `dotnet run` logs to Console + File only (no
connection noise from a Seq that isn't running); `docker compose` sets it, enabling the Seq
sink there.

### 5.7 Composition root & configuration

`DependencyInjection.cs` uses C# **extension members** on `IServiceCollection`:

- `AddCalculatorServices` registers both strategies, the registry, the logger (+ its options
  bound from config), and `TimeProvider.System`. All are **singletons** — they're stateless
  and immutable, so one instance is safe and cheap.
- `AddFrontendCors` builds the CORS policy from `Cors:AllowedOrigins` (config-driven, never
  hardcoded — dev uses `http://localhost:5173`; prod would list the CDN/front-door origin).

---

## 6. Frontend deep dive

### 6.1 Component & data flow

```mermaid
flowchart TD
    MAIN[main.tsx<br/>ErrorBoundary + unhandledrejection] --> APP[App.tsx]
    APP -->|useBackendStatus| HOOK[poll /operations every 5s]
    APP -->|status offline| BANNER[ConnectionBanner]
    APP --> FORM[CalculatorForm]
    FORM --> INA[ProbabilityInput A]
    FORM --> INB[ProbabilityInput B]
    FORM -->|calculate| CLIENT[calculatorApi]
    HOOK --> CLIENT
    CLIENT -->|HTTP| API[(Backend)]
```

`App` owns nothing but composition: it calls `useBackendStatus()` and passes the resulting
status + operations down. State that belongs to the form (inputs, result, error) lives in
`CalculatorForm`.

### 6.2 `useBackendStatus` — connectivity & auto-recovery

A polling hook that hits `/api/v1/operations` every 5s (the call doubles as a reachability
check and keeps the operation list fresh). It transitions `checking → online/offline` and
**recovers on its own** when the backend returns — no refresh needed. It uses an
`AbortController` and a `cancelled` guard for clean teardown, avoiding state updates after
unmount.

### 6.3 `ProbabilityInput` — guarded entry

A reusable, controlled input enforcing the spec *as you type*:

- **Character blocking (keydown):** rejects the minus sign, letters/symbols/exponents, and a
  second decimal point — each flashes a tooltip explaining why.
- **Range blocking (change):** rejects any change whose value parses above `1` — `onChange`
  isn't called, so the controlled input reverts to the last valid value and a warning shows.
- **Paste guard:** non-numeric pastes are blocked; out-of-range pastes fall through to the
  range guard.
- **Clear (×) button:** clears the field *and* the result (via an `onClear` callback the form
  wires up), then refocuses.
- Implemented as `type="text"` + `inputMode="decimal"` (not `type="number"`) — see
  [§8](#8-design-decisions--trade-offs) for why.

### 6.4 API client & error model

`calculatorApi.ts` is the typed boundary. A shared `unwrap<T>()` parses the envelope: returns
`data` on success, or throws an `ApiError` carrying `error.message` + `error.fields`
(`fieldErrors`). `getOperations` and `calculate` both go through it. Base URL comes from
build-time env (`import.meta.env.API_BASE_URL`), defaulting to `http://localhost:5284`.

### 6.5 Error handling layers (mirrors the backend)

- **`ErrorBoundary`** (wraps `<App>`) — catches render/lifecycle crashes, shows a recoverable
  "Something went wrong / Reload" fallback. The frontend counterpart to
  `GlobalExceptionHandler`.
- **`unhandledrejection` listener** (`main.tsx`) — nets stray async errors.
- **Operational errors** handled where they occur — `ApiError.fieldErrors` surfaced in the
  form; `ConnectionBanner` for an unreachable backend.

### 6.6 Validation mirror

`validation.ts` re-implements the `[0,1]` rule for instant feedback only. **The backend is
the source of truth and re-validates every request** — the client copy is UX, not security.

---

## 7. End-to-end interconnectivity

A successful calculation, end to end:

```mermaid
sequenceDiagram
    participant U as User
    participant F as CalculatorForm
    participant C as calculatorApi
    participant M as Middleware
    participant E as CalculatorEndpoints
    participant R as CalculationRegistry
    participant L as FileCalculationLogger

    U->>F: enter 0.5 / 0.5, pick "Either", Calculate
    F->>F: client validateProbability (UX)
    F->>C: calculate({operation,a,b})
    C->>M: POST /api/v1/calculations
    M->>E: (CORS ok, no exception)
    E->>E: validate operation + A + B
    E->>R: TryGet("either")
    R-->>E: EitherCalculation
    E->>E: Calculate(0.5,0.5)=0.75
    E->>L: LogAsync(entry)  (best-effort)
    L-->>E: (awaited, then) ok
    E-->>C: 200 { success:true, data:{result:0.75}, error:null }
    C->>C: unwrap → data
    C-->>F: { result: 0.75 }
    F-->>U: "Result: 0.75"
```

**The contract is the seam.** The frontend and backend share no code, only the JSON shape:
the operation list (so the UI never hardcodes operations) and the response envelope (so the
client has one parser). CORS is configured server-side from config; in dev the API allows
`http://localhost:5173`.

---

## 8. Design decisions & trade-offs

| Decision | Rationale | Trade-off / alternative |
| --- | --- | --- |
| **`decimal` over `double`** | Fintech correctness: no binary drift, exact test equality, results stay in `[0,1]` | Slower arithmetic (irrelevant here) |
| **.NET 10 (current LTS)** | Longest support runway; modern Minimal API/OpenAPI | Bleeding-ish vs the previous LTS; chose current on purpose |
| **Core/Api split** | Pure, reusable, fast-to-test domain; web concerns isolated | One more project than a single-assembly app |
| **Strategy + Registry** | Add operations without touching existing code; no `switch` | Marginally more ceremony than an `if/else` for two ops — pays off as ops grow |
| **Uniform `{success,data,error}` envelope** | One client parser; consistent success/error handling | Not RFC 7807 ProblemDetails — loses some proxy/tooling familiarity (deliberate, per requirement) |
| **Global exception handler** | Single place to shape every error; no leaks | Needs `AddProblemDetails()` to satisfy middleware fallback |
| **Singleton lifetimes** | Strategies/registry/logger are stateless & immutable | Must stay stateless; documented |
| **Synchronous file log on request path** | Simplest correct thing for the brief; awaited so tests are deterministic | Adds write latency; scale path is a background queue/centralised sink |
| **Frontend `type="text"` + `inputMode="decimal"`** | `type="number"` hides caret/selection and sanitizes intermediate values, breaking prospective-value range checks | Lose native numeric semantics (re-implemented; no spinners needed anyway) |
| **No DB / no auth** | Per the brief; calculation is pure, audit log is a file | Not production-complete by design |
| **Client validation mirrors server** | Fast UX feedback | Duplicated rule — backend remains authoritative |

---

## 9. Testing strategy

A layered pyramid; each layer answers a different question.

| Layer | Tool | Count | Answers |
| --- | --- | --- | --- |
| Core unit | xUnit | — | Is the math/validation/registry correct in isolation? |
| API integration | xUnit + `WebApplicationFactory` | — | Does the real HTTP surface behave (status, envelope, routing, logging)? |
| Frontend unit/component | Vitest + RTL | 27 | Do components render, guard input, and surface errors? |
| Full-stack e2e | Playwright | 22 | Does a real browser against the real API actually work? |
| API contract | Postman + Newman | 61 assertions | Is the documented contract honored (shareable/CI-runnable)? |

**Backend total: 61 tests.** Notable coverage:

- Calculations: worked examples, **boundaries (0/1)**, **`decimal` exactness** (`0.1×0.2=0.02`),
  commutativity, results in `[0,1]`.
- Validator: range + precision boundaries (`0.9999999999` ok / `1.0000000001` rejected),
  message content, required/missing.
- Registry: resolution, **case-insensitivity**, **duplicate-key rejection**.
- `FileCalculationLogger`: format (date/op/inputs/result), append, dir creation, relative-path
  resolution, **best-effort on failure** (forced deterministically), **concurrency** (50
  parallel writes → 50 intact lines).
- `GlobalExceptionHandler`: 400/500 envelopes on a real `DefaultHttpContext`.
- API: input echo, all 400 variants (range/missing/non-numeric/unknown-op/both-fields),
  operations contract, health, case-insensitive keys, JSON content-type, **405/404 routing**,
  and the **audit log being written through DI** end-to-end.

**Frontend/e2e highlights:** input guarding (chars, **values > 1**, paste), clear button,
operation switching, envelope error surfacing, and the **offline banner + automatic
recovery** (blocks the API, sees the banner, unblocks, confirms recovery). The e2e uses a
`CalculatorPage` page object so specs read as intent.

**Two e2e run modes** (same 22 specs):
- `npm run test:e2e` (`playwright.config.ts`) — Playwright starts the API + Vite dev server
  itself and tests against `:5173`. Fast loop for development.
- `npm run test:e2e:docker` (`playwright.docker.config.ts`) — Playwright runs
  `docker compose up --build`, waits for API health, tests the **dockerized** nginx SPA on
  `:8080`, and a `globalTeardown` runs `docker compose down` afterwards. Validates the
  production-shaped containers end to end.

Run them:

```bash
dotnet test                                   # backend (Core + API)
cd frontend && npm test                       # frontend unit/component
cd frontend && npm run test:e2e               # full-stack (Playwright starts dev servers)
cd frontend && npm run test:e2e:docker        # full-stack against the Docker stack (up → test → down)
npx newman run postman/ProbabilityCalculator.postman_collection.json \
  -e postman/ProbabilityCalculator.local.postman_environment.json
```

---

## 10. Cloud, scaling, HA & DevOps

The brief asks for this as a *written* story (no infra files). Summary; the
[README](../README.md) carries the full narrative.

- **Containerize** the API (multi-stage .NET image, already in the repo) and serve the built
  SPA as static assets via nginx/CDN. `docker compose up --build` runs the full stack — API,
  SPA, and **Seq** — locally and is the template for the production topology. The API is
  **stateless**, so it scales horizontally with no session affinity.
- **Deploy** behind a load balancer + CDN; autoscale on CPU/RPS. Health-gated **rolling /
  blue-green** deploys keyed off `/health`.
- **CI/CD:** build → `dotnet test` + `npm test` + Playwright + Newman → containerize → deploy.
- **High availability (99.99%):** present multi-region active-active as the *future* option
  for global latency + HA (not part of this submission).
- **Observability:** structured application logging is already implemented with **Serilog**
  (Console + rolling File + **Seq**); `docker compose` ships Seq for a local structured-log UI.
  In production the same Serilog pipeline targets a managed platform (Application Insights /
  CloudWatch / Datadog / ELK) by configuration only; add metrics + tracing via OpenTelemetry.
  The **file audit log is fine for this exercise**; at scale its append moves off the hot path
  to a background queue or becomes a structured Serilog event.
- **Troubleshooting:** correlate via the request `traceId`; alert on error rate, p99 latency,
  and SLO burn-rate.

---

## 11. Extending the system

### Add a new calculation (e.g. `NotBoth` = `1 − P(A)·P(B)`)

1. Add `Core/Calculations/NotBothCalculation.cs` implementing `IProbabilityCalculation`
   (`Key = "notBoth"`, a `DisplayName`, the `Calculate` body).
2. Register one line in `DependencyInjection.AddCalculatorServices`:
   `services.AddSingleton<IProbabilityCalculation, NotBothCalculation>();`

That's it. The registry picks it up, `/api/v1/operations` lists it, and the frontend dropdown
shows it — **no API, frontend, or test refactor required**. Add a unit test for the new math.

### Add a new endpoint

Add it inside `MapCalculatorEndpoints` (or a new `Map…Endpoints` extension) under the
versioned group, returning `ApiResponse<T>`. `Program.cs` stays thin.

---

## 12. Security posture

Auth/authorization are explicitly out of scope. What *is* considered:

- **Input integrity:** strict server-side validation; nullable DTO fields prevent silent
  `0`-coercion; the global handler returns generic `500` messages (no stack/PII leak).
- **CORS:** allow-list from config, not `*` — only known origins may call from the browser.
- **No injection surface:** no DB, no shell-out; inputs are numbers.
- **Dependency minimalism:** small surface area to patch/audit.
- Production additions would include auth (gateway/JWT), rate limiting, and request size
  limits — none required by the brief.

---

## 13. Known limitations & next steps

- **Single-node file log** — fine for the exercise; would move to a queue + centralised sink
  (see §10).
- **No persistence/auth/rate-limiting** — out of scope by the brief; first additions for prod.
- **Two operations** — by design; the architecture is built to add more cheaply (§11).
- **Frontend config** — base URL is read from build-time env with a localhost default;
  per-environment builds would set it via the bundler/CI.
- **Multi-region** — documented as the HA path, not implemented.

---

## 14. Quick reference

**Endpoints**

| Method | Path | Body | Success |
| --- | --- | --- | --- |
| GET | `/health` | — | `{ "status": "healthy" }` |
| GET | `/api/v1/operations` | — | envelope → `[{key,displayName}]` |
| POST | `/api/v1/calculations` | `{operation,a,b}` | envelope → `{operation,a,b,result}` |
| GET | `/swagger`, `/openapi/v1.json` | — | Swagger UI / OpenAPI doc |

**Operations:** `combinedWith` = `a·b`; `either` = `a + b − a·b`. Inputs in `[0,1]`.

**Commands**

```bash
dotnet run --project src/ProbabilityCalculator.Api   # API → http://localhost:5284 (/swagger)
cd frontend && npm run dev                            # SPA → http://localhost:5173
dotnet test                                           # backend tests
cd frontend && npm test && npm run test:e2e           # frontend + e2e (dev servers)
cd frontend && npm run test:e2e:docker                # e2e against the Docker stack (up → test → down)
docker compose up --build                             # full stack + Seq (logs → http://localhost:5341)
```
