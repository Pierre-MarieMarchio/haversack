import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import type { Folder } from '../../features/library/models/folder.model';
import {
  LIBRARY_PORT,
  type LibraryPort,
  type ListDocumentsOutcome,
  type ListFoldersOutcome,
} from '../../features/library/ports/library.port';
import { DocumentsStore } from '../../features/library/stores/documents.store';
import { FoldersStore } from '../../features/library/stores/folders.store';
import { NewDocumentStore } from '../../features/library/stores/new-document.store';
import { FolderView } from './folder';

const characters: Folder = { id: 'characters', name: 'Personnages', isUnsorted: false, documentCount: 41 };
const notes: Folder = { id: 'notes', name: 'Notes', isUnsorted: false, documentCount: 1 };
const found: ListFoldersOutcome = { status: 'found', folders: [characters, notes] };
const notFound = "Ce dossier est introuvable. Il n'existe pas, ou vous n'y avez pas accès.";

function pagesOf(folderId: string, page: number) {
  const [totalPages, totalCount] = folderId === 'characters' ? [3, 41] : [1, 1];
  const name = `${folderId}, page ${String(page)}`;
  const documents = page > totalPages ? [] : [{ id: name, title: name }];

  return { status: 'found', documents, page, totalPages, totalCount } as const;
}

function present<T>(value: T | null | undefined, what: string): T {
  if (value === null || value === undefined) {
    throw new Error(`No ${what}`);
  }
  return value;
}

type Holds = (folderId: string, page: number) => ListDocumentsOutcome;

interface Served {
  readonly folders?: ListFoldersOutcome;
  readonly holds?: Holds;
}

async function open(address: string, { folders = found, holds = pagesOf }: Served = {}) {
  const listDocuments = vi.fn<LibraryPort['listDocuments']>((_, folderId, page) => Promise.resolve(holds(folderId, page)));
  const library: Pick<LibraryPort, 'listFolders' | 'listDocuments'> = { listFolders: () => Promise.resolve(folders), listDocuments };
  TestBed.configureTestingModule({
    providers: [
      { provide: LIBRARY_PORT, useValue: library },
      provideRouter([
        {
          path: 'spaces/:spaceId/folders/:folderId',
          component: FolderView,
          providers: [FoldersStore, DocumentsStore, NewDocumentStore],
        },
      ]),
    ],
  });
  const harness = await RouterTestingHarness.create(address);
  const router = TestBed.inject(Router);
  const store = harness.routeDebugElement?.injector.get(FoldersStore);
  const documents = harness.routeDebugElement?.injector.get(DocumentsStore);
  const newDocument = present(harness.routeDebugElement?.injector.get(NewDocumentStore), 'store of the window');
  const page = () => present(harness.routeNativeElement, 'page');

  return {
    harness,
    documents,
    newDocument,
    go: async (url: string) => {
      await harness.navigateByUrl(url);
      await harness.fixture.whenStable();
    },
    listDocuments,
    page,
    address: () => router.url,
    replaced: () => router.lastSuccessfulNavigation()?.extras.replaceUrl === true,
    titles: () => [...page().querySelectorAll('ul[role="list"]:not(nav ul) > li')].map((item) => item.textContent.trim()),
    readFolders: async (spaceId = 'brumes') => {
      await store?.load(spaceId);
      await harness.fixture.whenStable();
    },
  };
}

