import { expect, type Page } from '@playwright/test';
import { expectNoAccessibilityViolations } from './accessibility.ts';
import { tabTo } from './keyboard.ts';

export async function openSpaceCreation(page: Page): Promise<void> {
  const newCampaign = page.getByRole('link', { name: 'Nouvelle campagne' });
  await expect(newCampaign).toBeVisible();
  await expectNoAccessibilityViolations(page);

  await tabTo(page, newCampaign);
  await page.keyboard.press('Enter');

  await expect(page.getByRole('heading', { level: 1, name: 'Créer une campagne' })).toBeVisible();
  await expect(page.getByLabel('Nom de la campagne')).toBeFocused();
  await expectNoAccessibilityViolations(page);
}
