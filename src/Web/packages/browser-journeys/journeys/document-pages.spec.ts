import { randomUUID } from 'node:crypto';
import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { openNewCampaign } from '../src/campaign.ts';
import { tabTo } from '../src/keyboard.ts';
import { editorOf } from '../src/writing.ts';

const documents = Array.from({ length: 45 }, (_, index) => ({ id: randomUUID(), title: `Indice ${String(index + 1)}` }));

test('the documents of a folder are read page by page, the page in the address and kept on the way back from a document, with the keyboard alone', async ({ page, account }) => {
  // Served here: the pages of the API are held by `DocumentListTests`, and writing that many documents would only lengthen the journey.
  await page.route('**/api/v1/spaces/*/folders/*/documents?*', (route) => {
    const asked = Number(new URL(route.request().url()).searchParams.get('Page'));
    const items = documents.slice((asked - 1) * 20, asked * 20);
    return route.fulfill({ json: { items, page: asked, pageSize: 20, totalCount: documents.length, totalPages: 3 } });
  });
  const { folderAddress } = await openNewCampaign(page, account);
  await page.route('**/api/v1/spaces/*/documents/*', (route) => {
    const read = documents.find(({ id }) => route.request().url().endsWith(id));
    // With a text: an empty document would take the focus from its title to the editor, once that is loaded.
    const blocks = [{ type: 'TEXT', content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Un indice.' }] }] }];
    return route.fulfill({
      headers: { ETag: '"1"' },
      json: { ...read, folderId: folderAddress.split('/').at(-1), contentFormat: 1, blocks },
    });
  });

  const folderTitle = page.getByRole('heading', { level: 2, name: 'Personnages' });
  // While a page loads, the loading indicator is a status too.
  const announcement = page.getByRole('status').filter({ hasText: /Page \d/ });
  const titles = page.getByRole('link', { name: /^Indice / });
  const pages = page.getByRole('navigation', { name: 'Pages de la liste' });
  const follow = async (name: string): Promise<void> => {
    await tabTo(page, pages.getByRole('link', { name, exact: true }), 40);
    await page.keyboard.press('Enter');
  };
  const expectPage = async (address: string, number: number, first: string, count: number): Promise<void> => {
    await expect(page).toHaveURL(address);
    await expect(announcement).toHaveText(`Page ${String(number)} sur 3`);
    await expect(titles).toHaveCount(count);
    await expect(titles.first()).toHaveText(first);
    await expect(pages.getByRole('link', { name: String(number), exact: true })).toHaveAttribute('aria-current', 'page');
  };

  await expectPage(folderAddress, 1, 'Indice 1', 20);
  await expectNoAccessibilityViolations(page);

  await follow('Suivante');
  await expectPage(`${folderAddress}?page=2`, 2, 'Indice 21', 20);
  await expect(folderTitle).toBeFocused();
  await expectNoAccessibilityViolations(page);

  await follow('3');
  await expectPage(`${folderAddress}?page=3`, 3, 'Indice 41', 5);
  await expect(folderTitle).toBeFocused();
  await expectNoAccessibilityViolations(page);

  await follow('Précédente');
  await expectPage(`${folderAddress}?page=2`, 2, 'Indice 21', 20);
  await expect(folderTitle).toBeFocused();

  await tabTo(page, page.getByRole('link', { name: 'Indice 21', exact: true }));
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { level: 1, name: 'Indice 21' })).toBeFocused();
  await expect(editorOf(page)).toHaveText('Un indice.');
  await expect(page.getByRole('heading', { level: 1, name: 'Indice 21' })).toBeFocused();
  await page.keyboard.press('Shift+Tab');
  await expect(page.getByRole('link', { name: 'Retour au dossier' })).toBeFocused();
  await page.keyboard.press('Enter');
  await expectPage(`${folderAddress}?page=2`, 2, 'Indice 21', 20);

  await page.goto(`${folderAddress}?page=99`);
  await expectPage(`${folderAddress}?page=3`, 3, 'Indice 41', 5);
});
