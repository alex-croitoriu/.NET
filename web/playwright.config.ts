import { randomBytes } from 'node:crypto'
import os from 'node:os'
import path from 'node:path'
import { defineConfig, devices } from '@playwright/test'

import { API_URL, WEB_URL } from './e2e/ports.ts'

// End-to-end tests (npm run test:e2e) run against their own API and dev server (ports in e2e/ports.ts):
// - the API (Development), with its own SQLite file, a throwaway JWT key and a looser login limit
//   (the same settings CI's api-contract job uses);
// - Vite, proxying /api to that API.
export default defineConfig({
  testDir: 'e2e',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  reporter: [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL: WEB_URL,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: [
    {
      command: `dotnet run --project ../CampusMarket.csproj --no-launch-profile --urls ${API_URL}`,
      url: `${API_URL}/openapi/v1.json`,
      // The first run builds the API.
      timeout: 180_000,
      reuseExistingServer: !process.env.CI,
      env: {
        ASPNETCORE_ENVIRONMENT: 'Development',
        // Kept between runs in the temp folder; every test creates its own members and listings.
        ConnectionStrings__Default: `Data Source=${path.join(os.tmpdir(), 'campusmarket-e2e.db')}`,
        Jwt__SigningKey: randomBytes(48).toString('base64'),
        RateLimiting__Login__PermitLimit: '100',
      },
    },
    {
      command: `npm run dev -- --port ${new URL(WEB_URL).port} --strictPort`,
      url: WEB_URL,
      reuseExistingServer: !process.env.CI,
      env: { API_URL },
    },
  ],
})
