import type { Page } from '@playwright/test';
import { app } from '../src/apps.ts';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { tabTo } from '../src/keyboard.ts';

const { origin } = app('App');
const email = 'someone@localhost';

async function trySigningIn(page: Page, address: string, password: string): Promise<void> {
  await page.goto(`${origin}/sign-in`);
  await tabTo(page, page.getByLabel('Adresse de messagerie'));
  await page.keyboard.type(address);
  await tabTo(page, page.getByLabel('Mot de passe'));
  await page.keyboard.type(password);
  await page.keyboard.press('Enter');
}

async function expectRefusal(page: Page, address: string, message: string): Promise<void> {
  await expect(page.getByRole('alert')).toHaveText(message);
  await expect(page.getByLabel('Adresse de messagerie')).toHaveValue(address);
  await expect(page.getByLabel('Mot de passe')).toHaveValue('');
  await expect(page).toHaveURL(`${origin}/sign-in`);
  await expectNoAccessibilityViolations(page);
}

test('a wrong password is refused without saying why, and keeps the address', async ({ page, account }) => {
  await trySigningIn(page, account.email, `${account.password}-wrong`);

  await expectRefusal(page, account.email, 'Adresse ou mot de passe incorrect.');
});

test('too many attempts are told to wait, and keep the address', async ({ page }) => {
  await page.route('**/api/v1/auth/login', (route) =>
    route.fulfill({
      status: 429,
      headers: { 'Retry-After': '60' },
      contentType: 'application/problem+json',
      body: JSON.stringify({ title: 'Too many requests', status: 429, code: 'rateLimit.exceeded' }),
    }),
  );

  await trySigningIn(page, email, 'whatever');

  await expectRefusal(page, email, "Trop d'essais. Réessayez plus tard.");
});

test('an API that is down is told so, and keeps the address', async ({ page }) => {
  await page.route('**/api/v1/auth/login', (route) =>
    route.fulfill({ status: 502, contentType: 'text/html', body: '<h1>502 Bad Gateway</h1>' }),
  );

  await trySigningIn(page, email, 'whatever');

  await expectRefusal(page, email, "Haversack ne répond pas pour l'instant. Réessayez dans un instant.");
});
