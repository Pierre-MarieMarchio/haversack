import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { editorOf, expectSaved, nextSave, openNewDocument, pressInBar } from '../src/writing.ts';

test('a game master writes a title, a list, bold and italic with the keyboard alone, sees it saved, and finds it all again after a reload', async ({ page, account }) => {
  const { read } = await openNewDocument(page, account, 'La Dame des brumes');
  const editor = editorOf(page);
  await expectNoAccessibilityViolations(page);
  // nginx compresses the reading, and weakens the tag that the save gives back in If-Match.
  expect(read.headers()['etag']).toMatch(/^W\//);

  const first = nextSave(page);
  await pressInBar(page, 'Titre 1');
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
