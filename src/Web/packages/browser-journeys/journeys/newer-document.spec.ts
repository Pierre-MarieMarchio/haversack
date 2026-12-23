import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { tabTo } from '../src/keyboard.ts';
import { editorOf, expectSaved, isContentSave, nextSave, openNewDocument } from '../src/writing.ts';

test('a document of a newer content opens to be read, and « Recharger » loads the page again, with the keyboard alone', async ({ page, account }) => {
  const { address, read } = await openNewDocument(page, account, 'Le marais');
  const saved = nextSave(page);
  await page.keyboard.type('Écrit hier.');
  await saved;
  await expectSaved(page);

  const sent: string[] = [];
  page.on('request', (request) => {
    if (request.method() === 'PUT' && isContentSave(request.url())) {
      sent.push(request.url());
    }
  });
  // Served here: the API refuses to keep a format it does not know.
  await page.route(
    read.url(),
    async (route) => {
      const response = await route.fetch();
      const document = (await response.json()) as object;
      await route.fulfill({ response, json: { ...document, contentFormat: 2 } });
    },
    { times: 1 },
  );
  await page.reload();

  await expect(page).toHaveURL(address);
  await expect(
    page.getByText("Ce document vient d'une version plus récente d'Haversack. Rechargez la page pour le modifier."),
  ).toBeVisible();
  await expect(page.getByText('Écrit hier.')).toBeVisible();
  await expect(editorOf(page)).toHaveCount(0);
  await expectNoAccessibilityViolations(page);

  await tabTo(page, page.getByRole('button', { name: 'Recharger' }));
  await page.keyboard.press('Enter');
  await expect(editorOf(page)).toHaveText('Écrit hier.');
  expect(sent, 'a document read only was saved').toEqual([]);
});
