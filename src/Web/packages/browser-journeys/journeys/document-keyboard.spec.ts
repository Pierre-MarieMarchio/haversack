import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { barOf, editorOf, openNewDocument, pressInBar } from '../src/writing.ts';

test('Tab enters and leaves the text, the arrows move along the bar, and the shortcuts change the level of a list', async ({ page, account }) => {
  await openNewDocument(page, account, 'Le marais');
  const editor = editorOf(page);
  const button = (name: string) => barOf(page).getByRole('button', { name, exact: true });

  await page.keyboard.press('Shift+Tab');
  await expect(button('Titre 1')).toBeFocused();
  await page.keyboard.press('ArrowRight');
  await expect(button('Titre 2')).toBeFocused();
  await page.keyboard.press('ArrowLeft');
  await page.keyboard.press('ArrowLeft');
  await expect(button('Diminuer le retrait')).toBeFocused();
  await page.keyboard.press('ArrowRight');
  await expect(button('Titre 1')).toBeFocused();
  // One stop for the whole bar. Rendered a frame after the focus: a Tab pressed before would stop on the button left.
  await expect(button('Titre 1')).toHaveAttribute('tabindex', '0');
  await expect(barOf(page).locator('button[tabindex="0"]')).toHaveCount(1);
  await page.keyboard.press('Tab');
  await expect(editor).toBeFocused();

  await pressInBar(page, 'Liste à puces');
  await page.keyboard.type('Une lanterne');
  await page.keyboard.press('Enter');
  await page.keyboard.type('Une clef');
  const nestedItems = editor.locator('ul ul > li');

  await page.keyboard.press('Alt+Shift+ArrowRight');
  await expect(nestedItems).toHaveText(['Une clef']);
  await expectNoAccessibilityViolations(page);
  await page.keyboard.press('Alt+Shift+ArrowLeft');
  await expect(nestedItems).toHaveCount(0);
  await expect(editor.locator('ul > li')).toHaveCount(2);

  // In a list too, where an editor would take Tab to indent.
  await page.keyboard.press('Tab');
  await expect(editor).not.toBeFocused();
  await expect(nestedItems).toHaveCount(0);
  await page.keyboard.press('Shift+Tab');
  await expect(editor).toBeFocused();
});
