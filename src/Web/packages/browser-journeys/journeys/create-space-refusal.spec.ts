import type { Locator, Page, Request } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { app } from '../src/apps.ts';
import { tabTo } from '../src/keyboard.ts';
import { openSpaceCreation } from '../src/new-space.ts';
import { signInWithKeyboard } from '../src/sign-in.ts';

const { origin } = app('App');

function creationRequests(page: Page): Request[] {
  const sent: Request[] = [];
  page.on('request', (request) => {
    if (request.method() === 'POST' && new URL(request.url()).pathname === '/api/v1/spaces') {
      sent.push(request);
    }
  });
  return sent;
}

async function sendWithKeyboard(page: Page): Promise<void> {
  await tabTo(page, page.getByRole('button', { name: 'Créer la campagne' }));
  await page.keyboard.press('Enter');
}

async function expectRefused(page: Page, firstRefused: Locator, message: string): Promise<void> {
  await expect(firstRefused).toHaveAccessibleDescription(message);
  await expect(page.getByText(message)).toBeVisible();
  await expect(firstRefused).toBeFocused();
  await expect(page).toHaveURL(`${origin}/spaces/new`);
  await expectNoAccessibilityViolations(page);
}

test('a campaign without a name is refused under the field, which takes the focus, and nothing is sent', async ({ page, account }) => {
  const sent = creationRequests(page);
  await signInWithKeyboard(page, account);
  await openSpaceCreation(page);

  await sendWithKeyboard(page);

  await expectRefused(page, page.getByLabel('Nom de la campagne'), 'Donnez un nom à votre campagne pour continuer.');
  expect(sent, 'a refused creation was sent').toHaveLength(0);

  await page.keyboard.type('Les Brumes');
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { level: 1, name: 'Les Brumes' })).toBeVisible();
  expect(sent, 'the one request is that of the name once given').toHaveLength(1);
});

test('a name of 101 characters is refused under the field, stays whole, and nothing is sent', async ({ page, account }) => {
  const sent = creationRequests(page);
  const tooLong = 'Brume '.repeat(17).slice(0, 101);
  await signInWithKeyboard(page, account);
  await openSpaceCreation(page);

  await page.keyboard.type(tooLong);
  await sendWithKeyboard(page);

  await expectRefused(page, page.getByLabel('Nom de la campagne'), '100 caractères au plus.');
  await expect(page.getByLabel('Nom de la campagne')).toHaveValue(tooLong);
  expect(sent, 'a refused creation was sent').toHaveLength(0);

  await page.keyboard.press('End');
  await page.keyboard.press('Backspace');
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { level: 1, name: tooLong.slice(0, 100) })).toBeVisible();
  expect(sent, 'the one request is that of the name once shortened').toHaveLength(1);
});

test('a description and a game system that are too long are refused under their fields, the first taking the focus, and nothing is sent', async ({ page, account }) => {
  const sent = creationRequests(page);
  await signInWithKeyboard(page, account);
  await openSpaceCreation(page);
  const description = page.getByLabel('Description (facultatif)');
  const gameSystem = page.getByLabel('Système de jeu (facultatif)');

  await page.keyboard.type('Les Brumes');
  await tabTo(page, description);
  await page.keyboard.insertText('a'.repeat(1001));
  await tabTo(page, gameSystem);
  await page.keyboard.insertText('a'.repeat(101));
  await sendWithKeyboard(page);

  await expect(gameSystem).toHaveAccessibleDescription('100 caractères au plus.');
  await expect(page.getByText('100 caractères au plus.')).toBeVisible();
  await expectRefused(page, description, '1 000 caractères au plus.');
  expect(sent, 'a refused creation was sent').toHaveLength(0);

  await page.keyboard.press('ControlOrMeta+a');
  await page.keyboard.insertText('Une enquête dans le brouillard.');
  await tabTo(page, gameSystem);
  await page.keyboard.press('ControlOrMeta+a');
  await page.keyboard.insertText('Brindlewood');
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { level: 1, name: 'Les Brumes' })).toBeVisible();
  expect(sent, 'the one request is that of the texts once shortened').toHaveLength(1);
});

test('a creation that fails says so and keeps the input, and the next try creates the campaign under the same key', async ({ page, account }) => {
  const keys: (string | undefined)[] = [];
  await page.route('**/api/v1/spaces', (route) => {
    keys.push(route.request().headers()['idempotency-key']);
    return keys.length === 1
      ? route.fulfill({ status: 502, contentType: 'text/html', body: '<h1>502 Bad Gateway</h1>' })
      : route.continue();
  });
  await signInWithKeyboard(page, account);
  await openSpaceCreation(page);
  const name = page.getByLabel('Nom de la campagne');
  const description = page.getByLabel('Description (facultatif)');

  await page.keyboard.type('Les Brumes');
  await tabTo(page, description);
  await page.keyboard.type('Une enquête dans le brouillard.');
  await sendWithKeyboard(page);

  await expect(page.getByRole('alert')).toHaveText(
    "La création n'a pas abouti. Vos informations sont conservées — vous pouvez réessayer.",
  );
  await expect(name).toHaveValue('Les Brumes');
  await expect(description).toHaveValue('Une enquête dans le brouillard.');
  await expect(page).toHaveURL(`${origin}/spaces/new`);
  await expectNoAccessibilityViolations(page);

  await expect(page.getByRole('button', { name: 'Créer la campagne' })).toBeFocused();
  await page.keyboard.press('Enter');

  await expect(page.getByRole('heading', { level: 1, name: 'Les Brumes' })).toBeVisible();
  expect(keys).toEqual([expect.any(String), keys[0]]);
});
