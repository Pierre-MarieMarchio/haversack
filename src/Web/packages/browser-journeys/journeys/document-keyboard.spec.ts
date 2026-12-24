import type { Page } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { barOf, editorOf, openNewDocument, pressInBar, reachInBar, styleMenuName } from '../src/writing.ts';

const buttonOf = (page: Page, name: string | RegExp) => barOf(page).getByRole('button', { name, exact: true });

const choiceOf = (page: Page, name: string) => barOf(page).getByRole('menuitemradio', { name, exact: true });

test('the bar is one stop of the Tab key, the arrows move along it, a tooltip follows the focus, and Escape gives it back to the text', async ({ page, account }) => {
  await openNewDocument(page, account, 'Le marais');
  const editor = editorOf(page);
  const undo = buttonOf(page, 'Annuler');
  const tooltip = undo.locator('ui-tooltip');

  await page.keyboard.press('Shift+Tab');
  await expect(undo).toBeFocused();
  // Nothing is written yet: it says it is without effect, and is reached all the same.
  await expect(undo).toHaveAttribute('aria-disabled', 'true');
  await expect(tooltip).toBeVisible();
  await expect(tooltip).toHaveText(/^\s*Annuler\s*Ctrl\+Z\s*$/);
  await page.keyboard.press('ArrowRight');
  await expect(buttonOf(page, 'Rétablir')).toBeFocused();
  await expect(tooltip).toBeHidden();
  await page.keyboard.press('ArrowRight');
  await expect(buttonOf(page, styleMenuName)).toBeFocused();
  await page.keyboard.press('ArrowLeft');
  await page.keyboard.press('ArrowLeft');
  await page.keyboard.press('ArrowLeft');
  await expect(buttonOf(page, 'Augmenter le retrait')).toBeFocused();
  await page.keyboard.press('ArrowRight');
  await expect(undo).toBeFocused();
  // One stop for the whole bar. Rendered a frame after the focus: a Tab pressed before would stop on the button left.
  await expect(undo).toHaveAttribute('tabindex', '0');
  await expect(barOf(page).locator('button[tabindex="0"]')).toHaveCount(1);
  await page.keyboard.press('Tab');
  await expect(editor).toBeFocused();

  await page.keyboard.press('Shift+Tab');
  await expect(tooltip).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(tooltip).toBeHidden();
  await expect(editor).toBeFocused();
});

test('a style is chosen in the menu by the keyboard and gives the focus back to the text, and Escape closes the menu where it stands', async ({ page, account }) => {
  await openNewDocument(page, account, 'Le marais');
  const editor = editorOf(page);
  await page.keyboard.type('Vaucendre');

  const trigger = await reachInBar(page, styleMenuName);
  await expect(trigger.locator('ui-tooltip')).toBeVisible();
  await page.keyboard.press('Enter');
  await expect(choiceOf(page, 'Texte')).toBeFocused();
  await expect(trigger.locator('ui-tooltip')).toBeHidden();
  await expectNoAccessibilityViolations(page);
  await page.keyboard.press('Escape');
  await expect(choiceOf(page, 'Texte')).toBeHidden();
  await expect(trigger).toBeFocused();

  await page.keyboard.press('ArrowDown');
  await page.keyboard.press('ArrowDown');
  await expect(choiceOf(page, 'Titre 1')).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(editor).toBeFocused();
  await expect(editor.locator('h2[data-level="1"]')).toHaveText('Vaucendre');
  await expect(buttonOf(page, styleMenuName)).toHaveAccessibleName('Style du texte : Titre 1');

  await page.keyboard.press('Shift+Tab');
  await page.keyboard.press(' ');
  await expect(choiceOf(page, 'Titre 1')).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(editor).toBeFocused();
  await expect(choiceOf(page, 'Titre 1')).toBeHidden();
});

test('what is written is undone and redone from the bar, which keeps the focus on a button without effect', async ({ page, account }) => {
  await openNewDocument(page, account, 'Le marais');
  const editor = editorOf(page);
  await page.keyboard.type('Une lanterne');

  const undo = await reachInBar(page, 'Annuler');
  await page.keyboard.press('Enter');
  await expect(editor).toHaveText('');
  await expect(undo).toHaveAttribute('aria-disabled', 'true');
  await expect(undo).toBeFocused();

  const redo = buttonOf(page, 'Rétablir');
  await page.keyboard.press('ArrowRight');
  await page.keyboard.press('Enter');
  await expect(editor).toHaveText('Une lanterne');
  await expect(redo).toHaveAttribute('aria-disabled', 'true');
  await expect(redo).toBeFocused();
});

