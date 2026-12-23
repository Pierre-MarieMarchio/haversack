import { randomUUID } from 'node:crypto';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { app } from '../src/apps.ts';
import { openNewCampaign } from '../src/campaign.ts';
import { tabTo } from '../src/keyboard.ts';

const { origin } = app('App');

test('a document or a folder the campaign does not have is said not found, and the keyboard alone leads back', async ({ page, account }) => {
  const { spaceId, folderAddress } = await openNewCampaign(page, account);

  await page.goto(`${origin}/spaces/${spaceId}/documents/${randomUUID()}`);
  await expect(page.getByRole('status')).toHaveText(
    "Ce document est introuvable. Il n'existe pas, ou vous n'y avez pas accès.",
  );
  await expectNoAccessibilityViolations(page);

  await tabTo(page, page.getByRole('link', { name: 'Retour à la campagne' }));
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(folderAddress);

  await page.goto(`${origin}/spaces/${spaceId}/folders/${randomUUID()}`);
  await expect(page.getByText("Ce dossier est introuvable. Il n'existe pas, ou vous n'y avez pas accès.")).toBeVisible();
  await expect(page.getByRole('link', { name: 'Personnages' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Nouveau document' })).toHaveCount(0);
  await expectNoAccessibilityViolations(page);
});
