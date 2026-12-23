import type { Page } from '@playwright/test';
import { app } from './apps.ts';

/** The four folders of a campaign without a document, each with its count as seen, then as said to a screen reader. */
export const emptyStarterFolders = ['Personnages', 'Joueurs', 'Scénarios', 'Notes'].map(
  (name) => new RegExp(`^${name}\\s*0\\s*aucun document$`),
);

/** The address of the first folder of the next folders the page reads: call it before the step that makes it read them. */
export async function firstFolderAddress(page: Page): Promise<string> {
  const path = /^\/api\/v1\/spaces\/([^/]+)\/folders$/;
  const read = await page.waitForResponse((response) => path.test(new URL(response.url()).pathname));
  const spaceId = path.exec(new URL(read.url()).pathname)?.[1] ?? '';
  const { folders } = (await read.json()) as { folders: { id: string }[] };
  return `${app('App').origin}/spaces/${spaceId}/folders/${folders[0]?.id ?? ''}`;
}
