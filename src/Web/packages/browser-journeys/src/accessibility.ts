import AxeBuilder from '@axe-core/playwright';
import { expect, type Page } from '@playwright/test';

const themes = ['light', 'dark'] as const;

/** Runs axe on the screen as it stands, in the light theme then in the dark one, and leaves it light. */
export async function expectNoAccessibilityViolations(page: Page): Promise<void> {
  for (const theme of themes) {
    await page.evaluate((dark) => {
      if (dark) document.documentElement.dataset['theme'] = 'dark';
      else delete document.documentElement.dataset['theme'];
    }, theme === 'dark');
    await expect(page.locator(':root')).toHaveCSS('color-scheme', theme);

    const { violations } = await new AxeBuilder({ page }).analyze();
    const found = violations.map(({ id, help, nodes }) => `${id}: ${help} (${nodes.map((node) => node.target.join(' ')).join(', ')})`);
    expect(found, `axe found defects in the ${theme} theme`).toEqual([]);
  }
  await page.evaluate(() => delete document.documentElement.dataset['theme']);
}
