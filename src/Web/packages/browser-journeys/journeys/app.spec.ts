import { expect, test } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { app } from '../src/apps.ts';

const { origin } = app('App');

test('the App opens on its first screen, which a machine finds no defect in', async ({ page }) => {
  await page.goto(`${origin}/`);

  await expect(page.getByRole('heading', { level: 1, name: 'Haversack' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Commencer sans compte' })).toBeVisible();
  await expectNoAccessibilityViolations(page);
});
