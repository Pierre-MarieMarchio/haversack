import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { app } from '../src/apps.ts';
import { openNewCampaign } from '../src/campaign.ts';
import { createDocument } from '../src/documents.ts';
import { tabTo } from '../src/keyboard.ts';
import { searchBar, searchedText, searchZone, watchSearches } from '../src/search.ts';
import { editorOf } from '../src/writing.ts';

const { origin } = app('App');
const failure = 'La recherche ne répond pas. Vous pouvez retrouver vos documents par les dossiers.';

test('a search that fails says so, to be asked again or left for the folders, from the campaign then from a document, with the keyboard alone', async ({ page, account }) => {
  const { spaceId } = await openNewCampaign(page, account);
  // In a folder other than the first, which the App would open by itself.
  await tabTo(page, page.getByRole('link', { name: 'Notes', exact: true }), 20);
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { level: 2, name: 'Notes' })).toBeVisible();
  const notesAddress = page.url();
  const documentId = await createDocument(page, account, spaceId, notesAddress.split('/').at(-1) ?? '', 'La Dame Zarkhovine');

  let isFailing = true;
  let release = (): void => undefined;
  const released = new Promise<void>((resolve) => (release = resolve));
  await page.route('**/api/v1/spaces/*/search', async (route) => {
    if (isFailing) {
      await route.fulfill({ status: 502, contentType: 'text/html', body: '<h1>502 Bad Gateway</h1>' });
      return;
    }
    await released;
    await route.continue();
  });
  // A full load, so that the campaign starts again with nothing focused, the bar a few Tabs away.
  await page.reload();
  const watch = await watchSearches(page);
  const bar = searchBar(page);
  const zone = searchZone(page);
  const zoneTitle = zone.getByRole('heading', { level: 2, name: 'Résultats de la recherche' });
  const folders = page.getByRole('heading', { level: 2, name: 'Dossiers' });

  const expectFailure = async (): Promise<void> => {
    await expect(zone.getByText(failure)).toBeVisible();
    await expect(page.getByRole('status').filter({ hasText: failure })).toHaveText(failure);
    await expectNoAccessibilityViolations(page);
  };
  const openFolders = async (): Promise<void> => {
    await tabTo(page, zone.getByRole('button', { name: 'Ouvrir les dossiers' }));
    await page.keyboard.press('Enter');
    await expect(zone).toHaveCount(0);
    await expect(folders).toBeFocused();
    await expectNoAccessibilityViolations(page);
  };

  await tabTo(page, bar);
  await page.keyboard.type(searchedText);
  await expectFailure();

  isFailing = false;
  await tabTo(page, zone.getByRole('button', { name: 'Réessayer' }));
  await page.keyboard.press('Enter');
  await expect(zoneTitle).toBeFocused();
  await expect(zone.getByText('Recherche en cours…')).toBeVisible();
  await expectNoAccessibilityViolations(page);
  release();
  await expect(zone.getByRole('link')).toHaveText(['La Dame Zarkhovine']);
  await expect(zoneTitle).toBeFocused();

  isFailing = true;
  await page.keyboard.press('Escape');
  await expect(bar).toBeFocused();
  await page.keyboard.press('End');
  await page.keyboard.type(' x');
  await expectFailure();
  await openFolders();
  await expect(page).toHaveURL(notesAddress);

  await page.goto(`${origin}/spaces/${spaceId}/documents/${documentId}`);
  await expect(page.getByRole('heading', { level: 1, name: 'La Dame Zarkhovine' })).toBeVisible();
  await expect(editorOf(page)).toBeFocused();
  await tabTo(page, bar);
  await page.keyboard.type(searchedText);
  await expectFailure();
  await openFolders();
  await expect(page).toHaveURL(notesAddress);
  await expect(page.getByRole('heading', { level: 2, name: 'Notes' })).toBeVisible();

  watch.expectTextInNoAddress();
});