test('the shortcuts change the level of a list, and Tab leaves the text there too', async ({ page, account }) => {
  await openNewDocument(page, account, 'Le marais');
  const editor = editorOf(page);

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

test('every formatting of the bar is done from the text, which keeps the focus', async ({ page, account }) => {
  await openNewDocument(page, account, 'Le marais');
  const editor = editorOf(page);

  await page.keyboard.type('# Le marais');
  await page.keyboard.press('Enter');
  await page.keyboard.type('## La brume');
  await page.keyboard.press('Enter');
  await expect(editor.locator('h2[data-level="1"]')).toHaveText('Le marais');
  await expect(editor.locator('h3[data-level="2"]')).toHaveText('La brume');

  await page.keyboard.press('ControlOrMeta+b');
  await page.keyboard.type('Vaucendre');
  await page.keyboard.press('ControlOrMeta+b');
  await page.keyboard.press('ControlOrMeta+i');
  await page.keyboard.type(' endormie');
  await page.keyboard.press('ControlOrMeta+i');
  await expect(editor.locator('strong')).toHaveText('Vaucendre');
  await expect(editor.locator('em')).toHaveText('endormie');

  await page.keyboard.press('Enter');
  await page.keyboard.press('ControlOrMeta+Shift+8');
  await page.keyboard.type('Une lanterne');
  await page.keyboard.press('Enter');
  await page.keyboard.type('Une clef');
  await page.keyboard.press('Alt+Shift+ArrowRight');
  await expect(editor.locator('ul ul > li')).toHaveText(['Une clef']);
  await page.keyboard.press('Alt+Shift+ArrowLeft');
  await expect(editor.locator('ul > li')).toHaveText(['Une lanterne', 'Une clef']);
  await page.keyboard.press('ControlOrMeta+Shift+7');
  await expect(editor.locator('ol > li')).toHaveText(['Une lanterne', 'Une clef']);

  await page.keyboard.press('ControlOrMeta+z');
  await expect(editor.locator('ol')).toHaveCount(0);
  await page.keyboard.press('ControlOrMeta+y');
  await expect(editor.locator('ol > li')).toHaveText(['Une lanterne', 'Une clef']);
  await expect(editor).toBeFocused();
});

test('Backspace at the start of a title gives its text back, which undo reverts, and a second one joins it to the line before', async ({ page, account }) => {
  await openNewDocument(page, account, 'Le marais');
  const editor = editorOf(page);
  const titles = editor.locator('h3');
  const lines = editor.locator('p');

  await page.keyboard.type('La brume');
  await page.keyboard.press('Enter');
  await page.keyboard.type('## Vaucendre');
  await page.keyboard.press('Enter');
  // Typed last, away from the title: the history would merge two edits that touch and follow closely.
  await page.keyboard.type('Une lanterne');
  await page.keyboard.press('ArrowUp');
  await page.keyboard.press('Home');

  await page.keyboard.press('Backspace');
  await expect(titles).toHaveCount(0);
  await expect(lines).toHaveText(['La brume', 'Vaucendre', 'Une lanterne']);
  await page.keyboard.press('ControlOrMeta+z');
  await expect(titles).toHaveText(['Vaucendre']);

  await page.keyboard.press('Home');
  await page.keyboard.press('Backspace');
  await page.keyboard.press('Backspace');
  await expect(titles).toHaveCount(0);
  await expect(lines).toHaveText(['La brumeVaucendre', 'Une lanterne']);
  await expect(editor).toBeFocused();
});

test('the bar holds on one line at the width of a document, on two lines at 360 px with targets of 44 px, and by whole groups down to 320 px', async ({ page, account }) => {
  await openNewDocument(page, account, 'Le marais');
  const groups = barOf(page).locator(':scope > div');
  const linesOfEachGroup = () =>
    groups.evaluateAll((all) =>
      all.map((group) => [
        ...new Set(
          [...group.querySelectorAll('button:not([role^="menuitem"])')].map((button) => button.getBoundingClientRect().top),
        ),
      ]),
    );

  await expect(groups).toHaveCount(4);
  const separators = await groups.evaluateAll((all) =>
    all.map((group) => {
      const { content, borderInlineStartStyle } = getComputedStyle(group, '::after');
      return [content, borderInlineStartStyle];
    }),
  );
  expect(separators).toEqual([['""', 'solid'], ['""', 'solid'], ['""', 'solid'], ['none', 'none']]);
  // 48rem: the window is wider.
  await expect(page.locator('app-document-editor')).toHaveJSProperty('offsetWidth', 768);
  expect(new Set((await linesOfEachGroup()).flat()).size).toBe(1);
  const leftOfEachButton = () =>
    barOf(page)
      .getByRole('button')
      .evaluateAll((buttons) => buttons.map((button) => button.getBoundingClientRect().left));
  const lefts = await leftOfEachButton();
  await page.keyboard.type('# Le marais');
  await page.keyboard.press('Enter');
  await page.keyboard.type('La brume');
  await page.keyboard.press('ControlOrMeta+a');
  await expect(buttonOf(page, styleMenuName)).toHaveAccessibleName('Style du texte : Plusieurs styles');
  // The longest of the names the menu shows moves no button.
  expect(await leftOfEachButton()).toEqual(lefts);

  await page.setViewportSize({ width: 360, height: 640 });
  const lines = await linesOfEachGroup();
  expect(lines.map((tops) => tops.length)).toEqual([1, 1, 1, 1]);
  expect(new Set(lines.flat()).size).toBe(2);
  for (const button of await barOf(page).getByRole('button').all()) {
    const box = await button.boundingBox();
    expect(box?.width).toBeGreaterThanOrEqual(44);
    expect(box?.height).toBeGreaterThanOrEqual(44);
    expect((box?.x ?? 0) + (box?.width ?? 0)).toBeLessThanOrEqual(360);
  }
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(360);

  // Narrower than the two lines hold: where a group that came apart would show.
  await page.setViewportSize({ width: 320, height: 640 });
  expect((await linesOfEachGroup()).map((tops) => tops.length)).toEqual([1, 1, 1, 1]);
});
