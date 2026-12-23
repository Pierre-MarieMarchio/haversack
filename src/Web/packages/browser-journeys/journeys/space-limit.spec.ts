import type { Page } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test, type Account } from '../src/account.ts';
import { app } from '../src/apps.ts';
import { tabTo } from '../src/keyboard.ts';
import { boxOf } from '../src/layout.ts';
import { openSpaceCreation } from '../src/new-space.ts';
import { signInWithKeyboard } from '../src/sign-in.ts';
import { createSpace } from '../src/spaces.ts';

const { origin } = app('App');
const limitReading = '**/api/v1/spaces/limit';
const limitReached =
  "La limite de 3 campagnes ou one-shots actifs est atteinte. Vous ne pouvez pas en créer d'autre pour l'instant.";

async function createTwoSpaces(page: Page, account: Account): Promise<void> {
  await createSpace(page, account, 'Les Brumes', 'CAMPAIGN');
  await createSpace(page, account, 'Le Phare', 'ONE_SHOT');
}

async function expectNoHorizontalOverflow(page: Page): Promise<void> {
  const widths = await page.evaluate(() => ({
    content: document.documentElement.scrollWidth,
    window: document.documentElement.clientWidth,
  }));
  expect(widths.content, `the content is wider than the window on ${page.url()}`).toBeLessThanOrEqual(widths.window);
}

test('the counter goes up to the limit, where « Nouvelle campagne » explains it and opens no form, with the keyboard alone', async ({ page, account }) => {
  await createTwoSpaces(page, account);
  await signInWithKeyboard(page, account);
  await expect(page.getByText('2 / 3')).toBeVisible();
  await openSpaceCreation(page);
  await page.keyboard.type('La Cale');
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { level: 1, name: 'La Cale' })).toBeVisible();
  await tabTo(page, page.getByRole('link', { name: 'Retour au tableau de bord' }));
  await page.keyboard.press('Enter');
  await expect(page.getByText('3 / 3')).toBeVisible();

  const newCampaign = page.getByRole('link', { name: 'Nouvelle campagne' });
  await tabTo(page, newCampaign);
  await page.keyboard.press('Enter');

  await expect(page.getByText(limitReached)).toBeVisible();
  await expect(page).toHaveURL(`${origin}/`);
  await expect(newCampaign).toBeFocused();
  await expectNoAccessibilityViolations(page);
});

test('a creation refused because the limit was reached meanwhile says so in view on a short window, sent from the button or from the name, keeps the input and the focus, with the keyboard alone', async ({ page, account }) => {
  await page.setViewportSize({ width: 667, height: 375 });
  await createTwoSpaces(page, account);
  await signInWithKeyboard(page, account);
  await openSpaceCreation(page);
  const name = page.getByLabel('Nom de la campagne');
  const description = page.getByLabel('Description (facultatif)');
  const send = page.getByRole('button', { name: 'Créer la campagne' });
  await page.keyboard.type('La Cale');
  await tabTo(page, description);
  await page.keyboard.type('Une enquête dans le brouillard.');
  await createSpace(page, account, 'La Tour', 'CAMPAIGN');

  await tabTo(page, send);
  await page.keyboard.press('Enter');

  await expect(page.getByRole('alert')).toHaveText(limitReached);
  await expect(page.getByRole('alert')).toBeInViewport({ ratio: 1 });
  await expect(send).toBeInViewport({ ratio: 1 });
  await expect(name).toHaveValue('La Cale');
  await expect(description).toHaveValue('Une enquête dans le brouillard.');
  await expect(send).toBeFocused();
  await expect(page).toHaveURL(`${origin}/spaces/new`);
  await expectNoAccessibilityViolations(page);

  await tabTo(page, name);
  await expect(page.getByRole('alert')).not.toBeInViewport();
  await page.keyboard.press('Enter');

  await expect(page.getByRole('alert')).toBeInViewport({ ratio: 1 });
  await expect(name).toBeFocused();
});

for (const width of [1280, 320]) {
  test(`« Nouvelle campagne » does not move when the counter arrives, on a window ${String(width)} px wide`, async ({ page, account }) => {
    let answer = (): void => undefined;
    const answered = new Promise<void>((resolve) => (answer = resolve));
    await page.route(limitReading, async (route) => {
      await answered;
      await route.continue();
    });
    await page.setViewportSize({ width, height: 900 });
    await signInWithKeyboard(page, account);
    await expect(page.getByText("Aucune campagne pour l'instant")).toBeVisible();
    const newCampaign = page.getByRole('link', { name: 'Nouvelle campagne' });
    const before = await boxOf(newCampaign);

    answer();
    await expect(page.getByText('0 / 3')).toBeVisible();

    expect(await boxOf(newCampaign)).toEqual(before);
  });
}

test('the place kept for the limit message takes no room while it is empty', async ({ page, account }) => {
  await createSpace(page, account, 'Les Brumes', 'CAMPAIGN');
  await signInWithKeyboard(page, account);
  await expect(page.getByText('1 / 3')).toBeVisible();

  const header = await boxOf(page.getByRole('main').locator('header'));
  const list = await boxOf(page.getByRole('list'));
  const rowGap = await page.getByRole('main').evaluate((main) => parseFloat(getComputedStyle(main).rowGap));

  expect(list.y - (header.y + header.height)).toBeCloseTo(rowGap, 0);
});

test('nothing overflows a window 320 px wide when the limit message shows, in the form and on the dashboard', async ({ page, account }) => {
  await page.setViewportSize({ width: 320, height: 568 });
  await createTwoSpaces(page, account);
  await signInWithKeyboard(page, account);
  await openSpaceCreation(page);
  await page.keyboard.type('La Cale');
  await createSpace(page, account, 'La Tour', 'CAMPAIGN');
  await page.getByRole('button', { name: 'Créer la campagne' }).press('Enter');
  await expect(page.getByRole('alert')).toHaveText(limitReached);
  await expectNoHorizontalOverflow(page);

  await page.getByRole('link', { name: 'Retour au tableau de bord' }).press('Enter');
  await expect(page.getByText('3 / 3')).toBeVisible();
  await page.getByRole('link', { name: 'Nouvelle campagne' }).press('Enter');

  await expect(page.getByText(limitReached)).toBeVisible();
  await expectNoHorizontalOverflow(page);
});
