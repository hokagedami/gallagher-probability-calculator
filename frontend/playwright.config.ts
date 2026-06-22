import { defineConfig, devices } from '@playwright/test';

// Full-stack e2e. By default Playwright launches the real backend API and the frontend dev
// server itself and drives a browser against them. When E2E_BASE_URL is set (e.g. pointing at
// the dockerized SPA on :8080), it targets that running instance instead and starts no servers.
const API_URL = 'http://localhost:5284';
const WEB_URL = 'http://localhost:5173';

const externalBaseUrl = process.env.E2E_BASE_URL;

export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  reporter: 'list',
  use: {
    baseURL: externalBaseUrl ?? WEB_URL,
    trace: 'on-first-retry',
  },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
  ],
  // Against an external (e.g. Docker) instance, don't manage any servers.
  webServer: externalBaseUrl
    ? undefined
    : [
        {
          command: 'dotnet run --project ../src/ProbabilityCalculator.Api --urls ' + API_URL,
          url: `${API_URL}/health`,
          reuseExistingServer: !process.env.CI,
          timeout: 120_000,
        },
        {
          command: 'npm run dev',
          url: WEB_URL,
          reuseExistingServer: !process.env.CI,
          timeout: 60_000,
        },
      ],
});
