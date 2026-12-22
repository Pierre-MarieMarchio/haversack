import { app } from '../src/apps.ts';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { tabTo } from '../src/keyboard.ts';

const { origin } = app('App');

test('a person with an account signs in from the welcome page with the keyboard alone', async ({ page, account }) => {
  await page.goto(`${origin}/`);
  await expect(page.getByRole('heading', { level: 1, name: 'Haversack' })).toBeVisible();
  await expectNoAccessibilityViolations(page);

  await tabTo(page, page.getByRole('link', { name: 'Se connecter' }));
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { level: 1, name: 'Se connecter' })).toBeVisible();
  await expectNoAccessibilityViolations(page);

  await tabTo(page, page.getByLabel('Adresse de messagerie'));
  await page.keyboard.type(account.email);
  await tabTo(page, page.getByLabel('Mot de passe'));
  await page.keyboard.type(account.password);
  await tabTo(page, page.getByRole('button', { name: 'Se connecter' }));
  await page.keyboard.press('Enter');

  await expect(page.getByRole('link', { name: 'Profil' })).toBeVisible();
  const title = page.getByRole('heading', { level: 1, name: 'Haversack' });
  await expect(title).toHaveCount(1);
  expect((await title.boundingBox())?.width).toBeLessThanOrEqual(1);
  const roomOfTheContent = await page.locator('main').evaluate((main) => {
    const style = getComputedStyle(main);
    return main.getBoundingClientRect().height - parseFloat(style.paddingBlockStart) - parseFloat(style.paddingBlockEnd);
  });
  const newCampaign = await page.getByRole('link', { name: 'Nouvelle campagne' }).boundingBox();
  expect(roomOfTheContent).toBeCloseTo(newCampaign?.height ?? 0, 0);
  await expect(page.getByRole('link', { name: 'Se connecter' })).toHaveCount(0);
  await expect(page).toHaveURL(`${origin}/`);
  await expectNoAccessibilityViolations(page);

  await tabTo(page, page.getByRole('link', { name: 'Profil' }));
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { level: 1, name: 'Profil' })).toBeVisible();
  await expectNoAccessibilityViolations(page);
});
