import type { Locator } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { createDocument } from '../src/documents.ts';
import { tabTo } from '../src/keyboard.ts';
import { boxOf } from '../src/layout.ts';
import { searchBar, searchedText, searchZone } from '../src/search.ts';
import { backToTitle, isRename, nextRename, replaceTitle, savedTitle, titleField, watchTitlesSent } from '../src/title.ts';
import { editorOf, expectSaved, nextSave, openNewDocument } from '../src/writing.ts';

// Its box takes the height of a copy of its text: a copy that fell short would cut lines off.
const isCut = (field: Locator): Promise<boolean> => field.evaluate((element) => element.scrollHeight > element.clientHeight);

const heightOf = async (field: Locator): Promise<number> => (await boxOf(field)).height;

test('a long title goes on to the next lines of its field, which cuts none of it', async ({ page, account }) => {
  const title = 'La Dame de la brume '.repeat(12).trim();
  await openNewDocument(page, account, title);
  const field = titleField(page);
  await expect(field).toHaveValue(title);

  expect(await field.evaluate((element) => element.scrollWidth > element.clientWidth)).toBe(false);
  await expect.poll(() => isCut(field)).toBe(false);
});

test('a game master corrects a title with the keyboard alone, and finds it again after a reload, in the list of its folder and in the search, where the old one is found no more', async ({ page, account }) => {
  const old = `Le gadre ${searchedText}`;
  const corrected = `Le garde ${searchedText}`;
  const { folderAddress } = await openNewDocument(page, account, old);
  await backToTitle(page);
  await expectNoAccessibilityViolations(page);

  await replaceTitle(page, corrected);
  const renamed = nextRename(page);
  await page.keyboard.press('Tab');
  expect((await renamed).status()).toBe(204);
  await expectSaved(page);
  await expect(savedTitle(page, corrected)).toBeVisible();

  await page.reload();
  await expect(editorOf(page)).toBeFocused();
  await expect(savedTitle(page, corrected)).toBeVisible();
  await expect(titleField(page)).toHaveValue(corrected);

  await backToTitle(page);
  await page.keyboard.press('Shift+Tab');
  await expect(page.getByRole('link', { name: 'Retour au dossier' })).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(folderAddress);
  await expect(page.getByRole('link', { name: new RegExp(searchedText) })).toHaveText([corrected]);

  const zone = searchZone(page);
  await tabTo(page, searchBar(page), 30);
  await page.keyboard.type(`garde ${searchedText}`);
  await expect(zone.getByRole('link')).toHaveText([corrected]);
  await page.keyboard.press('ControlOrMeta+a');
  await page.keyboard.type(`gadre ${searchedText}`);
  await expect(zone).toContainText('Aucun titre ne correspond');
});

test('a search on screen is asked for again once the title is corrected, and the focus put on a result stays on it', async ({ page, account }) => {
  const other = `La Dame ${searchedText}`;
  const corrected = `La Brume ${searchedText}`;
  const { folderAddress } = await openNewDocument(page, account, `Le gadre ${searchedText}`);
  const [, spaceId = '', folderId = ''] = /spaces\/([^/]+)\/folders\/([^/?]+)/.exec(folderAddress) ?? [];
  await createDocument(page, account, spaceId, folderId, other);
  const results = searchZone(page).getByRole('link');

  await page.keyboard.press('Shift+Tab');
  await page.keyboard.press('Shift+Tab');
  await expect(searchBar(page)).toBeFocused();
  await page.keyboard.type(searchedText);
  await expect(results).toHaveText([other, `Le gadre ${searchedText}`]);

  // Held until the focus is on a result, which the answer of the search then moves up the list.
  let release = (): void => undefined;
  const held = new Promise<void>((resolve) => (release = resolve));
  await page.route(
    '**/api/v1/spaces/*/documents/*',
    async (route) => {
      await held;
      await route.continue();
    },
    { times: 1 },
  );
  await page.keyboard.press('Shift+Tab');
  await expect(titleField(page)).toBeFocused();
  await replaceTitle(page, corrected);
  const renamed = nextRename(page);
  await tabTo(page, results.nth(1));
  release();
  expect((await renamed).status()).toBe(204);

  await expect(results).toHaveText([corrected, other]);
  await expect(results.first()).toBeFocused();
  await expectNoAccessibilityViolations(page);
});

