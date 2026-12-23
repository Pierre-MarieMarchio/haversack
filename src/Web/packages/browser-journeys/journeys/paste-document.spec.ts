import type { Page } from '@playwright/test';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { editorOf, expectSaved, nextSave, openNewDocument } from '../src/writing.ts';

const nested = (level: number): string =>
  level > 7 ? '' : `<ul><li><p>Niveau ${String(level)}</p>${nested(level + 1)}</li></ul>`;

const laidOut = `<pre><code>Force 12
Agilité 8
</code></pre>
<div style="white-space: pre-wrap">Premier message
Second message</div>
<div><br></div>
<p>Fin<br>
</p>`;

const pasted = `<h1>Titre collé</h1>
<p>Un <a href="https://example.invalid/">lien</a> et <strong>du gras</strong><img src="nowhere" onerror="window.hasRun = true"></p>
<script>window.hasRun = true</script>
<table><tbody><tr><td>Case A</td><td>Case B</td></tr></tbody></table>
${laidOut}
${nested(1)}`;

// Put on the clipboard by the copy event, which keeps the markup as it is: `clipboard.write` would clean it first.
async function copyAsHtml(page: Page, html: string): Promise<void> {
  await page.evaluate((markup) => {
    document.addEventListener(
      'copy',
      (event) => {
        event.clipboardData?.setData('text/html', markup);
        event.preventDefault();
      },
      { once: true },
    );
    document.addEventListener(
      'paste',
      (event) => {
        document.documentElement.dataset['pasted'] = event.clipboardData?.getData('text/html');
      },
      { capture: true, once: true },
    );
  }, html);
  await page.keyboard.press('ControlOrMeta+c');
}

test('a paste keeps the allowed formatting alone and runs nothing, and the document saves and reads back the same', async ({ page, account }) => {
  const errors: string[] = [];
  page.on('console', (message) => {
    if (message.type() === 'error') {
      errors.push(message.text());
    }
  });
  page.on('pageerror', (error) => errors.push(error.message));

  await openNewDocument(page, account, 'Le marais');
  const editor = editorOf(page);
  await copyAsHtml(page, pasted);
  const saved = nextSave(page);
  await page.keyboard.press('ControlOrMeta+v');
  expect((await saved).status()).toBe(204);
  await expectSaved(page);
  await expect(page.locator('html')).toHaveAttribute('data-pasted', /<script>/);

  await expect(editor.locator('h2[data-level="1"]')).toHaveText('Titre collé');
  await expect(editor.locator('strong')).toHaveText('du gras');
  await expect(editor.locator('a, img, script, table')).toHaveCount(0);
  await expect(editor.getByText('Case A', { exact: true })).toBeVisible();
  await expect(editor.getByText('Case B', { exact: true })).toBeVisible();
  await expect(editor.locator(':scope > p')).toHaveText([
    'Un lien et du gras',
    'Case A',
    'Case B',
    'Force 12',
    'Agilité 8',
    'Premier message',
    'Second message',
    '',
    'Fin',
  ]);
  await expect(editor.locator('ul ul ul ul ul')).toHaveCount(1);
  await expect(editor.locator('ul ul ul ul ul ul')).toHaveCount(0);
  await expect(editor.getByText('Niveau 7', { exact: true })).toBeVisible();
  await expectNoAccessibilityViolations(page);
  const kept = await editor.innerHTML();

  await page.reload();
  await expect(page.getByRole('heading', { level: 1, name: 'Le marais' })).toBeFocused();
  await expect(editor).toHaveJSProperty('innerHTML', kept);
  expect(await page.evaluate(() => 'hasRun' in window)).toBe(false);
  expect(errors, 'the browser refused or failed to run something').toEqual([]);
});
