import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { SESSION_PORT, type SessionPort } from './core/session/ports/session.port';
import type { Folder } from './features/library/models/folder.model';
import {
  LIBRARY_PORT,
  type CreateDocumentOutcome,
  type LibraryPort,
  type ListFoldersOutcome,
} from './features/library/ports/library.port';
import { SEARCH_PORT, type SearchPort } from './features/search/ports/search.port';
import { SPACES_PORT, type SpacesPort } from './features/spaces/ports/spaces.port';
import { DocumentView } from './pages/document/document';
import { FolderView } from './pages/folder/folder';
import { SpaceView } from './pages/space/space';
import { addModalMethods } from '../testing/dialog';

const notes: Folder = { id: 'notes', name: 'Notes', isUnsorted: false, documentCount: 1 };
const players: Folder = { id: 'players', name: 'Joueurs', isUnsorted: false, documentCount: 1 };
const factions: Folder = { id: 'factions', name: 'Factions', isUnsorted: false, documentCount: 1 };

function foldersOf(spaceId: string): Promise<ListFoldersOutcome> {
  return Promise.resolve({ status: 'found', folders: spaceId === 'brumes' ? [notes, players] : [factions] });
}

async function open(address: string) {
  const session: SessionPort = {
    restore: () => Promise.resolve('signedIn'),
    signIn: () => Promise.resolve('signedIn'),
    signOut: () => Promise.resolve(),
    onSignedOut: () => () => undefined,
  };
  // A space answers a task later, as a network does: the view renders without it in between.
  const spaces: Pick<SpacesPort, 'read'> = {
    read: (spaceId) =>
      new Promise((resolve) =>
        setTimeout(() => {
          resolve({ status: 'found', space: { id: spaceId, name: spaceId } });
        }),
      ),
  };
  const listFolders = vi.fn<LibraryPort['listFolders']>(foldersOf);
  const listDocuments = vi.fn<LibraryPort['listDocuments']>((_, folderId) =>
    Promise.resolve({ status: 'found', documents: [{ id: folderId, title: `in ${folderId}` }], page: 1, totalPages: 1, totalCount: 1 }),
  );
  const createDocument = vi.fn<LibraryPort['createDocument']>(() => Promise.resolve({ status: 'created', documentId: 'aria' }));
  const readDocument = vi.fn<LibraryPort['readDocument']>((_, documentId) =>
    Promise.resolve({
      status: 'found',
      document: { id: documentId, folderId: 'notes', title: 'Aria', content: { format: 1, blocks: [] } },
      version: '"1"',
    }),
  );
  const saveContent: LibraryPort['saveContent'] = () => Promise.resolve({ status: 'failed' });
  const saveTitle: LibraryPort['saveTitle'] = () => Promise.resolve({ status: 'failed' });
  const library: LibraryPort = { listFolders, listDocuments, createDocument, readDocument, saveContent, saveTitle };
  const search: SearchPort = { searchTitles: () => Promise.resolve({ status: 'failed' }) };
  TestBed.configureTestingModule({
    providers: [
      { provide: SESSION_PORT, useValue: session },
      { provide: SPACES_PORT, useValue: spaces },
      { provide: LIBRARY_PORT, useValue: library },
      { provide: SEARCH_PORT, useValue: search },
      provideRouter(routes),
    ],
  });
  const harness = await RouterTestingHarness.create(address);
  const settle = async () => {
    await harness.fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve));
    await harness.fixture.whenStable();
  };
  await settle();
  const router = TestBed.inject(Router);
  const all = (selector: string) => harness.fixture.debugElement.queryAll(By.css(selector));

  const root = () => harness.fixture.nativeElement as HTMLElement;
  const click = async (selector: string, text: string) => {
    const found = [...root().querySelectorAll<HTMLElement>(selector)].find((element) => element.textContent.trim() === text);
    if (found === undefined) {
      throw new Error(`No ${selector} « ${text} »`);
    }
    found.click();
    await settle();
  };

  return {
    settle,
    click,
    listFolders,
    listDocuments,
    createDocument,
    readDocument,
    root,
    documentView: () => harness.routeDebugElement?.componentInstance as unknown,
    windowIsOpen: () => root().querySelector('dialog')?.open,
    send: async (title: string) => {
      await click('button', 'Nouveau document');
      const field = root().querySelector<HTMLInputElement>('dialog input');
      if (field === null) {
        throw new Error('No title field');
      }
      field.value = title;
      field.dispatchEvent(new Event('input'));
      await click('button', 'Créer');
    },
    holdCreation: () => {
      let answer: (outcome: CreateDocumentOutcome) => void = () => undefined;
      createDocument.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
      return async () => {
        answer({ status: 'created', documentId: 'aria' });
        await settle();
      };
    },
    address: () => router.url,
    replaced: () => router.lastSuccessfulNavigation()?.extras.replaceUrl === true,
    spaceView: () => harness.routeDebugElement?.componentInstance as unknown,
    folderView: () => harness.fixture.debugElement.query(By.directive(FolderView)).componentInstance as unknown,
    folderLink: (name: string) =>
      all('a')
        .map((link) => link.nativeElement as HTMLAnchorElement)
        .filter((link) => link.textContent === name),
    heading: () => all('app-document-list > h2').map((title) => (title.nativeElement as HTMLElement).textContent),
    titles: () => all('app-document-list [uiCard]').map((card) => (card.nativeElement as HTMLElement).textContent),
    go: async (url: string) => {
      await harness.navigateByUrl(url);
      await settle();
    },
  };
}