test('a paste over several lines shows and saves one line, Ctrl+Z brings the old title back, and Enter sends the title and puts the cursor in the text', async ({ context, page, account }) => {
  await context.grantPermissions(['clipboard-read', 'clipboard-write']);
  await openNewDocument(page, account, 'Le marais');
  const editor = editorOf(page);
  const field = titleField(page);
  const sent = await watchTitlesSent(page);
  await backToTitle(page);
  const oneLine = await heightOf(field);

  await page.evaluate(() => navigator.clipboard.writeText('La Dame\nde la brume\n'));
  await page.keyboard.press('ControlOrMeta+a');
  const pasted = nextRename(page);
  await page.keyboard.press('ControlOrMeta+v');
  expect((await pasted).status()).toBe(204);
  expect(sent).toEqual(['La Dame de la brume']);
  expect(await isCut(field)).toBe(false);
  await expectSaved(page);

  const undone = nextRename(page);
  await page.keyboard.press('ControlOrMeta+z');
  await expect(field).toHaveValue('Le marais');
  expect((await undone).status()).toBe(204);
  expect(sent).toEqual(['La Dame de la brume', 'Le marais']);
  await expectSaved(page);
  await expect(savedTitle(page, 'Le marais')).toBeVisible();

  await page.keyboard.press('ControlOrMeta+a');
  await page.keyboard.press('ControlOrMeta+v');
  const renamed = nextRename(page);
  await page.keyboard.press('Enter');
  await expect(editor).toBeFocused();
  await expect(field).toHaveValue('La Dame de la brume');
  await expect.poll(() => heightOf(field)).toBe(oneLine);
  expect((await renamed).status()).toBe(204);
  await expect(savedTitle(page, 'La Dame de la brume')).toBeVisible();

  await backToTitle(page);
  await replaceTitle(page, 'La Dame');
  const again = nextRename(page);
  await page.keyboard.press('Shift+Enter');
  await expect(editor).toBeFocused();
  expect((await again).status()).toBe(204);
  await expect(field).toHaveValue('La Dame');
  await expect(editor.locator(':scope > p')).toHaveText(['']);
});

test('a drop over several lines shows and saves one line, and Ctrl+Z brings the old title back', async ({ page, account }) => {
  await openNewDocument(page, account, 'Le marais');
  const field = titleField(page);
  const sent = await watchTitlesSent(page);
  await backToTitle(page);
  const oneLine = await heightOf(field);
  // Nothing on the screen holds several lines of text to drag: the journey brings its own.
  await page.evaluate(() => {
    const dragged = document.createElement('div');
    dragged.id = 'dragged';
    dragged.draggable = true;
    dragged.textContent = 'to drag';
    dragged.addEventListener('dragstart', (event) => event.dataTransfer?.setData('text/plain', '\nde la\nbrume'));
    document.body.prepend(dragged);
  });
  const { height, width } = await boxOf(field);

  const dropped = nextRename(page);
  await page.locator('#dragged').dragTo(field, { targetPosition: { x: width - 2, y: height / 2 } });
  expect((await dropped).status()).toBe(204);
  expect(sent).toEqual(['Le marais de la brume']);
  expect(await isCut(field)).toBe(false);
  await expectSaved(page);

  const undone = nextRename(page);
  await page.keyboard.press('ControlOrMeta+z');
  await expect(field).toHaveValue('Le marais');
  expect((await undone).status()).toBe(204);
  expect(sent).toEqual(['Le marais de la brume', 'Le marais']);

  await page.locator('#dragged').dragTo(field, { targetPosition: { x: width - 2, y: height / 2 } });
  await page.keyboard.press('Tab');
  await expect(field).toHaveValue('Le marais de la brume');
  await expect.poll(() => heightOf(field)).toBe(oneLine);
});

test('a title corrected in one tab and a text written in another are both kept, without a message', async ({ context, page, account }) => {
  const { address } = await openNewDocument(page, account, 'Le marais');
  const other = await context.newPage();
  await other.goto(address);
  await expect(editorOf(other)).toBeFocused();
  await backToTitle(other);
  await replaceTitle(other, 'La ville');
  const renamed = nextRename(other);
  await other.keyboard.press('Tab');
  expect((await renamed).status()).toBe(204);

  await page.bringToFront();
  const refused = nextSave(page);
  await page.keyboard.type('Des toits.');
  expect((await refused).status()).toBe(412);
  await expectSaved(page);
  await expect(savedTitle(page, 'La ville')).toBeVisible();
  await expect(titleField(page)).toHaveValue('La ville');
  await expect(page.getByText('a changé ailleurs')).toHaveCount(0);

  await other.bringToFront();
  await other.keyboard.press('Shift+Tab');
  await expect(titleField(other)).toBeFocused();
  await replaceTitle(other, 'La ville basse');
  const sent: number[] = [];
  other.on('response', (response) => {
    if (isRename(response.request())) sent.push(response.status());
  });
  await other.keyboard.press('Tab');
  await expect.poll(() => sent).toEqual([412, 204]);
  await expectSaved(other);
  await expect(other.getByText('a changé ailleurs')).toHaveCount(0);

  await other.reload();
  await expect(savedTitle(other, 'La ville basse')).toBeVisible();
  await expect(editorOf(other)).toHaveText('Des toits.');
});
