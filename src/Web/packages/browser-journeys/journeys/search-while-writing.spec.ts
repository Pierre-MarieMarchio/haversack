import type { Page, Request } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test, type Account } from '../src/account.ts';
import { createDocument } from '../src/documents.ts';
import { tabTo } from '../src/keyboard.ts';
import { boxOf } from '../src/layout.ts';
import { searchBar, searchedText, searchZone } from '../src/search.ts';
import { barOf, editorOf, expectSaved, isContentSave, nextSave, openNewDocument, writingState } from '../src/writing.ts';

const other = 'La Dame Zarkhovine';

async function openBesideAnother(page: Page, account: Account) {
  const opened = await openNewDocument(page, account, 'Le marais');
  const [, spaceId = '', folderId = ''] = /spaces\/([^/]+)\/folders\/([^/?]+)/.exec(opened.folderAddress) ?? [];
  const otherId = await createDocument(page, account, spaceId, folderId, other);

  return { ...opened, otherAddress: opened.address.replace(/[^/]+$/, otherId) };
}

// From the text, the bar of the formatting stands between it and the search.
async function searchFromTheText(page: Page, text: string): Promise<void> {
  await page.keyboard.press('Shift+Tab');
  await page.keyboard.press('Shift+Tab');
  await expect(searchBar(page)).toBeFocused();
  await page.keyboard.type(text);
  await page.keyboard.press('Enter');
}

async function choose(page: Page, name: string): Promise<void> {
  await tabTo(page, searchZone(page).getByRole('link', { name, exact: true }));
  await page.keyboard.press('Enter');
}

const leaveWindow = (page: Page) => page.getByRole('dialog', { name: "Votre saisie n'est pas enregistrée." });

async function stay(page: Page): Promise<void> {
  await expect(leaveWindow(page).getByRole('button', { name: 'Rester' })).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(leaveWindow(page)).toBeHidden();
}

async function leaveWithoutSaving(page: Page): Promise<void> {
  // The window opens once the send has answered: a Tab before that would walk the screen.
  await expect(leaveWindow(page).getByRole('button', { name: 'Rester' })).toBeFocused();
  await tabTo(page, leaveWindow(page).getByRole('button', { name: 'Partir et perdre la saisie' }));
  await page.keyboard.press('Enter');
}

test('what is written is saved when a result of the search is opened before the delay, and is found again coming back', async ({ page, account }) => {
  const { address, otherAddress } = await openBesideAnother(page, account);
  const saves: Request[] = [];
  page.on('request', (request) => {
    if (request.method() === 'PUT' && isContentSave(request.url())) saves.push(request);
  });
  await page.keyboard.type('Écrit avant de chercher.');
  await searchFromTheText(page, searchedText);
  await tabTo(page, searchZone(page).getByRole('link', { name: other, exact: true }));
  // Sent before the choice, the delay would be what saved.
  expect(saves).toEqual([]);

  const saved = nextSave(page);
  await page.keyboard.press('Enter');
  expect((await saved).status()).toBe(204);
  await expect(page).toHaveURL(otherAddress);
  await expect(editorOf(page)).toBeFocused();
  await expect(editorOf(page)).toHaveText('');
  expect(saves.map((request) => new URL(request.url()).pathname.split('/').at(-2))).toEqual([address.split('/').at(-1)]);

  await page.goBack();
  await expect(page).toHaveURL(address);
  await expect(editorOf(page)).toHaveText('Écrit avant de chercher.');
});

