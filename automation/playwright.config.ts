import { defineConfig, devices } from '@playwright/test';

// Runs against the full Docker stack (docker compose up). Start it first; see the README.
export default defineConfig({
  testDir: './tests',
  // One worker: the tests change real data, and two of them must not pick the same request.
  workers: 1,
  fullyParallel: false,
  retries: process.env.CI ? 1 : 0,
  timeout: 30_000,
  // The first query after the stack starts can be slow while SQL Server warms up.
  expect: { timeout: 10_000 },
  reporter: process.env.CI ? [['list'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: process.env.BASE_URL ?? 'http://localhost:8080',
    locale: 'he-IL',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
});
