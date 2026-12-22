import { randomUUID } from 'node:crypto';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { createAccount, expect, test } from '../src/account.ts';
import { app } from '../src/apps.ts';
import { tabTo } from '../src/keyboard.ts';
import { signInWithKeyboard } from '../src/sign-in.ts';

const { origin } = app('App');

test('the campaign of another account shows the same screen as an address that names nothing', async ({ page, account, request }) => {
  const owner = await createAccount(request);
  const asOwner = { Authorization: `Bearer ${owner.accessToken}` };
  const created = await request.post(`${origin}/api/v1/spaces`, { headers: asOwner, data: { name: 'Les Brumes', type: 'CAMPAIGN' } });
  expect(created.status(), await created.text()).toBe(201);
  const { id } = (await created.json()) as { id: string };
  await signInWithKeyboard(page, account);

  const screens: string[] = [];
  for (const spaceId of [id, randomUUID()]) {
    await page.goto(`${origin}/spaces/${spaceId}`);
    await expect(page.getByRole('status')).toHaveText(
      "Cette campagne est introuvable. Elle n'existe pas, ou vous n'y avez pas accès.",
    );
    await expect(page.locator('body')).not.toContainText('Les Brumes');
    await expectNoAccessibilityViolations(page);
    screens.push(await page.locator('body').ariaSnapshot());
  }
  expect(screens[1]).toBe(screens[0]);

  const stillThere = await request.get(`${origin}/api/v1/spaces/${id}`, { headers: asOwner });
  expect(stillThere.status(), 'the campaign of the owner is there to be read').toBe(200);

  await tabTo(page, page.getByRole('link', { name: 'Retour au tableau de bord' }));
  await page.keyboard.press('Enter');
  await expect(page.getByRole('link', { name: 'Nouvelle campagne' })).toBeVisible();
  await expect(page).toHaveURL(`${origin}/`);
});
