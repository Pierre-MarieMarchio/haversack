import type { Page } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { tabTo } from '../src/keyboard.ts';
import { openSpaceCreation } from '../src/new-space.ts';
import { signInWithKeyboard } from '../src/sign-in.ts';

async function expectHiddenTitleToTakeNoRoom(page: Page): Promise<void> {
  const title = await page.getByRole('heading', { level: 1, name: 'Haversack' }).boundingBox();
  expect(title?.width).toBeLessThanOrEqual(1);

  const back = await page.getByRole('link', { name: 'Retour au tableau de bord' }).boundingBox();
  const message = await page.getByRole('alert').boundingBox();
  const rowGap = await page.locator('main').evaluate((main) => parseFloat(getComputedStyle(main).rowGap));
  expect((message?.y ?? 0) - ((back?.y ?? 0) + (back?.height ?? 0))).toBeCloseTo(rowGap, 0);
}

test('a campaign that cannot be read says so, and asking again with the keyboard alone opens it', async ({ page, account }) => {
  await signInWithKeyboard(page, account);
  await openSpaceCreation(page);
  await page.keyboard.type('Les Brumes');
  await page.keyboard.press('Enter');
  const title = page.getByRole('heading', { level: 1, name: 'Les Brumes' });
  await expect(title).toBeVisible();

  let reads = 0;
  await page.route('**/api/v1/spaces/*', (route) => {
    reads++;
    return reads === 1
      ? route.fulfill({ status: 502, contentType: 'text/html', body: '<h1>502 Bad Gateway</h1>' })
      : route.continue();
  });
  await page.reload();

  await expect(page.getByRole('alert')).toContainText("Haversack ne répond pas pour l'instant. Réessayez dans un instant.");
  await expect(title).toBeHidden();
  await expectHiddenTitleToTakeNoRoom(page);
  await expectNoAccessibilityViolations(page);

  await tabTo(page, page.getByRole('button', { name: 'Réessayer' }));
  await page.keyboard.press('Enter');

  await expect(title).toBeVisible();
  expect(reads).toBe(2);
});
