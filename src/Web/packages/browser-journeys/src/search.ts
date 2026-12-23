import { expect, type Locator, type Page } from '@playwright/test';

/** Part of every text searched here, and of no address: a log that kept a search is found by this one word. */
export const searchedText = 'zarkhovine';

export function searchBar(page: Page): Locator {
  return page.getByRole('searchbox', { name: 'Rechercher un titre' });
}

export function searchZone(page: Page): Locator {
  return page.getByRole('region', { name: 'Résultats de la recherche' });
}

export interface SearchWatch {
  /** The bodies of the searches sent, in order. */
  readonly sent: readonly string[];
  /** Fails when an address held the searched text, or when no search carrying it was seen at all. */
  expectTextInNoAddress(): void;
}

/** Call it before the first search, and after any other route of the search, which this one passes on to. */
export async function watchSearches(page: Page): Promise<SearchWatch> {
  const sent: string[] = [];
  const addresses: string[] = [];
  page.on('request', (request) => addresses.push(request.url()));
  page.on('framenavigated', (frame) => addresses.push(frame.url()));
  // Read from an interception: Chromium does not always give a request's body to a listener.
  await page.route('**/api/v1/spaces/*/search*', (route) => {
    sent.push(route.request().postData() ?? '');
    return route.fallback();
  });

  return {
    sent,
    expectTextInNoAddress: () => {
      const holding = [...addresses, page.url()].filter((address) => decodeURIComponent(address).toLowerCase().includes(searchedText));
      expect(holding, 'addresses holding the searched text').toEqual([]);
      expect(sent, 'no search carrying the text was seen').toContainEqual(expect.stringContaining(searchedText));
    },
  };
}
