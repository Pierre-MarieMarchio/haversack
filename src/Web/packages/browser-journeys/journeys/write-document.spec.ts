import type { Locator } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { barOf, chooseStyle, editorOf, expectSaved, nextSave, openNewDocument, pressInBar, writingState } from '../src/writing.ts';

// Outside the window, or under what stays above the text, another element or none is drawn where the line starts.
const isUncovered = (line: Locator): Promise<boolean> =>
  line.evaluate((element) => {
    const { x, y, height } = element.getBoundingClientRect();
    return element.contains(document.elementFromPoint(x + 1, y + height / 2));
  });

test('a game master writes a title, a list, bold and italic with the keyboard alone, sees it saved, and finds it all again after a reload', async ({ page, account }) => {
  const { read } = await openNewDocument(page, account, 'La Dame des brumes');
  const editor = editorOf(page);
  await expectNoAccessibilityViolations(page);
  // nginx compresses the reading, and weakens the tag that the save gives back in If-Match.
  expect(read.headers()['etag']).toMatch(/^W\//);

  const first = nextSave(page);
  await chooseStyle(page, 'Titre 1');
  await page.keyboard.type('Le marais');
  await page.keyboard.press('Enter');
  await pressInBar(page, 'Liste à puces');
  await page.keyboard.type('Une lanterne');
  await page.keyboard.press('Enter');
  await page.keyboard.type('Une clef');
  await page.keyboard.press('Enter');
  await page.keyboard.press('Enter');
  await page.keyboard.type('Il y a ');
  await page.keyboard.press('ControlOrMeta+b');
  await page.keyboard.type('danger');
  await page.keyboard.press('ControlOrMeta+b');
  await page.keyboard.type(' et ');
  await page.keyboard.press('ControlOrMeta+i');
  await page.keyboard.type('silence');
  await page.keyboard.press('ControlOrMeta+i');
  expect((await first).status()).toBe(204);
  await expectSaved(page);
  await expectNoAccessibilityViolations(page);

  const second = nextSave(page);
  await page.keyboard.type(' total.');
  expect((await second).status()).toBe(204);
  await expectSaved(page);

  await expect(editor.locator('h2[data-level="1"]')).toHaveText('Le marais');
  await expect(editor.locator('ul > li')).toHaveText(['Une lanterne', 'Une clef']);
  await expect(editor.locator('strong')).toHaveText('danger');
  await expect(editor.locator('em')).toHaveText('silence');
  await expect(editor.locator(':scope > p').last()).toHaveText('Il y a danger et silence total.');
  const written = await editor.innerHTML();

  await page.reload();
  await expect(page.getByRole('heading', { level: 1, name: 'La Dame des brumes' })).toBeFocused();
  await expect(editor).toHaveJSProperty('innerHTML', written);
  await expectNoAccessibilityViolations(page);
});

test('on a long document, the state and the bar stay in view, and they hide neither the line written at the bottom nor one gone back up to', async ({ page, account }) => {
  await openNewDocument(page, account, 'Le marais');
  const editor = editorOf(page);
  for (let line = 1; line <= 60; line++) {
    await page.keyboard.insertText(`Ligne ${String(line)}`);
    await page.keyboard.press('Enter');
  }
  await page.keyboard.type('Tout en bas.');
  await expectSaved(page);

  await expect(editor.getByText('Ligne 1', { exact: true })).not.toBeInViewport();
  await expect(writingState(page)).toBeInViewport({ ratio: 1 });
  await expect(barOf(page)).toBeInViewport({ ratio: 1 });
  expect(await isUncovered(editor.getByText('Tout en bas.'))).toBe(true);

  // Far enough up for the browser to bring the caret to the very top of the window.
  for (let steps = 0; steps < 40; steps++) {
    await page.keyboard.press('ArrowUp');
  }
  await page.keyboard.type(' reprise');
  await expectSaved(page);
  expect(await isUncovered(editor.getByText('reprise'))).toBe(true);
});
