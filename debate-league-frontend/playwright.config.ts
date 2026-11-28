import { randomBytes } from 'node:crypto';
import { defineConfig, devices } from '@playwright/test';

// End-to-end tests drive the real stack: the Vite dev server, the API and a PostgreSQL database.
// The database must already exist with the migrations applied (see e2e/README.md); every test
// registers its own uniquely named users, so it never depends on existing data.
//
// AI scoring stays on the deterministic mock (FeatureFlags:EnableAIEvaluation=false): the tests never
// call OpenAI.

const API_URL = 'http://localhost:5024';
const WEB_URL = 'http://localhost:3000'; // the API's CORS only allows this origin

const connection =
  process.env.E2E_DB_CONNECTION ??
  'Host=localhost;Port=5433;Database=debateleague;Username=debateleague;Password=debateleague_dev';

export default defineConfig({
  testDir: './e2e',
  timeout: 90_000,
  expect: { timeout: 15_000 },
  fullyParallel: false,
  workers: 1,
  retries: process.env.CI ? 1 : 0,
  reporter: process.env.CI ? [['github'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: WEB_URL,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: [
    {
      command: 'npm run dev',
      url: WEB_URL,
      reuseExistingServer: !process.env.CI,
      timeout: 60_000,
    },
    {
      command: 'dotnet run --project ../DebateLeague.API --no-launch-profile',
      url: `${API_URL}/health/ready`,
      reuseExistingServer: !process.env.CI,
      timeout: 180_000,
      env: {
        ASPNETCORE_ENVIRONMENT: 'Development',
        ASPNETCORE_URLS: API_URL,
        JWT__SigningKey: randomBytes(64).toString('base64url'),
        ConnectionStrings__Default: connection,
        FeatureFlags__EnableAIEvaluation: 'false',
        Evaluation__PollIntervalSeconds: '1',
        RateLimiting__AuthPermitPerMinute: '1000',
      },
    },
  ],
});
