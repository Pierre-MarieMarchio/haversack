import type { Locator, Page } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test, type Account } from '../src/account.ts';
import { app } from '../src/apps.ts';
import { openNewCampaign } from '../src/campaign.ts';
import { createDocument } from '../src/documents.ts';
import { tabTo } from '../src/keyboard.ts';
import { boxOf } from '../src/layout.ts';
import { closeWithEscape } from '../src/new-document.ts';
import { searchBar, searchedText, searchZone, watchSearches } from '../src/search.ts';
import { editorOf } from '../src/writing.ts';

const { origin } = app('App');

async function openCampaign(page: Page, account: Account) {
  const campaign = await openNewCampaign(page, account);
  return { ...campaign, folderId: campaign.folderAddress.split('/').at(-1) ?? '' };
}

/** Holds the first requests of that address until the test lets them through, one at a time and in order. */
async function hold(page: Page, address: string, times: number): Promise<() => Promise<void>> {
  const held: (() => void)[] = [];
  await page.route(
    address,
    async (route) => {
      await new Promise<void>((resolve) => held.push(resolve));
      await route.continue();
    },
    { times },
  );

  return async () => {
    await expect.poll(() => held.length).toBeGreaterThan(0);
    held.shift()?.();
  };
}

async function expectNoSidewaysScroll(page: Page): Promise<void> {
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(320);
}

test('the results follow the typing, and choosing one opens its document, from the campaign then from a document, with the keyboard alone', async ({ page, account }) => {
  const { spaceId, folderId } = await openCampaign(page, account);
  const lady = await createDocument(page, account, spaceId, folderId, 'La Dame Zarkhovine');
  const tower = await createDocument(page, account, spaceId, folderId, 'La Tour Zarkhovine');
  const release = await hold(page, '**/api/v1/spaces/*/search', 1);
  const watch = await watchSearches(page);
  const bar = searchBar(page);
  const zone = searchZone(page);
  const results = zone.getByRole('link');
  const count = page.getByRole('status').filter({ hasText: /résultat/ });
  await expectNoAccessibilityViolations(page);

  await tabTo(page, bar);
  await page.keyboard.type(searchedText);
  await expect(zone.getByText('Recherche en cours…')).toBeVisible();
  await expectNoAccessibilityViolations(page);
  await release();

  await expect(results).toHaveText(['La Dame Zarkhovine', 'La Tour Zarkhovine']);
  await expect(count).toHaveText('2 résultats');
  await expect(bar).toBeFocused();
  await expectNoAccessibilityViolations(page);

  await page.keyboard.press('Home');
  await page.keyboard.type('dame ');
  await expect(results).toHaveText(['La Dame Zarkhovine']);
  await expect(count).toHaveText('1 résultat');

  await page.keyboard.press('Escape');
  await expect(zone).toHaveCount(0);
  await expect(bar).toBeFocused();
  await expect(bar).toHaveValue(`dame ${searchedText}`);
  await page.keyboard.press('Enter');
  await expect(results).toHaveCount(1);

  await tabTo(page, results);
  await page.keyboard.press('Enter');
  const ladyTitle = page.getByRole('heading', { level: 1, name: 'La Dame Zarkhovine' });
  await expect(page).toHaveURL(`${origin}/spaces/${spaceId}/documents/${lady}`);
  await expect(ladyTitle).toBeVisible();
  await expect(editorOf(page)).toBeFocused();
  await expect(zone).toHaveCount(0);

  await tabTo(page, bar);
  await expectNoAccessibilityViolations(page);
  await page.keyboard.type(searchedText);
  await expect(results).toHaveCount(2);
  await expectNoAccessibilityViolations(page);

  await tabTo(page, results.first());
  await page.keyboard.press('Enter');
  await expect(zone).toHaveCount(0);
  await expect(ladyTitle).toBeFocused();
  await expect(page).toHaveURL(`${origin}/spaces/${spaceId}/documents/${lady}`);

  await tabTo(page, bar);
  await page.keyboard.press('Enter');
  await tabTo(page, results.nth(1));
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(`${origin}/spaces/${spaceId}/documents/${tower}`);
  await expect(page.getByRole('heading', { level: 1, name: 'La Tour Zarkhovine' })).toBeVisible();
  await expect(editorOf(page)).toBeFocused();
  await expect(zone).toHaveCount(0);

  watch.expectTextInNoAddress();
});

