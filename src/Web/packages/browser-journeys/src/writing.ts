import { expect, type Locator, type Page, type Response } from '@playwright/test';
import type { Account } from './account.ts';
import { app } from './apps.ts';
import { openNewCampaign } from './campaign.ts';
import { openDocumentCreation } from './new-document.ts';

export interface NewDocument {
  readonly folderAddress: string;
  readonly address: string;
  /** The first reading of the document by its screen. */
  readonly read: Response;
}

export const editorOf = (page: Page): Locator => page.getByRole('textbox', { name: 'Texte du document' });

export const barOf = (page: Page): Locator => page.getByRole('toolbar', { name: 'Mise en forme' });

// By its text: the screen holds other statuses.
export const writingState = (page: Page): Locator =>
  page.getByRole('status').filter({ hasText: /^\s*(Non e|E)nregistré\s*$/ });

const isDocumentRequest = (url: string): boolean => /\/api\/v1\/spaces\/[^/]+\/documents\/[^/]+$/.test(new URL(url).pathname);

export const isContentSave = (url: string): boolean => /\/documents\/[^/]+\/content$/.test(new URL(url).pathname);

/** Call it before the step that writes: it answers the next save of a content. */
export function nextSave(page: Page): Promise<Response> {
  return page.waitForResponse((response) => response.request().method() === 'PUT' && isContentSave(response.url()));
}

/** The indicator keeps its last answer while a save is on its way: it is read once the save is over. */
export async function expectSaved(page: Page): Promise<void> {
  await expect(page.getByText('Enregistrement…')).toHaveCount(0);
  await expect(writingState(page)).toHaveText('Enregistré');
}

export async function openNewDocument(page: Page, account: Account, title: string): Promise<NewDocument> {
  const { spaceId, folderAddress } = await openNewCampaign(page, account);
  await openDocumentCreation(page);
  await page.keyboard.type(title);
  const answered = page.waitForResponse(
    (response) => response.request().method() === 'GET' && isDocumentRequest(response.url()),
  );
  await page.keyboard.press('Enter');
  const read = await answered;
  const address = `${app('App').origin}/spaces/${spaceId}/documents/${new URL(read.url()).pathname.split('/').at(-1) ?? ''}`;
  await expect(page).toHaveURL(address);
  await expect(editorOf(page)).toBeFocused();

  return { folderAddress, address, read };
}

async function pressUntilFocused(page: Page, key: string, target: Locator, presses: number): Promise<void> {
  const isFocused = () => target.evaluate((element) => element === document.activeElement);

  for (let pressed = 0; pressed < presses && !(await isFocused()); pressed++) {
    await page.keyboard.press(key);
  }
  await expect(target).toBeFocused();
}

/** Called with the focus in the text: Shift+Tab into the bar, then the arrows up to the button. */
export async function reachInBar(page: Page, name: string | RegExp): Promise<Locator> {
  const buttons = barOf(page).getByRole('button');
  const target = barOf(page).getByRole('button', { name, exact: true });
  await expect(target).toHaveCount(1);

  await page.keyboard.press('Shift+Tab');
  await expect(barOf(page).locator('button:focus')).toHaveCount(1);
  await pressUntilFocused(page, 'ArrowRight', target, await buttons.count());
  // Rendered a frame after the focus: a Tab pressed before would stop on the button left.
  await expect(target).toHaveAttribute('tabindex', '0');

  return target;
}

/** Called with the focus in the text, where it leaves it. */
export async function pressInBar(page: Page, name: string): Promise<void> {
  await reachInBar(page, name);
  await page.keyboard.press('Enter');
  await page.keyboard.press('Tab');
  await expect(editorOf(page)).toBeFocused();
}

export const styleMenuName = /^Style du texte : /;

/** Called with the focus in the text, where the choice brings it back. */
export async function chooseStyle(page: Page, style: 'Texte' | 'Titre 1' | 'Titre 2'): Promise<void> {
  await reachInBar(page, styleMenuName);
  await page.keyboard.press('Enter');
  const choices = barOf(page).getByRole('menuitemradio');
  const choice = barOf(page).getByRole('menuitemradio', { name: style, exact: true });
  await expect(choice).toBeVisible();
  await pressUntilFocused(page, 'ArrowDown', choice, await choices.count());
  await page.keyboard.press('Enter');
  await expect(editorOf(page)).toBeFocused();
}
