import { defineConfig, devices } from '@playwright/test';
import { chromiumArguments, discoverApps, findProjectRoot } from './src/apps.ts';

// A stack reached on another host than the loopback is no secure context, which would make Chromium refuse the headers the smoke checks.
const args = chromiumArguments(discoverApps(findProjectRoot(import.meta.dirname), process.env), process.env);

const developmentPort = 4390;

export default defineConfig({
  testDir: 'smoke',
  reporter: 'list',
  use: { ...devices['Desktop Chrome'], launchOptions: { args } },
  projects: [{ name: 'chromium' }],
  // The page that shows every component exists in development only, so no served app can give it.
  // Playwright makes this port the base of every relative address.
  webServer: {
    command: `pnpm --filter app dev --port ${String(developmentPort)}`,
    port: developmentPort,
    reuseExistingServer: false,
  },
});
