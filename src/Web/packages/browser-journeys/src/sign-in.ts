import { expect, type Page } from '@playwright/test';
import { app } from './apps.ts';
import { tabTo } from './keyboard.ts';
import type { Account } from './account.ts';

export async function signInWithKeyboard(page: Page, account: Account): Promise<void> {
  await page.goto(`${app('App').origin}/sign-in`);
  await tabTo(page, page.getByLabel('Adresse de messagerie'));
  await page.keyboard.type(account.email);
  await tabTo(page, page.getByLabel('Mot de passe'));
  await page.keyboard.type(account.password);
  await page.keyboard.press('Enter');
  await expect(page.getByRole('link', { name: 'Profil' })).toBeVisible();
}