describe('a folder opened in the view of its space', () => {
  it('lists the documents of the first folder for a bare address', async () => {
    const { address, spaceView, listDocuments, heading, titles } = await open('/spaces/brumes');

    expect(address()).toBe('/spaces/brumes/folders/notes');
    expect(spaceView()).toBeInstanceOf(SpaceView);
    expect(listDocuments).toHaveBeenCalledExactlyOnceWith('brumes', 'notes', 1);
    expect(heading()).toEqual(['Notes']);
    expect(titles()).toEqual(['in notes']);
  });

  it('passes to another folder without making either screen again, the focus left on the link chosen', async () => {
    const { settle, address, spaceView, folderView, folderLink, listFolders, listDocuments, heading } =
      await open('/spaces/brumes');
    const [first, documents] = [spaceView(), folderView()];
    const [link] = folderLink('Joueurs');

    link.focus();
    link.click();
    await settle();

    expect(address()).toBe('/spaces/brumes/folders/players');
    expect(spaceView()).toBe(first);
    expect(folderView()).toBe(documents);
    expect(listFolders).toHaveBeenCalledOnce();
    expect(listDocuments).toHaveBeenLastCalledWith('brumes', 'players', 1);
    expect(heading()).toEqual(['Joueurs']);
    expect(document.activeElement).toBe(link);
  });

  it('passes to a folder of another space without making either screen again, or asking across the two', async () => {
    const { go, spaceView, folderView, listDocuments, heading, titles } = await open('/spaces/brumes/folders/notes');
    const [first, documents] = [spaceView(), folderView()];

    await go('/spaces/cendres/folders/factions');

    expect(spaceView()).toBe(first);
    expect(folderView()).toBe(documents);
    expect(listDocuments.mock.calls).toEqual([
      ['brumes', 'notes', 1],
      ['cendres', 'factions', 1],
    ]);
    expect(heading()).toEqual(['Factions']);
    expect(titles()).toEqual(['in factions']);
  });
});