test('beyond 20 documents, the first 20 by title are shown with their number, also on a window 320 px wide', async ({ page, account }) => {
  const titles = Array.from({ length: 21 }, (_, index) => `Garde Zarkhovine ${String(index + 1).padStart(2, '0')}`);
  const { spaceId, folderId } = await openCampaign(page, account);
  // From the last one, so that the order shown cannot be that of the creations.
  for (const title of [...titles].reverse()) {
    await createDocument(page, account, spaceId, folderId, title);
  }
  const watch = await watchSearches(page);
  const bar = searchBar(page);
  const zone = searchZone(page);
  const results = zone.getByRole('link');
  const counted = '21 résultats, les 20 premiers sont affichés. Précisez votre recherche.';

  await tabTo(page, bar);
  await page.keyboard.type(searchedText);
  await expect(results).toHaveText(titles.slice(0, 20));
  await expect(zone.getByText(counted)).toBeVisible();
  await expect(page.getByRole('status').filter({ hasText: /résultat/ })).toHaveText(counted);
  await expectNoAccessibilityViolations(page);

  await page.setViewportSize({ width: 320, height: 640 });
  const folders = page.getByRole('heading', { level: 2, name: 'Dossiers' });
  await expectNoSidewaysScroll(page);
  expect((await boxOf(zone)).y).toBeGreaterThan((await boxOf(bar)).y);
  expect((await boxOf(folders)).y).toBeGreaterThan((await boxOf(results.last())).y);
  await expectNoAccessibilityViolations(page);

  await tabTo(page, results.first());
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { level: 1, name: titles[0] ?? '' })).toBeVisible();
  await expect(editorOf(page)).toBeFocused();
  await tabTo(page, bar);
  await page.keyboard.type(searchedText);
  await expect(results).toHaveCount(20);
  const content = editorOf(page);
  await expectNoSidewaysScroll(page);
  expect((await boxOf(content)).y).toBeGreaterThan((await boxOf(results.last())).y);
  await expectNoAccessibilityViolations(page);

  watch.expectTextInNoAddress();
});

test('a title nothing matches is said so, and creates the document of that title, from the campaign then from a document, with the keyboard alone', async ({ page, account }) => {
  const tooLong = 'z'.repeat(101);
  const { spaceId } = await openCampaign(page, account);
  const watch = await watchSearches(page);
  const bar = searchBar(page);
  const zone = searchZone(page);
  const dialog = page.getByRole('dialog', { name: 'Nouveau document' });
  const field = dialog.getByLabel('Titre', { exact: true });

  await tabTo(page, bar);
  await page.keyboard.insertText(tooLong);
  await page.keyboard.press('Enter');
  await expect(bar).toHaveAccessibleDescription('100 caractères au plus.');
  await expect(zone).toHaveCount(0);
  await expectNoAccessibilityViolations(page);
  await page.keyboard.press('ControlOrMeta+a');

  const createFromTheSearch = async (title: string): Promise<void> => {
    await page.keyboard.type(title);
    await expect(zone).toContainText('Aucun titre ne correspond');
    await expect(zone).toContainText(`Modifiez votre saisie, ou créez un document « ${title} ».`);
    await expectNoAccessibilityViolations(page);

    await tabTo(page, zone.getByRole('button', { name: `Créer « ${title} »` }));
    await page.keyboard.press('Enter');
    await expect(dialog).toContainText('Dans le dossier Personnages.');
    await expect(field).toBeFocused();
    await expect(field).toHaveValue(title);
    await expectNoAccessibilityViolations(page);

    await page.keyboard.press('Enter');
    await expect(page.getByRole('heading', { level: 1, name: title })).toBeVisible();
    await expect(editorOf(page)).toBeFocused();
    await expect(page).toHaveURL(new RegExp(`^${origin}/spaces/${spaceId}/documents/[0-9a-f-]+$`));
    await expect(zone).toHaveCount(0);
  };

  await createFromTheSearch(searchedText);
  await tabTo(page, bar);
  await createFromTheSearch(`${searchedText} le gardien`);

  expect(watch.sent.filter((body) => body.includes(tooLong))).toEqual([]);
  watch.expectTextInNoAddress();
});

