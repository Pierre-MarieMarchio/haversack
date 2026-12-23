import type { Page } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { app } from '../src/apps.ts';
import { openNewCampaign } from '../src/campaign.ts';
import { tabTo } from '../src/keyboard.ts';
import { closeWithEscape, openDocumentCreation } from '../src/new-document.ts';
import { editorOf } from '../src/writing.ts';

const { origin } = app('App');
const title = 'La Dame des brumes';

async function expectEmptyAndReadyToWrite(page: Page): Promise<void> {
  await expect(page.getByRole('heading', { level: 1, name: title })).toBeVisible();
  await expect(editorOf(page)).toBeFocused();
  await expect(editorOf(page).locator('p')).toHaveAttribute('data-placeholder', "Écrivez ici. Votre texte s'enregistre tout seul.");
}

async function createAndRead(page: Page, spaceId: string): Promise<string> {
  await page.keyboard.type(title);
  const answered = page.waitForResponse(
    (response) => response.request().method() === 'POST' && response.url().endsWith(`/spaces/${spaceId}/documents`),
  );
  await page.keyboard.press('Enter');
  const { id } = (await (await answered).json()) as { id: string };

  await expect(page).toHaveURL(`${origin}/spaces/${spaceId}/documents/${id}`);
  await expectEmptyAndReadyToWrite(page);
  await expectNoAccessibilityViolations(page);
  return id;
}

async function backToFolder(page: Page, folderAddress: string): Promise<void> {
  await tabTo(page, page.getByRole('link', { name: 'Retour au dossier' }));
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(folderAddress);
}

test('a game master creates a document in the open folder, which opens at its own address and heads the list, with the keyboard alone', async ({ page, account }) => {
  const { spaceId, folderAddress } = await openNewCampaign(page, account);
  const button = page.getByRole('button', { name: 'Nouveau document' });
  const dialog = page.getByRole('dialog', { name: 'Nouveau document' });
  const documents = page.getByRole('link', { name: title });
  const folder = page.getByRole('listitem').filter({ has: page.getByRole('link', { name: 'Personnages', exact: true }) });
  await expect(page.getByText('Ce dossier est vide.')).toBeVisible();
  await expectNoAccessibilityViolations(page);

  await openDocumentCreation(page);
  await expect(dialog).toContainText('Dans le dossier Personnages.');
  await expectNoAccessibilityViolations(page);
  await closeWithEscape(page);
  await expect(dialog).toBeHidden();
  await expect(button).toBeFocused();

  await page.keyboard.press('Enter');
  await expect(page.getByLabel('Titre', { exact: true })).toBeFocused();
  await createAndRead(page, spaceId);
  await backToFolder(page, folderAddress);
  await expect(documents).toHaveCount(1);
  await expect(folder).toHaveText(/^Personnages\s*1\s*1 document$/);
  await expect(page.getByRole('status').filter({ hasText: 'Documents chargés' })).toHaveText('Documents chargés : 1');
  await expectNoAccessibilityViolations(page);

  await openDocumentCreation(page);
  const second = await createAndRead(page, spaceId);
  await backToFolder(page, folderAddress);
  await expect(documents).toHaveCount(2);
  await expect(documents.first()).toHaveAttribute('href', `/spaces/${spaceId}/documents/${second}`);
  await expect(folder).toHaveText(/^Personnages\s*2\s*2 documents$/);

  await tabTo(page, documents.first());
  await page.keyboard.press('Enter');
  await expectEmptyAndReadyToWrite(page);

  let answer = (): void => undefined;
  const answered = new Promise<void>((resolve) => (answer = resolve));
  await page.route(`**/api/v1/spaces/${spaceId}/documents/${second}`, async (route) => {
    await answered;
    await route.continue();
  });
  await page.reload();
  await expect(page.getByRole('status').filter({ hasText: 'Chargement du document' })).toHaveText('Chargement du document…');
  await expectNoAccessibilityViolations(page);
  answer();

  await expectEmptyAndReadyToWrite(page);
  await expect(page).toHaveURL(`${origin}/spaces/${spaceId}/documents/${second}`);
});
