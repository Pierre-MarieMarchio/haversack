import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { app } from '../src/apps.ts';
import { tabTo } from '../src/keyboard.ts';
import { signInWithKeyboard } from '../src/sign-in.ts';

const { origin } = app('App');

test('signing out from the profile of one tab signs out every tab, and the profile then asks to sign in', async ({ context, page, account }) => {
  await signInWithKeyboard(page, account);
  const other = await context.newPage();
  await other.goto(`${origin}/`);
  await expect(other.getByRole('link', { name: 'Profil' })).toBeVisible();

  await tabTo(page, page.getByRole('link', { name: 'Profil' }));
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { level: 1, name: 'Profil' })).toBeVisible();
  await expectNoAccessibilityViolations(page);
  await tabTo(page, page.getByRole('button', { name: 'Se déconnecter' }));
  await page.keyboard.press('Enter');

  for (const tab of [page, other]) {
    await expect(tab.getByRole('link', { name: 'Se connecter' })).toBeVisible();
    await expect(tab).toHaveURL(`${origin}/`);
    await expect(tab.getByRole('link', { name: 'Profil' })).toHaveCount(0);
    await expect(tab.locator('body')).not.toContainText(account.email);
    expect(await tab.evaluate(() => localStorage.length), 'the browser keeps a trace of the account').toBe(0);
    await expectNoAccessibilityViolations(tab);
  }

  await other.goto(`${origin}/profile`);
  await expect(other.getByRole('heading', { level: 1, name: 'Se connecter' })).toBeVisible();
  await expect(other).toHaveURL(`${origin}/sign-in`);
});