describe('a document created and read from the folder opened', () => {
  beforeAll(addModalMethods);

  afterEach(() => {
    vi.restoreAllMocks();
  });

  // The native element focuses the first element of the window that can take it, and gives the focus back on closing:
  // only a browser does either, so this holds what it starts from.
  it('opens the window from the focused button, the title first in it, and keeps the button to come back to', async () => {
    const atOpening: (Element | null)[] = [];
    vi.spyOn(HTMLDialogElement.prototype, 'showModal').mockImplementation(function (this: HTMLDialogElement) {
      atOpening.push(document.activeElement, this.querySelector('input, button, select, textarea, a[href], [tabindex]'));
      this.open = true;
    });
    const { root, click, windowIsOpen } = await open('/spaces/brumes/folders/notes');
    const button = root().querySelector<HTMLButtonElement>('app-document-list > button');

    button?.focus();
    await click('button', 'Nouveau document');

    expect(atOpening).toEqual([button, root().querySelector('dialog input')]);

    await click('button', 'Annuler');

    expect(windowIsOpen()).toBe(false);
    expect(button?.isConnected).toBe(true);
  });

  it('opens the new document at its own address, then comes back to the first page of its folder', async () => {
    const { address, replaced, documentView, send, click, listFolders, listDocuments, createDocument } = await open(
      '/spaces/brumes/folders/notes',
    );

    await send('Aria');

    expect(createDocument).toHaveBeenCalledExactlyOnceWith('brumes', 'notes', 'Aria', expect.any(String));
    expect(address()).toBe('/spaces/brumes/documents/aria');
    expect(replaced()).toBe(false);
    expect(documentView()).toBeInstanceOf(DocumentView);
    expect(document.querySelector('main h1')?.textContent).toBe('Aria');

    await click('a', 'Retour au dossier');

    expect(address()).toBe('/spaces/brumes/folders/notes');
    expect(listFolders).toHaveBeenCalledTimes(2);
    expect(listDocuments).toHaveBeenCalledTimes(2);
  });

  it('opens a document from its title, then comes back to the page left', async () => {
    const { address, click, listDocuments } = await open('/spaces/brumes/folders/notes?page=2');
    listDocuments.mockResolvedValue({ status: 'found', documents: [], page: 2, totalPages: 2, totalCount: 21 });

    await click('app-document-list li a', 'in notes');
    expect(address()).toBe('/spaces/brumes/documents/notes');

    await click('a', 'Retour au dossier');

    expect(address()).toBe('/spaces/brumes/folders/notes?page=2');
  });

  it('opens nothing once the window closed, and reads the folder and the counts again without emptying the screen', async () => {
    const { address, send, click, holdCreation, listFolders, listDocuments, folderLink } = await open(
      '/spaces/brumes/folders/notes',
    );
    const answer = holdCreation();
    await send('Aria');
    await click('button', 'Annuler');
    const [link] = folderLink('Joueurs');
    listFolders.mockReturnValueOnce(new Promise(() => undefined));

    await answer();

    expect(address()).toBe('/spaces/brumes/folders/notes');
    expect(listDocuments.mock.calls).toEqual([
      ['brumes', 'notes', 1],
      ['brumes', 'notes', 1],
    ]);
    expect(listFolders.mock.calls).toEqual([['brumes'], ['brumes']]);
    expect(folderLink('Joueurs')[0]).toBe(link);
  });

  it('opens nothing once another folder is open, closes the window and reads the counts again', async () => {
    const { address, go, send, holdCreation, windowIsOpen, listFolders, listDocuments } = await open(
      '/spaces/brumes/folders/notes',
    );
    const answer = holdCreation();
    await send('Aria');
    await go('/spaces/brumes/folders/players');

    await answer();

    expect(address()).toBe('/spaces/brumes/folders/players');
    expect(windowIsOpen()).toBe(false);
    expect(listFolders).toHaveBeenCalledTimes(2);
    expect(listDocuments.mock.calls).toEqual([
      ['brumes', 'notes', 1],
      ['brumes', 'players', 1],
    ]);
  });

  it('does nothing of an answer that comes once the folder is left', async () => {
    const { address, go, send, holdCreation, listFolders, listDocuments } = await open('/spaces/brumes/folders/notes');
    const answer = holdCreation();
    await send('Aria');
    await go('/spaces/brumes/documents/brom');

    await answer();

    expect(address()).toBe('/spaces/brumes/documents/brom');
    expect(listFolders).toHaveBeenCalledOnce();
    expect(listDocuments).toHaveBeenCalledOnce();
  });
});

describe('the folders asked for from a document', () => {
  it('opens the folder of the document, the focus on « Dossiers »', async () => {
    const { address, click, root, settle } = await open('/spaces/brumes/documents/aria');
    const bar = root().querySelector<HTMLInputElement>('input[type="search"]');
    if (bar === null) {
      throw new Error('No search bar');
    }
    bar.value = 'ar';
    bar.dispatchEvent(new Event('input'));
    bar.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
    await settle();

    await click('button', 'Ouvrir les dossiers');

    expect(address()).toBe('/spaces/brumes/folders/notes');
    expect(document.activeElement).toBe(root().querySelector('app-folder-list h2'));
    expect(document.activeElement?.textContent).toBe('Dossiers');
  });
});
