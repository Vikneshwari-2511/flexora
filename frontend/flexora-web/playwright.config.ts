import { defineConfig } from '@playwright/test';
export default defineConfig({
  testMatch: 'browser.spec.ts',
  timeout: 45000,
  workers: 1,
  use: {
    baseURL: process.env.FLEXORA_PACKAGED_DEMO === '1' ? 'https://localhost:7443' : 'https://localhost:4200',
    channel: 'chrome',
    ignoreHTTPSErrors: process.env.FLEXORA_PACKAGED_DEMO !== '1',
    viewport: { width: 1366, height: 850 },
    actionTimeout: 12500,
  },
});
