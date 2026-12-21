import { expect, type Locator, type Page } from '@playwright/test';

export async function tabTo(page: Page, target: Locator, limit = 10): Promise<void> {
  for (let presses = 0; presses < limit; presses++) {
    await page.keyboard.press('Tab');
    if (await target.evaluate((element) => element === document.activeElement)) {
      return;
    }
  }
  await expect(target, `${String(limit)} presses of Tab never reached it`).toBeFocused();
}
