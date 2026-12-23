import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { openNewCampaign } from '../src/campaign.ts';
import { tabTo } from '../src/keyboard.ts';

test('documents that cannot be read say so, and asking again with the keyboard alone shows the list', async ({ page, account }) => {
  let release = (): void => undefined;
  const released = new Promise<void>((resolve) => (release = resolve));
  let reads = 0;
  await page.route('**/api/v1/spaces/*/folders/*/documents?*', async (route) => {
    reads++;
    if (reads === 1) {
      await route.fulfill({ status: 502, contentType: 'text/html', body: '<h1>502 Bad Gateway</h1>' });
      return;
    }
    await released;
    await route.continue();
  });
  await openNewCampaign(page, account);

  await expect(page.getByRole('alert')).toContainText("Haversack ne répond pas pour l'instant. Réessayez dans un instant.");
  await expectNoAccessibilityViolations(page);

  await tabTo(page, page.getByRole('button', { name: 'Réessayer' }));
  await page.keyboard.press('Enter');

  const folderTitle = page.getByRole('heading', { level: 2, name: 'Personnages' });
  await expect(page.getByText('Chargement des documents…')).toBeVisible();
  await expect(folderTitle).toBeFocused();
  await expectNoAccessibilityViolations(page);
  release();

  await expect(page.getByText('Ce dossier est vide.')).toBeVisible();
  await expect(folderTitle).toBeFocused();
  expect(reads).toBe(2);
});
