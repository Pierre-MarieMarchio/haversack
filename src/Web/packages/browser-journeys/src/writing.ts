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

/** Called with the focus in the text, where it leaves it. */
export async function pressInBar(page: Page, name: string): Promise<void> {
  const buttons = barOf(page).getByRole('button');
  const names = (await buttons.allTextContents()).map((text) => text.trim());
  const target = names.indexOf(name);
  expect(target, `the bar has no button ${name}`).toBeGreaterThanOrEqual(0);

  await page.keyboard.press('Shift+Tab');
  const current = await buttons.evaluateAll((all) => all.findIndex((button) => button === document.activeElement));
  expect(current, 'Shift+Tab from the text did not reach the bar').toBeGreaterThanOrEqual(0);
  for (let steps = (target - current + names.length) % names.length; steps > 0; steps--) {
    await page.keyboard.press('ArrowRight');
  }
  await expect(buttons.nth(target)).toBeFocused();
  // Rendered a frame after the focus: a Tab pressed before would stop on the button left.
  await expect(buttons.nth(target)).toHaveAttribute('tabindex', '0');
  await page.keyboard.press('Enter');
  await page.keyboard.press('Tab');
  await expect(editorOf(page)).toBeFocused();
}
