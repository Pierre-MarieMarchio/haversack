import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { SESSION_PORT, type SessionPort } from './core/session/ports/session.port';
import type { Folder } from './features/library/models/folder.model';
import { LIBRARY_PORT, type LibraryPort, type ListFoldersOutcome } from './features/library/ports/library.port';
import { SPACES_PORT, type SpacesPort } from './features/spaces/ports/spaces.port';
import { FolderView } from './pages/folder/folder';
import { SpaceView } from './pages/space/space';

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
  const library: LibraryPort = { listFolders, listDocuments };
  TestBed.configureTestingModule({
    providers: [
      { provide: SESSION_PORT, useValue: session },
      { provide: SPACES_PORT, useValue: spaces },
      { provide: LIBRARY_PORT, useValue: library },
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

  return {
    settle,
    listFolders,
    listDocuments,
    address: () => router.url,
    spaceView: () => harness.routeDebugElement?.componentInstance as unknown,
    folderView: () => harness.fixture.debugElement.query(By.directive(FolderView)).componentInstance as unknown,
    folderLink: (name: string) =>
      all('a')
        .map((link) => link.nativeElement as HTMLAnchorElement)
        .filter((link) => link.textContent === name),
    heading: () => all('app-document-list h2').map((title) => (title.nativeElement as HTMLElement).textContent),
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
