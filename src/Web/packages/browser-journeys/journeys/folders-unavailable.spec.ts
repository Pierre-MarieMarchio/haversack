import { expectNoAccessibilityViolations } from '../src/accessibility.ts';
import { expect, test } from '../src/account.ts';
import { emptyStarterFolders } from '../src/folders.ts';
import { tabTo } from '../src/keyboard.ts';
import { openSpaceCreation } from '../src/new-space.ts';
import { signInWithKeyboard } from '../src/sign-in.ts';

const firstReads = [
  {
    situation: 'folders that cannot be read say so',
    firstAnswer: { status: 502, contentType: 'text/html', body: '<h1>502 Bad Gateway</h1>' },
    role: 'alert',
    message: "Haversack ne répond pas pour l'instant. Réessayez dans un instant.",
  },
  {
    situation: 'a campaign whose folders are not ready says so',
    firstAnswer: { json: { folders: [] } },
    role: 'status',
    message: 'Les dossiers de cette campagne ne sont pas encore prêts. Réessayez un peu plus tard.',
  },
] as const;

for (const { situation, firstAnswer, role, message } of firstReads) {
  test(`${situation}, and asking again with the keyboard alone shows them`, async ({ page, account }) => {
    await signInWithKeyboard(page, account);
    await openSpaceCreation(page);
    await page.keyboard.type('Les Brumes');
    await page.keyboard.press('Enter');
    const folders = page.getByRole('main').getByRole('listitem');
    await expect(folders).toHaveText(emptyStarterFolders);

    let release = (): void => undefined;
    const released = new Promise<void>((resolve) => (release = resolve));
    let reads = 0;
    await page.route('**/api/v1/spaces/*/folders', async (route) => {
      reads++;
      if (reads === 1) {
        await route.fulfill(firstAnswer);
        return;
      }
      await released;
      await route.continue();
    });
    await page.reload();

    await expect(page.getByRole(role).getByText(message, { exact: true })).toBeVisible();
    await expect(folders).toHaveCount(0);
    await expectNoAccessibilityViolations(page);

    await tabTo(page, page.getByRole('button', { name: 'Réessayer' }));
    await page.keyboard.press('Enter');

    const title = page.getByRole('heading', { level: 2, name: 'Dossiers' });
    await expect(page.getByRole('status').filter({ hasText: 'Chargement des dossiers…' })).toHaveText('Chargement des dossiers…');
    await expect(title).toBeFocused();
    await expectNoAccessibilityViolations(page);
    release();

    await expect(folders).toHaveText(emptyStarterFolders);
    await expect(title).toBeFocused();
    expect(reads).toBe(2);
  });
}
