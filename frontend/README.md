# Probability Calculator — Frontend

React + TypeScript single-page app (built with Vite) for the Probability Calculator.
See the [root README](../README.md) for the full project overview, architecture, and the
Cloud & DevOps notes.

## Structure

```
src/
├── api/calculatorApi.ts          # Typed client; unwraps the { success, data, error } envelope
├── hooks/useBackendStatus.ts     # Polls the API; drives online/offline state + operations
├── components/
│   ├── CalculatorForm.tsx        # The calculator UI
│   ├── ProbabilityInput.tsx      # Numeric input: blocks invalid chars + values >1, warns, clear (×) button
│   ├── ConnectionBanner.tsx      # Red banner shown when the backend is unreachable
│   └── ErrorBoundary.tsx         # Global UI exception handler (recoverable fallback)
├── validation.ts                 # Client-side [0,1] checks (UX only; backend is source of truth)
└── *.test.ts(x)                  # Vitest + React Testing Library tests
e2e/                              # Playwright full-stack tests (real browser → real API)
```

## Error handling

- **`ErrorBoundary`** (wrapping `<App>` in `main.tsx`) catches render/lifecycle errors and
  shows a recoverable fallback — the counterpart to the backend's `GlobalExceptionHandler`.
- A global `unhandledrejection` listener nets stray async errors.
- Expected errors are handled where they occur: the API client throws an `ApiError` carrying
  `error.fields` from the response envelope, and `ConnectionBanner` covers an unreachable API.

## Commands

```bash
npm install          # install dependencies
npm run dev          # start dev server (http://localhost:5173)
npm run build        # type-check + production build
npm test             # unit/component tests (Vitest + RTL)
npm run test:e2e     # full-stack e2e (Playwright launches the API + frontend dev servers)
npm run test:e2e:docker  # full-stack e2e against the Docker stack (compose up → test → down)
```

## Docker

The SPA has a multi-stage [`Dockerfile`](Dockerfile) (Node build → nginx static serving, see
[`nginx.conf`](nginx.conf) for the SPA fallback). It's orchestrated with the API and Seq via
the root [`docker-compose.yml`](../docker-compose.yml): `docker compose up --build`.

## Configuration

The API base URL is read from `API_BASE_URL` (see [.env.example](.env.example)); it
defaults to `http://localhost:5284`.

> First e2e run needs the browser binary: `npx playwright install chromium`.
