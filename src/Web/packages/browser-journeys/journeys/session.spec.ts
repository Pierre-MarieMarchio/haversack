import { expect, test } from '../src/account.ts';
import { app } from '../src/apps.ts';
import { signInWithKeyboard } from '../src/sign-in.ts';

const { origin } = app('App');

test('two tabs reloaded at the same time stay signed in', async ({ context, page, account }) => {
  await signInWithKeyboard(page, account);
  const other = await context.newPage();
  await other.goto(`${origin}/`);
  await expect(other.getByRole('link', { name: 'Profil' })).toBeVisible();

  for (let round = 0; round < 3; round++) {
    await Promise.all([page.reload(), other.reload()]);

    for (const tab of [page, other]) {
      await expect(tab.getByRole('link', { name: 'Profil' }), `a tab was signed out on reload ${String(round + 1)}`).toBeVisible();
    }
  }
});

test('a browser that never signed in opens the welcome page without a call to the API', async ({ page }) => {
  const calls: string[] = [];
  page.on('request', (request) => {
    if (new URL(request.url()).pathname.startsWith('/api/')) {
      calls.push(request.url());
    }
  });

  await page.goto(`${origin}/`);
  await expect(page.getByRole('link', { name: 'Se connecter' })).toBeVisible();

  expect(calls).toEqual([]);
});
