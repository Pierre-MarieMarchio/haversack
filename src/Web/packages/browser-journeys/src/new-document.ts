import { expect, type Page } from '@playwright/test';
import { tabTo } from './keyboard.ts';

// The window disappears at once, and tells the app a frame later: a key pressed in between would be lost on the app.
export async function closeWithEscape(page: Page): Promise<void> {
  const closing = await page.getByRole('dialog').evaluateHandle((dialog) => ({
    told: new Promise<void>((resolve) => {
      dialog.addEventListener('close', () => { resolve(); }, { once: true });
    }),
  }));
  await page.keyboard.press('Escape');
  await closing.evaluate(({ told }) => told);
}

export async function openDocumentCreation(page: Page): Promise<void> {
  await tabTo(page, page.getByRole('button', { name: 'Nouveau document' }));
  await page.keyboard.press('Enter');
  await expect(page.getByLabel('Titre', { exact: true })).toBeFocused();
}
