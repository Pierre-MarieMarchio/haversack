import type { Page, Request } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { openNewCampaign } from '../src/campaign.ts';
import { tabTo } from '../src/keyboard.ts';
import { openDocumentCreation } from '../src/new-document.ts';
import { editorOf } from '../src/writing.ts';

function creationRequests(page: Page): Request[] {
  const sent: Request[] = [];
  page.on('request', (request) => {
    if (request.method() === 'POST' && /\/api\/v1\/spaces\/[^/]+\/documents$/.test(new URL(request.url()).pathname)) {
      sent.push(request);
    }
  });
  return sent;
}

async function sendWithKeyboard(page: Page): Promise<void> {
  await tabTo(page, page.getByRole('button', { name: 'Créer' }));
  await page.keyboard.press('Enter');
}

async function expectRefused(page: Page, message: string): Promise<void> {
  const field = page.getByLabel('Titre', { exact: true });
  await expect(field).toHaveAccessibleDescription(message);
  await expect(page.getByText(message)).toBeVisible();
  await expect(field).toBeFocused();
  await expectNoAccessibilityViolations(page);
}

// Empty, the document that opens takes the cursor in its text.
async function expectOpened(page: Page, title: string): Promise<void> {
  await expect(page.getByRole('heading', { level: 1, name: title })).toBeVisible();
  await expect(editorOf(page)).toBeFocused();
}

test('a document without a title, or with one of 501 characters, is refused under the field, which takes the focus, and nothing is sent', async ({ page, account }) => {
  const sent = creationRequests(page);
  const tooLong = 'a'.repeat(501);
  await openNewCampaign(page, account);
  await openDocumentCreation(page);
  const field = page.getByLabel('Titre', { exact: true });

  await sendWithKeyboard(page);
  await expectRefused(page, 'Donnez un titre à votre document pour continuer.');

  await page.keyboard.type('   ');
  await sendWithKeyboard(page);
  await expectRefused(page, 'Donnez un titre à votre document pour continuer.');
  await expect(field).toHaveValue('   ');

  await page.keyboard.press('ControlOrMeta+a');
  await page.keyboard.insertText(tooLong);
  await sendWithKeyboard(page);
  await expectRefused(page, '500 caractères au plus.');
  await expect(field).toHaveValue(tooLong);
  expect(sent, 'a refused creation was sent').toHaveLength(0);

  await page.keyboard.press('End');
  await page.keyboard.press('Backspace');
  await page.keyboard.press('Enter');
  await expectOpened(page, tooLong.slice(0, 500));
  expect(sent, 'the one request is that of the title once shortened').toHaveLength(1);
});

test('a creation refused for the limit, then one that fails, say so and keep the title, and the next try creates the document under the same key', async ({ page, account }) => {
  const keys: (string | undefined)[] = [];
  await page.route('**/api/v1/spaces/*/documents', (route) => {
    keys.push(route.request().headers()['idempotency-key']);
    if (keys.length === 1) {
      return route.fulfill({ status: 409, json: { code: 'document.limitReached' } });
    }
    return keys.length === 2
      ? route.fulfill({ status: 502, contentType: 'text/html', body: '<h1>502 Bad Gateway</h1>' })
      : route.continue();
  });
  await openNewCampaign(page, account);
  await openDocumentCreation(page);
  const dialog = page.getByRole('dialog', { name: 'Nouveau document' });
  const field = page.getByLabel('Titre', { exact: true });
  await page.keyboard.type('La Dame des brumes');

  for (const message of [
    "Cette campagne a atteint sa limite de 2 000 documents. Ce document n'a pas été créé.",
    "La création n'a pas abouti. Votre titre est conservé — vous pouvez réessayer.",
  ]) {
    await page.keyboard.press('Enter');
    await expect(dialog.getByRole('alert')).toHaveText(message);
    await expect(field).toHaveValue('La Dame des brumes');
    await expect(field).toBeFocused();
    await expectNoAccessibilityViolations(page);
  }

  await page.keyboard.press('Enter');
  await expectOpened(page, 'La Dame des brumes');
  expect(keys).toEqual([expect.any(String), keys[0], keys[0]]);
});