test('a document whose window closes while it is sent leaves the screen as it is, which asks for its search again and keeps the focus, from the campaign then from a document', async ({ page, account }) => {
  const { spaceId, folderAddress } = await openCampaign(page, account);
  const release = await hold(page, '**/api/v1/spaces/*/documents', 2);
  const watch = await watchSearches(page);
  const bar = searchBar(page);
  const zone = searchZone(page);
  const zoneTitle = zone.getByRole('heading', { level: 2, name: 'Résultats de la recherche' });
  const results = zone.getByRole('link');

  const closeWhileSending = async (title: string): Promise<void> => {
    await page.keyboard.type(title);
    const create = zone.getByRole('button', { name: `Créer « ${title} »` });
    await expect(create).toBeVisible();
    await tabTo(page, create);
    await page.keyboard.press('Enter');
    await expect(page.getByRole('dialog', { name: 'Nouveau document' }).getByLabel('Titre', { exact: true })).toBeFocused();
    await page.keyboard.press('Enter');
    await closeWithEscape(page);
    await expect(create).toBeFocused();
    await release();

    await expect(results).toHaveText([title]);
    await expect(zoneTitle).toBeFocused();
    await expectNoAccessibilityViolations(page);
  };

  await tabTo(page, bar);
  await closeWhileSending(`${searchedText} le veilleur`);
  await expect(page).toHaveURL(folderAddress);

  await tabTo(page, results);
  await page.keyboard.press('Enter');
  const title = page.getByRole('heading', { level: 1, name: `${searchedText} le veilleur` });
  await expect(title).toBeVisible();
  await expect(editorOf(page)).toBeFocused();
  const address = page.url();
  expect(address).toContain(`${origin}/spaces/${spaceId}/documents/`);

  await tabTo(page, bar);
  await closeWhileSending(`${searchedText} le passeur`);
  await expect(page).toHaveURL(address);
  await expect(title).toBeVisible();

  watch.expectTextInNoAddress();
});

test('opening the zone moves neither the bar, nor the title, nor the header of the page, from the campaign then from a document, on a window 1280 then 900 px wide', async ({ page, account }) => {
  const { spaceId, folderId } = await openCampaign(page, account);
  await createDocument(page, account, spaceId, folderId, 'La Dame Zarkhovine');
  const bar = searchBar(page);
  const zone = searchZone(page);
  const results = zone.getByRole('link');

  /** The content narrows for the zone on a window without room for both, and only there. */
  const expectNothingMoved = async (content: Locator): Promise<void> => {
    await tabTo(page, bar);
    await page.keyboard.type(searchedText);
    await expect(results).toHaveCount(1);
    await page.keyboard.press('Escape');

    for (const width of [1280, 900]) {
      await page.setViewportSize({ width, height: 800 });
      const stays = [bar, page.getByRole('heading', { level: 1 }), page.getByRole('link', { name: 'Profil' })];
      if (width === 1280) stays.push(content);
      const boxes = (): Promise<unknown[]> => Promise.all(stays.map(boxOf));
      await expect(zone).toHaveCount(0);
      const closed = await boxes();
      if (width === 1280) {
        const { width: contentWidth } = await boxOf(content);
        for (const above of [page.getByRole('search'), page.getByRole('heading', { level: 1 })]) {
          expect((await boxOf(above)).width).toBe(contentWidth);
        }
      }

      await page.keyboard.press('Enter');
      await expect(results).toHaveCount(1);
      expect(await boxes(), `${String(width)} px wide`).toEqual(closed);
      expect((await boxOf(zone)).x).toBeGreaterThan((await boxOf(content)).x + (await boxOf(content)).width);
      await page.keyboard.press('Escape');
    }
  };

  await expectNothingMoved(page.getByRole('heading', { level: 2, name: 'Dossiers' }));

  await page.keyboard.press('Enter');
  await tabTo(page, results);
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { level: 1, name: 'La Dame Zarkhovine' })).toBeVisible();
  await expect(editorOf(page)).toBeFocused();
  await expectNothingMoved(editorOf(page));
});
