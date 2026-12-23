import type { Locator, Page } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { firstFolderAddress } from '../src/folders.ts';
import { tabTo } from '../src/keyboard.ts';
import { openSpaceCreation } from '../src/new-space.ts';
import { signInWithKeyboard } from '../src/sign-in.ts';
import { createSpace } from '../src/spaces.ts';

const listReading = '**/api/v1/spaces?*';

async function boxOf(target: Locator) {
  const box = await target.boundingBox();
  if (box === null) {
    throw new Error(`${target.toString()} has no box`);
  }
  return box;
}

async function dashboardAt(page: Page, width: number) {
  await page.setViewportSize({ width, height: 900 });
  const cards = page.getByRole('listitem');
  for (const card of await cards.all()) {
    const name = await boxOf(card.getByRole('link'));
    const type = await boxOf(card.getByText(/^(Campagne|One-shot)$/));
    expect(type.y, `the type is under the name at ${String(width)} px`).toBeGreaterThanOrEqual(name.y + name.height);
    expect(type.x, `the type starts where the name does at ${String(width)} px`).toBe(name.x);
  }
  return {
    title: await boxOf(page.getByRole('heading', { level: 1 })),
    create: await boxOf(page.getByRole('link', { name: 'Nouvelle campagne' })),
    first: await boxOf(cards.first()),
    second: await boxOf(cards.last()),
  };
}

test('the dashboard lists a campaign and a one-shot, the last created first, and one opens with the keyboard alone', async ({ page, account }) => {
  const campaign = await createSpace(page, account, 'Les Brumes', 'CAMPAIGN');
  await createSpace(page, account, 'Le Phare', 'ONE_SHOT');
  let answer = (): void => undefined;
  const answered = new Promise<void>((resolve) => (answer = resolve));
  await page.route(listReading, async (route) => {
    await answered;
    await route.continue();
  });
  await signInWithKeyboard(page, account);
  await expect(page.getByText('Chargement de vos espaces…')).toBeVisible();
  await expectNoAccessibilityViolations(page);
  answer();

  await expect(page.getByRole('list').getByRole('listitem')).toHaveText([/^Le Phare\s*One-shot$/, /^Les Brumes\s*Campagne$/]);
  await expect(page.getByRole('status')).toHaveText('Espaces chargés : 2');
  expect((await page.getByRole('status').boundingBox())?.width).toBeLessThanOrEqual(1);
  await expectNoAccessibilityViolations(page);

  await tabTo(page, page.getByRole('link', { name: 'Les Brumes' }));
  const firstFolder = firstFolderAddress(page);
  await page.keyboard.press('Enter');

  await expect(page.getByRole('heading', { level: 1, name: 'Les Brumes' })).toBeVisible();
  const address = await firstFolder;
  expect(address).toContain(`/spaces/${campaign}/`);
  await expect(page).toHaveURL(address);
  await expectNoAccessibilityViolations(page);
});

test('the dashboard holds two columns and its button beside the title on a wide window, one column up to 768 px', async ({ page, account }) => {
  await createSpace(page, account, 'Les Brumes', 'CAMPAIGN');
  await createSpace(page, account, 'Le Phare', 'ONE_SHOT');
  await signInWithKeyboard(page, account);
  await expect(page.getByRole('listitem')).toHaveCount(2);

  const wide = await dashboardAt(page, 1280);
  expect(wide.second.y).toBe(wide.first.y);
  expect(wide.second.x).toBeGreaterThan(wide.first.x + wide.first.width);
  expect(wide.create.x).toBeGreaterThan(wide.title.x + wide.title.width);
  expect(wide.create.y).toBeLessThan(wide.title.y + wide.title.height);
  expect(wide.create.width).toBeLessThan(wide.first.width);

  const tablet = await dashboardAt(page, 768);
  expect(tablet.second.y).toBeGreaterThan(tablet.first.y + tablet.first.height);
  expect(tablet.create.y).toBeGreaterThan(tablet.title.y + tablet.title.height);
  expect(tablet.create.width).toBe(tablet.first.width);
});

test('a new account is told that there is no campaign yet, and goes to create one with the keyboard alone', async ({ page, account }) => {
  await signInWithKeyboard(page, account);

  await expect(page.getByText("Aucune campagne pour l'instant")).toBeVisible();
  await expect(page.getByRole('status')).toHaveText('Espaces chargés : 0');
  await openSpaceCreation(page);
});

test('a list that cannot be read says so, and asking again with the keyboard alone shows it', async ({ page, account }) => {
  await createSpace(page, account, 'Les Brumes', 'CAMPAIGN');
  await page.route(listReading, (route) => route.fulfill({ status: 502, contentType: 'text/html', body: '<h1>502 Bad Gateway</h1>' }));
  await signInWithKeyboard(page, account);

  await expect(page.getByRole('alert')).toContainText("Haversack ne répond pas pour l'instant. Réessayez dans un instant.");
  await expectNoAccessibilityViolations(page);

  await page.unroute(listReading);
  await tabTo(page, page.getByRole('button', { name: 'Réessayer' }));
  await page.keyboard.press('Enter');

  await expect(page.getByRole('listitem')).toHaveText([/^Les Brumes\s*Campagne$/]);
});
