import type { Page, Request } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { tabTo } from '../src/keyboard.ts';
import { searchBar, searchedText, searchZone } from '../src/search.ts';
import { backToTitle, isRename, nextRename, replaceTitle, savedTitle, titleField } from '../src/title.ts';
import { editorOf, expectSaved, nextSave, openNewDocument } from '../src/writing.ts';

const back = (page: Page) => page.getByRole('link', { name: 'Retour au dossier' });

function watchRenames(page: Page): Request[] {
  const sent: Request[] = [];
  page.on('request', (request) => {
    if (isRename(request)) sent.push(request);
  });
  return sent;
}

test('an empty title then one of 501 characters are refused under the field, the text is still saved, and leaving asks first', async ({ page, account }) => {
  const title = `Le marais ${searchedText}`;
  const tooLong = 'z'.repeat(501);
  const { folderAddress, address } = await openNewDocument(page, account, title);
  const renames = watchRenames(page);
  const missing = page.getByText('Donnez un titre à votre document pour continuer.');
  const over = page.getByText('500 caractères au plus.');

  await backToTitle(page);
  await page.keyboard.press('ControlOrMeta+a');
  await page.keyboard.press('Delete');
  await page.keyboard.press('Tab');
  await expect(missing).toBeVisible();
  await expect(savedTitle(page, title)).toBeVisible();

  await expect(searchBar(page)).toBeFocused();
  await page.keyboard.type(searchedText);
  await expect(searchZone(page).getByRole('link')).toHaveText([title]);
  await expectNoAccessibilityViolations(page);
  await page.keyboard.press('ControlOrMeta+a');
  await page.keyboard.press('Delete');
  await expect(searchZone(page)).toHaveCount(0);

  await page.keyboard.press('Shift+Tab');
  await expect(titleField(page)).toBeFocused();
  await replaceTitle(page, tooLong);
  await expect(over).toBeVisible();
  await expect(missing).toHaveCount(0);
  await expectNoAccessibilityViolations(page);

  await tabTo(page, editorOf(page));
  const saved = nextSave(page);
  await page.keyboard.type('Des roseaux.');
  expect((await saved).status()).toBe(204);
  await expectSaved(page);
  await expect(over).toBeVisible();

  await backToTitle(page);
  await page.keyboard.press('Shift+Tab');
  await expect(back(page)).toBeFocused();
  await page.keyboard.press('Enter');
  const dialog = page.getByRole('dialog', { name: "Votre saisie n'est pas enregistrée." });
  const stay = dialog.getByRole('button', { name: 'Rester' });
  await expect(stay).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(dialog).toBeHidden();
  await expect(page).toHaveURL(address);
  await expect(titleField(page)).toHaveValue(tooLong);

  await expect(back(page)).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(stay).toBeFocused();
  await tabTo(page, dialog.getByRole('button', { name: 'Partir et perdre la saisie' }));
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(folderAddress);

  await tabTo(page, page.getByRole('link', { name: title, exact: true }), 30);
  await page.keyboard.press('Enter');
  await expect(savedTitle(page, title)).toBeVisible();
  await expect(titleField(page)).toHaveValue(title);
  await expect(editorOf(page)).toHaveText('Des roseaux.');
  expect(renames).toEqual([]);
});

test('the same title corrected in two tabs keeps the first, and the second says so, keeps what was typed and still saves its text', async ({ context, page, account }) => {
  const { address } = await openNewDocument(page, account, 'Le marais');
  const other = await context.newPage();
  await other.goto(address);
  await expect(editorOf(other)).toBeFocused();
  await backToTitle(other);
  await replaceTitle(other, 'La ville');
  const first = nextRename(other);
  await other.keyboard.press('Tab');
  expect((await first).status()).toBe(204);

  await page.bringToFront();
  const renames = watchRenames(page);
  const said = page.getByText("Ce titre a changé ailleurs. Le vôtre n'est pas enregistré : copiez-le, puis rechargez la page.");
  await backToTitle(page);
  await replaceTitle(page, 'Le port');
  const second = nextRename(page);
  await page.keyboard.press('Tab');
  expect((await second).status()).toBe(412);
  await expect(said).toBeVisible();
  await expect(titleField(page)).toHaveValue('Le port');
  await expect(savedTitle(page, 'La ville')).toBeVisible();
  await expectNoAccessibilityViolations(page);

  await tabTo(page, editorOf(page));
  const saved = nextSave(page);
  await page.keyboard.type('Des quais.');
  expect((await saved).status()).toBe(204);
  await expectSaved(page);
  await expect(said).toBeVisible();
  await expect(titleField(page)).toHaveValue('Le port');
  expect(renames).toHaveLength(1);

  await other.reload();
  await expect(savedTitle(other, 'La ville')).toBeVisible();
  await expect(editorOf(other)).toHaveText('Des quais.');
});
