import { defineConfig, devices } from '@playwright/test';

export default defineConfig({
  testDir: './tests',
  fullyParallel: false,
  retries: 0,
  workers: 1,
  timeout: 60_000,
  outputDir: './test-results',
  reporter: [['list']],
  use: {
    baseURL: process.env['E2E_BASE_URL'] || 'http://localhost:4200',
    screenshot: 'only-on-failure',
    trace: 'retain-on-failure',
    headless: true
  },
  projects: [
    {
      name: 'chromium',
      use: { ...devices['Desktop Chrome'] }
    }
  ]
});