describe('FolderView', () => {
  it('lists the folder of the address, at its first page', async () => {
    const { listDocuments, titles, readFolders, page } = await open('/spaces/brumes/folders/characters');

    await readFolders();

    expect(listDocuments).toHaveBeenCalledExactlyOnceWith('brumes', 'characters', 1);
    expect(page().querySelector('h2')?.textContent).toBe('Personnages');
    expect(titles()).toEqual(['characters, page 1']);
  });

  it.each([
    ['2', 2],
    ['0', 1],
    ['-1', 1],
    ['1.5', 1],
    ['last', 1],
  ])('reads ?page=%s as the page %i', async (value, asked) => {
    const { listDocuments, readFolders } = await open(`/spaces/brumes/folders/characters?page=${value}`);

    await readFolders();

    expect(listDocuments).toHaveBeenCalledExactlyOnceWith('brumes', 'characters', asked);
  });

  it.each([
    ['while the folders load', found, undefined],
    ['when the folders could not be read', { status: 'unavailable' } as const, 'brumes'],
    ['when the folders are not ready', { status: 'notReady' } as const, 'brumes'],
    ['while the folders held are those of another space', found, 'cendres'],
  ])('shows nothing and asks for no document %s', async (_, folders, readFor) => {
    const { listDocuments, page, readFolders } = await open('/spaces/brumes/folders/characters', { folders });

    if (readFor !== undefined) {
      await readFolders(readFor);
    }

    expect(page().textContent.trim()).toBe('');
    expect(listDocuments).not.toHaveBeenCalled();
  });

  it('says that a folder the space does not have is not found, without asking for its documents', async () => {
    const { listDocuments, page, readFolders } = await open('/spaces/brumes/folders/elsewhere');

    await readFolders();

    expect(page().textContent.trim()).toBe(notFound);
    expect(listDocuments).not.toHaveBeenCalled();
  });

  it.each([
    ['a folder that lists documents', 'characters', pagesOf],
    ['an empty folder', 'notes', (): ListDocumentsOutcome => ({ status: 'found', documents: [], page: 1, totalPages: 0, totalCount: 0 })],
  ])('offers a new document under the name of %s', async (_, folderId, holds) => {
    const { page, readFolders } = await open(`/spaces/brumes/folders/${folderId}`, { holds });

    await readFolders();

    expect(page().querySelector('h2 ~ button')?.textContent.trim()).toBe('Nouveau document');
  });

  it('asks for the window of a new document, with no title, on its button', async () => {
    const { page, newDocument, readFolders } = await open('/spaces/brumes/folders/characters');
    await readFolders();
    const before = newDocument.opening();

    page().querySelector<HTMLButtonElement>('h2 ~ button')?.click();

    expect(newDocument.opening()).not.toBe(before);
    expect(newDocument.initialTitle()).toBe('');
  });

  it('follows the address from one folder to another, without being made again', async () => {
    const { harness, go, titles, page, readFolders } = await open('/spaces/brumes/folders/characters');
    await readFolders();
    const first = harness.routeDebugElement?.componentInstance as unknown;

    await go('/spaces/brumes/folders/notes');

    expect(harness.routeDebugElement?.componentInstance).toBe(first);
    expect(page().querySelector('h2')?.textContent).toBe('Notes');
    expect(titles()).toEqual(['notes, page 1']);
  });

  it('comes back to the first page when the address no longer names one', async () => {
    const { go, listDocuments, titles, readFolders } = await open('/spaces/brumes/folders/characters?page=2');
    await readFolders();

    await go('/spaces/brumes/folders/characters');

    expect(listDocuments).toHaveBeenLastCalledWith('brumes', 'characters', 1);
    expect(titles()).toEqual(['characters, page 1']);
  });

  it('passes to the next page by a link of the folder address, then says which page is there', async () => {
    const { harness, address, titles, page, readFolders } = await open('/spaces/brumes/folders/characters');
    await readFolders();
    const next = present(
      [...page().querySelectorAll('a')].find((link) => link.textContent.trim() === 'Suivante'),
      'link « Suivante »',
    );
    expect(next.getAttribute('href')).toBe('/spaces/brumes/folders/characters?page=2');

    next.click();
    await harness.fixture.whenStable();
    await harness.fixture.whenStable();

    expect(address()).toBe('/spaces/brumes/folders/characters?page=2');
    expect(titles()).toEqual(['characters, page 2']);
    expect(page().querySelector('div[role="status"]')?.textContent).toBe('Page 2 sur 3');
    expect(document.activeElement).toBe(page().querySelector('h2'));
  });

  it('replaces the address of a page too far by that of the last page', async () => {
    const { address, replaced, titles, readFolders } = await open('/spaces/brumes/folders/characters?page=9');

    await readFolders();

    expect(address()).toBe('/spaces/brumes/folders/characters?page=3');
    expect(replaced()).toBe(true);
    expect(titles()).toEqual(['characters, page 3']);
  });

  it('leads to the last page from a page too large for the API, which refuses such a number', async () => {
    const { address, titles, readFolders } = await open('/spaces/brumes/folders/characters?page=99999999999', {
      holds: (folderId, page) => (page < 2 ** 31 ? pagesOf(folderId, page) : { status: 'unavailable' }),
    });

    await readFolders();

    expect(address()).toBe('/spaces/brumes/folders/characters?page=3');
    expect(titles()).toEqual(['characters, page 3']);
  });

  it('leaves no page in the address when the last one is the first', async () => {
    const { address, readFolders } = await open('/spaces/brumes/folders/notes?page=2');

    await readFolders();

    expect(address()).toBe('/spaces/brumes/folders/notes');
  });

  it('does not take the pages of the folder left for those of the folder reached', async () => {
    const { go, address, listDocuments, readFolders } = await open('/spaces/brumes/folders/notes');
    await readFolders();

    await go('/spaces/brumes/folders/characters?page=3');

    expect(address()).toBe('/spaces/brumes/folders/characters?page=3');
    expect(listDocuments).toHaveBeenLastCalledWith('brumes', 'characters', 3);
  });

  // The list answered has three pages, so that a redirect taken for it would change the address.
  it.each([
    ['folder', 'notes', 1],
    ['page', 'characters', 9],
  ])('keeps the address when the list answered is that of another %s', async (_, openFolder, pageAsked) => {
    const opened = `/spaces/brumes/folders/${openFolder}`;
    const { harness, documents, address, readFolders } = await open(opened, {
      holds: (folderId, page) => pagesOf(folderId, folderId === openFolder && page === 1 ? 1 : 9),
    });
    await readFolders();

    await documents?.load('brumes', 'characters', pageAsked);
    await harness.fixture.whenStable();

    expect(documents?.status()).toBe('beyondLast');
    expect(address()).toBe(opened);
  });
});
