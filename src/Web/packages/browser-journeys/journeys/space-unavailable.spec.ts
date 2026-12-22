import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { tabTo } from '../src/keyboard.ts';
import { openSpaceCreation } from '../src/new-space.ts';
import { signInWithKeyboard } from '../src/sign-in.ts';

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
  await expectNoAccessibilityViolations(page);

  await tabTo(page, page.getByRole('button', { name: 'Réessayer' }));
  await page.keyboard.press('Enter');

  await expect(title).toBeVisible();
  expect(reads).toBe(2);
});
