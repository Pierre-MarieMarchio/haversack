import { chromiumArguments, discoverApps, findProjectRoot } from '@haversack/browser-smoke/apps';
import { defineConfig, devices } from '@playwright/test';

const args = chromiumArguments(discoverApps(findProjectRoot(import.meta.dirname), process.env), process.env);

export default defineConfig({
  testDir: 'journeys',
  fullyParallel: true,
  forbidOnly: true,
  reporter: [['list'], ['html', { open: 'never' }]],
  use: { ...devices['Desktop Chrome'], launchOptions: { args }, trace: 'retain-on-failure', screenshot: 'only-on-failure' },
  projects: [{ name: 'chromium' }],
});
