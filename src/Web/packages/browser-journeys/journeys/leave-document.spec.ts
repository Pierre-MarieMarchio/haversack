import type { Page } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { tabTo } from '../src/keyboard.ts';
import { openDocumentCreation } from '../src/new-document.ts';
import { editorOf, expectSaved, isContentSave, nextSave, openNewDocument } from '../src/writing.ts';

const back = (page: Page) => page.getByRole('link', { name: 'Retour au dossier' });

// The field of the title, the search then the bar stand between the link and the text.
async function leaveByLink(page: Page): Promise<void> {
  await page.keyboard.press('Shift+Tab');
  await page.keyboard.press('Shift+Tab');
  await page.keyboard.press('Shift+Tab');
  await page.keyboard.press('Shift+Tab');
  await expect(back(page)).toBeFocused();
  await page.keyboard.press('Enter');
}

async function openFromList(page: Page, title: string): Promise<void> {
  await tabTo(page, page.getByRole('link', { name: title, exact: true }), 30);
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { level: 1, name: title })).toBeVisible();
}

test('what is written is saved when the document is left before the delay, by « Retour » and then for another document, and the list is up to date', async ({ page, account }) => {
  const { folderAddress } = await openNewDocument(page, account, 'Le marais');
  await leaveByLink(page);
  await expect(page).toHaveURL(folderAddress);
  await openDocumentCreation(page);
  await page.keyboard.type('La ville');
  await page.keyboard.press('Enter');
  await expect(editorOf(page)).toBeFocused();
  await leaveByLink(page);

  const listed = page.getByRole('link', { name: /^(Le marais|La ville)$/ });
  await expect(listed).toHaveText(['La ville', 'Le marais']);

  await openFromList(page, 'Le marais');
  await expect(editorOf(page)).toBeFocused();
  await page.keyboard.type('Écrit avant de partir.');
  await leaveByLink(page);
  await expect(page).toHaveURL(folderAddress);
  await expect(listed).toHaveText(['Le marais', 'La ville']);

  await openFromList(page, 'Le marais');
  await expect(editorOf(page)).toHaveText('Écrit avant de partir.');
  await tabTo(page, back(page), 30);
  await page.keyboard.press('Enter');
  await openFromList(page, 'La ville');
  await expect(editorOf(page)).toBeFocused();
  await page.keyboard.type('Des toits.');

  // No link leads from a document to another yet: the browser's own list of pages does.
  await page.evaluate(() => {
    history.go(-2);
  });
  await expect(page.getByRole('heading', { level: 1, name: 'Le marais' })).toBeVisible();
  await expect(editorOf(page)).toHaveText('Écrit avant de partir.');

  await page.evaluate(() => {
    history.go(2);
  });
  await expect(page.getByRole('heading', { level: 1, name: 'La ville' })).toBeVisible();
  await expect(editorOf(page)).toHaveText('Des toits.');
});

test('a text that cannot be sent asks before the document is left: « Rester » keeps it, « Partir et perdre la saisie » leaves without it', async ({ page, account }) => {
  const { folderAddress, address } = await openNewDocument(page, account, 'Le marais');
  const saved = nextSave(page);
  await page.keyboard.type('Gardé.');
  await saved;
  await expectSaved(page);

  await page.route(
    (url) => isContentSave(url.href),
    (route) => route.abort(),
  );
  await page.keyboard.type(' Perdu.');
  await leaveByLink(page);
  const dialog = page.getByRole('dialog', { name: "Votre saisie n'est pas enregistrée." });
  const stay = dialog.getByRole('button', { name: 'Rester' });
  await expect(stay).toBeFocused();
  await expectNoAccessibilityViolations(page);

  await page.keyboard.press('Enter');
  await expect(dialog).toBeHidden();
  await expect(page).toHaveURL(address);
  await expect(editorOf(page)).toHaveText('Gardé. Perdu.');

  await expect(back(page)).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(stay).toBeFocused();
  await tabTo(page, dialog.getByRole('button', { name: 'Partir et perdre la saisie' }));
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(folderAddress);

  await openFromList(page, 'Le marais');
  await expect(editorOf(page)).toHaveText('Gardé.');
});

test('« Partir et perdre la saisie » cuts the send still on its way, and the document takes what is written when it is opened again', async ({ page, account }) => {
  await page.clock.install();
  const { folderAddress } = await openNewDocument(page, account, 'Le marais');
  const saved = nextSave(page);
  await page.keyboard.type('Gardé.');
  await saved;
  await expectSaved(page);

  // Held in the browser: the request is never answered, and never reaches the server.
  await page.route(
    (url) => isContentSave(url.href),
    () => undefined,
    { times: 1 },
  );
  await page.keyboard.type(' Perdu.');
  const held = page.waitForRequest((request) => request.method() === 'PUT' && isContentSave(request.url()));
  await leaveByLink(page);
  const request = await held;

  const dialog = page.getByRole('dialog', { name: "Votre saisie n'est pas enregistrée." });
  await expect(dialog).toBeHidden();
  await page.clock.fastForward('00:30');
  await expect(dialog).toBeVisible();

  const cut = page.waitForEvent('requestfailed', (failed) => failed === request);
  await tabTo(page, dialog.getByRole('button', { name: 'Partir et perdre la saisie' }));
  await page.keyboard.press('Enter');
  await cut;
  await expect(page).toHaveURL(folderAddress);

  await openFromList(page, 'Le marais');
  await expect(editorOf(page)).toHaveText('Gardé.');
  await tabTo(page, editorOf(page), 30);
  await page.keyboard.press('End');
  const next = nextSave(page);
  await page.keyboard.type(' Repris.');
  expect((await next).status()).toBe(204);
  await expectSaved(page);
  await expect(page.getByText('Ce document a changé ailleurs.')).toHaveCount(0);
});
