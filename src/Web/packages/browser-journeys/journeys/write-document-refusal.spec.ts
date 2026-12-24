import type { Page } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { tabTo } from '../src/keyboard.ts';
import { editorOf, expectSaved, isContentSave, nextSave, openNewDocument, writingState } from '../src/writing.ts';

async function expectRefused(page: Page, message: string): Promise<void> {
  await expect(page.getByText(message)).toBeVisible();
  await expect(writingState(page)).toHaveText('Non enregistré');
}

async function writeAndSave(page: Page, text: string): Promise<void> {
  const saved = nextSave(page);
  await page.keyboard.type(text);
  expect((await saved).status()).toBe(204);
  await expectSaved(page);
}

test('a document over 1 Mio is refused, which the screen says, and the text stays', async ({ page, account }) => {
  await openNewDocument(page, account, 'Le marais');
  // Enough to pass 1 Mio, and short of the largest body the route takes, which would be refused before the document is measured.
  const tooLong = 'lanterne '.repeat(117_000);

  const refused = nextSave(page);
  await page.keyboard.insertText(tooLong);
  const answer = await refused;
  expect(answer.status()).toBe(413);
  expect(await answer.json()).toMatchObject({ code: 'document.tooLarge' });

  await expectRefused(page, "Ce document dépasse 1 Mio : il n'est pas enregistré. Votre texte reste à l'écran.");
  expect((await editorOf(page).textContent())?.length).toBe(tooLong.length);
  await expectNoAccessibilityViolations(page);
});

test('a document saved by another page is not written over: the screen says it changed elsewhere, and the text stays', async ({ context, page, account }) => {
  const { address } = await openNewDocument(page, account, 'Le marais');
  await writeAndSave(page, 'Premier jet.');

  const other = await context.newPage();
  await other.goto(address);
  await expect(other.getByRole('heading', { level: 1, name: 'Le marais' })).toBeFocused();
  await tabTo(other, editorOf(other), 30);
  await other.keyboard.press('ControlOrMeta+End');
  await writeAndSave(other, ' Depuis ailleurs.');

  await page.bringToFront();
  const refused = nextSave(page);
  await page.keyboard.type(' Ma suite.');
  expect((await refused).status()).toBe(412);

  await expectRefused(page, "Ce document a changé ailleurs. Votre saisie n'est pas enregistrée : copiez-la, puis rechargez la page.");
  await expect(editorOf(page)).toHaveText('Premier jet. Ma suite.');
  await expectNoAccessibilityViolations(page);

  await other.reload();
  await expect(editorOf(other)).toHaveText('Premier jet. Depuis ailleurs.');
});

test('a save that fails says so and keeps the text, and « Réessayer » saves it, with the keyboard alone', async ({ page, account }) => {
  await openNewDocument(page, account, 'Le marais');
  await page.route(
    (url) => isContentSave(url.href),
    (route) => route.fulfill({ status: 502, contentType: 'text/html', body: '<h1>502 Bad Gateway</h1>' }),
    { times: 1 },
  );

  await page.keyboard.type('Une lanterne.');
  await expectRefused(page, "Votre saisie n'est pas enregistrée. Elle reste à l'écran — vous pouvez réessayer.");
  await expect(editorOf(page)).toHaveText('Une lanterne.');
  await expectNoAccessibilityViolations(page);

  const saved = nextSave(page);
  await page.keyboard.press('Shift+Tab');
  await page.keyboard.press('Shift+Tab');
  await expect(page.getByRole('button', { name: 'Réessayer' })).toBeFocused();
  await page.keyboard.press('Enter');
  expect((await saved).status()).toBe(204);
  await expect(writingState(page)).toHaveText('Enregistré');
  await expect(page.getByRole('button', { name: 'Réessayer' })).toHaveCount(0);
  await expect(editorOf(page)).toBeFocused();

  await page.reload();
  await expect(editorOf(page)).toHaveText('Une lanterne.');
});
