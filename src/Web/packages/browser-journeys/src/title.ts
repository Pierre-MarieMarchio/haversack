import { expect, type Locator, type Page, type Request, type Response } from '@playwright/test';

export const titleField = (page: Page): Locator => page.getByRole('textbox', { name: 'Titre', exact: true });

/** The title of a document's screen, named by what the server keeps, whatever its field holds. */
export const savedTitle = (page: Page, name: string): Locator => page.getByRole('heading', { level: 1, name, exact: true });

export const isRename = (request: Request): boolean =>
  request.method() === 'PATCH' && /\/documents\/[^/]+$/.test(new URL(request.url()).pathname);

/** Call it before the step that sends: it answers the next change of a title. */
export function nextRename(page: Page): Promise<Response> {
  return page.waitForResponse((response) => isRename(response.request()));
}

/** The titles sent from then on, read from an interception: Chromium does not always give a request's body to a listener. */
export async function watchTitlesSent(page: Page): Promise<readonly string[]> {
  const sent: string[] = [];
  await page.route('**/api/v1/spaces/*/documents/*', (route) => {
    if (isRename(route.request())) sent.push((route.request().postDataJSON() as { title: string }).title);
    return route.fallback();
  });
  return sent;
}

// From the text, the bar of the formatting and the search stand between it and the title.
export async function backToTitle(page: Page): Promise<void> {
  await page.keyboard.press('Shift+Tab');
  await page.keyboard.press('Shift+Tab');
  await page.keyboard.press('Shift+Tab');
  await expect(titleField(page)).toBeFocused();
}

/** Called with the focus in the field of the title. */
export async function replaceTitle(page: Page, title: string): Promise<void> {
  await page.keyboard.press('ControlOrMeta+a');
  await page.keyboard.insertText(title);
}
