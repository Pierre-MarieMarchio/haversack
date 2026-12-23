import type { Page } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { app } from '../src/apps.ts';
import { emptyStarterFolders, firstFolderAddress } from '../src/folders.ts';
import { tabTo } from '../src/keyboard.ts';
import { openSpaceCreation } from '../src/new-space.ts';
import { signInWithKeyboard } from '../src/sign-in.ts';

const { origin } = app('App');
const nameWiderThanTheWindow = 'LesCendresDeVaelEtLesSentinellesDuPhareQuiVeillentSurLaBaieDesNaufragésEtDesRoisOubliés';

async function expectMainPage(page: Page): Promise<void> {
  await expect(page.getByRole('link', { name: 'Nouvelle campagne' })).toBeVisible();
  await expect(page.getByRole('heading', { level: 1, name: 'Mes espaces' })).toBeVisible();
  await expect(page).toHaveURL(`${origin}/`);
}

test('a game master creates a campaign with its name alone, and it opens at its own address with its folders, with the keyboard alone', async ({ page, account }) => {
  await signInWithKeyboard(page, account);
  await openSpaceCreation(page);

  await page.keyboard.type(nameWiderThanTheWindow);
  await tabTo(page, page.getByRole('button', { name: 'Créer la campagne' }));
  const firstFolder = firstFolderAddress(page);
  await page.keyboard.press('Enter');

  const title = page.getByRole('heading', { level: 1, name: nameWiderThanTheWindow });
  await expect(title).toBeVisible();
  const address = await firstFolder;
  await expect(page).toHaveURL(address);
  await expect(page.getByRole('heading', { level: 2, name: 'Dossiers' })).toBeVisible();
  await expect(page.getByRole('main').getByRole('listitem')).toHaveText(emptyStarterFolders);
  expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBe(0);
  await expectNoAccessibilityViolations(page);

  await page.goBack();
  await expectMainPage(page);
  await page.goForward();
  await expect(title).toBeVisible();

  let answer = (): void => undefined;
  const answered = new Promise<void>((resolve) => (answer = resolve));
  await page.route('**/api/v1/spaces/*', async (route) => {
    await answered;
    await route.continue();
  });
  await page.reload();
  await expect(page.getByRole('status')).toHaveText('Chargement de la campagne…');
  await expectNoAccessibilityViolations(page);
  answer();

  await expect(title).toBeVisible();
  await expect(page).toHaveURL(address);
  await expectNoAccessibilityViolations(page);

  await tabTo(page, page.getByRole('link', { name: 'Retour au tableau de bord' }));
  await page.keyboard.press('Enter');
  await expectMainPage(page);
});
