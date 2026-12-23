import { defineConfig } from '@playwright/test';
export default defineConfig({
  testMatch: 'browser.spec.ts',
  timeout: 45000,
  workers: 1,
  use: {
    baseURL: 'https://localhost:4200',
    channel: 'chrome',
    ignoreHTTPSErrors: true,
    viewport: { width: 1366, height: 850 },
    actionTimeout: 12500,
  },
});