test('a text that cannot be sent asks before the search takes it away: « Rester » keeps it and leaves the focus on the screen', async ({ page, account }) => {
  const { address, folderAddress, otherAddress } = await openBesideAnother(page, account);
  const title = page.getByRole('heading', { level: 1, name: 'Le marais' });
  const zone = searchZone(page);
  const created: string[] = [];
  page.on('request', (request) => {
    if (request.method() === 'POST' && new URL(request.url()).pathname.endsWith('/documents')) created.push(request.url());
  });
  await page.route(
    (url) => isContentSave(url.href),
    (route) => route.abort(),
  );
  await page.keyboard.type('Perdu.');

  await searchFromTheText(page, searchedText);
  await choose(page, other);
  await stay(page);
  await expect(title).toBeFocused();
  await expect(page).toHaveURL(address);
  await expect(editorOf(page)).toHaveText('Perdu.');

  await page.route('**/api/v1/spaces/*/search', (route) => route.abort(), { times: 1 });
  await tabTo(page, searchBar(page));
  await page.keyboard.press('End');
  await page.keyboard.type(' x');
  await tabTo(page, zone.getByRole('button', { name: 'Ouvrir les dossiers' }));
  await page.keyboard.press('Enter');
  await stay(page);
  await expect(title).toBeFocused();
  await expect(page).toHaveURL(address);

  await tabTo(page, searchBar(page));
  await page.keyboard.press('ControlOrMeta+a');
  const wanted = `${searchedText} le passeur`;
  await page.keyboard.type(wanted);
  const create = zone.getByRole('button', { name: `Créer « ${wanted} »` });
  const newTitle = page.getByRole('dialog', { name: 'Nouveau document' }).getByLabel('Titre', { exact: true });
  await tabTo(page, create);
  await page.keyboard.press('Enter');
  await stay(page);
  await expect(newTitle).toBeHidden();
  await expect(create).toBeFocused();
  expect(created).toEqual([]);

  await page.keyboard.press('Enter');
  await leaveWithoutSaving(page);
  await expect(newTitle).toBeFocused();
  await expectNoAccessibilityViolations(page);
  await page.keyboard.press('Escape');
  await expect(newTitle).toBeHidden();
  await expect(create).toBeFocused();
  await expect(editorOf(page)).toHaveText('Perdu.');
  expect(created).toEqual([]);

  await page.keyboard.press('Enter');
  await leaveWithoutSaving(page);
  await expect(newTitle).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { level: 1, name: wanted })).toBeVisible();
  await expect(leaveWindow(page)).toBeHidden();
  expect(created).toHaveLength(1);
  expect(page.url()).not.toBe(address);
  expect(page.url()).not.toBe(otherAddress);
  expect(page.url()).not.toBe(folderAddress);
});

test('« Ouvrir les dossiers » saves first, then shows the folder of the document with the focus on « Dossiers », and Back comes back to the text', async ({ page, account }) => {
  const { address, folderAddress } = await openBesideAnother(page, account);
  await page.route('**/api/v1/spaces/*/search', (route) => route.abort());
  await page.keyboard.type('Avant les dossiers.');
  await searchFromTheText(page, searchedText);

  const saved = nextSave(page);
  await tabTo(page, searchZone(page).getByRole('button', { name: 'Ouvrir les dossiers' }));
  await page.keyboard.press('Enter');
  expect((await saved).status()).toBe(204);
  await expect(page).toHaveURL(folderAddress);
  await expect(page.getByRole('heading', { level: 2, name: 'Dossiers' })).toBeFocused();

  await page.goBack();
  await expect(page).toHaveURL(address);
  await expect(editorOf(page)).toHaveText('Avant les dossiers.');
});

test('on a long document with the results open, the state and the bar stay in view, and neither covers the results, on a window 1280 then 700 px wide', async ({ page, account }) => {
  await openBesideAnother(page, account);
  const editor = editorOf(page);
  for (let line = 1; line <= 60; line++) {
    await page.keyboard.insertText(`Ligne ${String(line)}`);
    await page.keyboard.press('Enter');
  }
  await expectSaved(page);
  const zone = searchZone(page);
  const heading = page.getByRole('heading', { level: 1 });

  const overlaps = async (): Promise<boolean> => {
    const results = await boxOf(zone);
    const boxes = await Promise.all([boxOf(writingState(page)), boxOf(barOf(page))]);
    return boxes.some(
      (box) =>
        box.x < results.x + results.width &&
        results.x < box.x + box.width &&
        box.y < results.y + results.height &&
        results.y < box.y + box.height,
    );
  };

  await searchBar(page).press('ControlOrMeta+a');
  await page.keyboard.type(searchedText);
  await expect(zone.getByRole('link')).toHaveCount(1);

  for (const width of [1280, 700]) {
    await page.setViewportSize({ width, height: 600 });
    await editor.press('ControlOrMeta+Home');
    expect(await overlaps(), `at the top, ${String(width)} px wide`).toBe(false);
    await editor.press('ControlOrMeta+End');
    await expect(editor.getByText('Ligne 1', { exact: true })).not.toBeInViewport();
    await expect(writingState(page)).toBeInViewport({ ratio: 1 });
    await expect(barOf(page)).toBeInViewport({ ratio: 1 });
    expect(await overlaps(), `at the bottom, ${String(width)} px wide`).toBe(false);
    expect((await boxOf(barOf(page))).width).toBeLessThanOrEqual((await boxOf(heading)).width);
  }
});
