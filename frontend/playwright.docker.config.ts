import { defineConfig, devices } from '@playwright/test';

// Docker e2e: Playwright brings up the entire containerized stack (API + nginx SPA + Seq)
// via `docker compose up --build`, waits until the API is healthy, runs the browser tests
// against the dockerized SPA on :8080, then tears the stack down when it kills the process.
//
//   npm run test:e2e:docker
//
// Use the default `playwright.config.ts` for the fast dev-server loop instead.
const WEB_URL = 'http://localhost:8080';
const API_HEALTH = 'http://localhost:5284/health';

export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  reporter: 'list',
  // Guarantee the stack is stopped after the run (webServer kill alone may not on Windows).
  globalTeardown: './e2e/docker.teardown.ts',
  use: {
    baseURL: WEB_URL,
    trace: 'on-first-retry',
  },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
  ],
  webServer: {
    // cwd is the repo root (parent of this config's frontend/ dir) where docker-compose.yml lives.
    command: 'docker compose up --build',
    cwd: '..',
    // Gate on API health — the slowest dependency; the nginx SPA is up well before this.
    url: API_HEALTH,
    reuseExistingServer: !process.env.CI,
    timeout: 300_000, // allow for image builds on a cold cache
  },
});
