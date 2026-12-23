import { expect, type Page } from '@playwright/test';
import type { Account } from './account.ts';
import { firstFolderAddress } from './folders.ts';
import { tabTo } from './keyboard.ts';
import { signInWithKeyboard } from './sign-in.ts';
import { createSpace } from './spaces.ts';

export async function openNewCampaign(page: Page, account: Account): Promise<{ spaceId: string; folderAddress: string }> {
  const spaceId = await createSpace(page, account, 'Les Brumes', 'CAMPAIGN');
  await signInWithKeyboard(page, account);
  const campaign = page.getByRole('link', { name: 'Les Brumes' });
  await expect(campaign).toBeVisible();

  const firstFolder = firstFolderAddress(page);
  await tabTo(page, campaign);
  await page.keyboard.press('Enter');

  const folderAddress = await firstFolder;
  await expect(page).toHaveURL(folderAddress);
  await expect(page.getByRole('heading', { level: 2, name: 'Personnages' })).toBeVisible();
  return { spaceId, folderAddress };
}
