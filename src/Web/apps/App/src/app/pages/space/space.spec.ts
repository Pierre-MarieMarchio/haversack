import { Location } from '@angular/common';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SESSION_PORT, type SessionPort } from '../../core/session/ports/session.port';
import { SessionStore } from '../../core/session/stores/session.store';
import type { Folder as LibraryFolder } from '../../features/library/models/folder.model';
import {
  LIBRARY_PORT,
  type CreateDocumentOutcome,
  type LibraryPort,
  type ListFoldersOutcome,
} from '../../features/library/ports/library.port';
import { DocumentsStore } from '../../features/library/stores/documents.store';
import { NewDocumentStore } from '../../features/library/stores/new-document.store';
import { SEARCH_PORT, type SearchOutcome, type SearchPort } from '../../features/search/ports/search.port';
import { SPACES_PORT, type ReadSpaceOutcome, type SpacesPort } from '../../features/spaces/ports/spaces.port';
import { SpaceView } from './space';
import { addModalMethods } from '../../../testing/dialog';

@Component({ template: '' })
class Main {}

// The screen of a folder is a neighbour page: app.folder-routes.spec.ts plays the two together.
@Component({ template: '' })
class Folder {}

const found: ReadSpaceOutcome = { status: 'found', space: { id: 'brumes', name: 'Les Brumes' } };
const oneFound: SearchOutcome = {
  status: 'found',
  results: [{ id: 'aria', title: 'Aria', lastChangedAt: '2026-12-22T10:00:00Z' }],
  totalCount: 1,
};
const waiting = 'Chargement de la campagne…';
const notFound = "Cette campagne est introuvable. Elle n'existe pas, ou vous n'y avez pas accès.";
const failure = "Haversack ne répond pas pour l'instant. Réessayez dans un instant.";
const links = [
  ['Profil', '/profile'],
  ['Retour au tableau de bord', '/'],
];

function present<T>(value: T | null | undefined, what: string): T {
  if (value === null || value === undefined) {
    throw new Error(`No ${what}`);
  }
  return value;
}

// The unsorted folder comes first here, unlike in the API, so that an empty one it hides cannot pass for the first shown.
const unsorted: LibraryFolder = { id: 'unsorted', name: 'Non classés', isUnsorted: true, documentCount: 0 };
const notes: LibraryFolder = { id: 'notes', name: 'Notes', isUnsorted: false, documentCount: 1 };
const players: LibraryFolder = { id: 'players', name: 'Joueurs', isUnsorted: false, documentCount: 0 };
const factions: LibraryFolder = { id: 'factions', name: 'Factions', isUnsorted: false, documentCount: 0 };

function foldersOf(spaceId: string): Promise<ListFoldersOutcome> {
  return Promise.resolve({ status: 'found', folders: spaceId === 'brumes' ? [unsorted, notes, players] : [factions] });
}

async function open(...answers: (ReadSpaceOutcome | Promise<ReadSpaceOutcome>)[]) {
  return openAt('/spaces/brumes', foldersOf, ...answers);
}

// Holds the navigation to « /elsewhere » under way until a test lets it through.
let letLeave: () => void = () => undefined;
let leaving: Promise<boolean> = Promise.resolve(true);

async function openAt(
  address: string | undefined,
  folders: LibraryPort['listFolders'],
  ...answers: (ReadSpaceOutcome | Promise<ReadSpaceOutcome>)[]
) {
  const read = vi.fn<SpacesPort['read']>();
  for (const answer of answers) {
    read.mockReturnValueOnce(Promise.resolve(answer));
  }
  const session: SessionPort = {
    restore: () => Promise.resolve('signedIn'),
    signIn: () => Promise.resolve('signedIn'),
    signOut: () => Promise.resolve(),
    onSignedOut: () => () => undefined,
  };
  const spaces: Pick<SpacesPort, 'read'> = { read };
  const listFolders = vi.fn<LibraryPort['listFolders']>(folders);
  const listDocuments = vi.fn<LibraryPort['listDocuments']>((_, __, page) =>
    Promise.resolve({ status: 'found', documents: [], page, totalPages: 3, totalCount: 41 }),
  );
  const createDocument = vi.fn<LibraryPort['createDocument']>(() => Promise.resolve({ status: 'created', documentId: 'aria' }));
  const library: Pick<LibraryPort, 'listFolders' | 'listDocuments' | 'createDocument'> = {
    listFolders,
    listDocuments,
    createDocument,
  };
  const searchTitles = vi.fn<SearchPort['searchTitles']>(() => Promise.resolve(oneFound));
  TestBed.configureTestingModule({
    providers: [
      { provide: SESSION_PORT, useValue: session },
      { provide: SPACES_PORT, useValue: spaces },
      { provide: LIBRARY_PORT, useValue: library },
      { provide: SEARCH_PORT, useValue: { searchTitles } },
      provideRouter([
        { path: '', pathMatch: 'full', component: Main },
        { path: 'elsewhere', component: Main, canActivate: [() => leaving] },
        { path: 'spaces/:spaceId', component: SpaceView, children: [{ path: 'folders/:folderId', component: Folder }] },
        { path: 'spaces/:spaceId/documents/:documentId', component: Main },
      ]),
    ],
  });
  await TestBed.inject(SessionStore).restore();

  const harness = await RouterTestingHarness.create(address);
  await harness.fixture.whenStable();
  const router = TestBed.inject(Router);
  const page = () => present(harness.routeNativeElement, 'page');

  return {
    read,
    listFolders,
    listDocuments,
    createDocument,
    searchTitles,
    harness,
    page,
    go: async (url: string) => {
      await harness.navigateByUrl(url);
      await harness.fixture.whenStable();
    },
    address: () => router.url,
    replaced: () => router.lastSuccessfulNavigation()?.extras.replaceUrl === true,
    title: () => page().querySelector('main h1')?.textContent,
    links: () =>
      [...page().querySelectorAll('a')]
        .filter((link) => link.closest('li') === null)
        .map((link) => [link.textContent, link.getAttribute('href')]),
    content: () =>
      [...(page().querySelector('main')?.children ?? [])]
        .filter((child) => child.tagName !== 'ROUTER-OUTLET')
        .map((child) => child.textContent.trim()),
  };
}

describe('SpaceView', () => {
  it.each([
    ['while it loads', new Promise<ReadSpaceOutcome>(() => undefined), 'Haversack', true],
    ['once open', found, 'Les Brumes', false],
    ['when not found', { status: 'notFound' } as const, 'Haversack', true],
    ['when the reading failed', { status: 'unavailable' } as const, 'Haversack', true],
  ])('has one title, %s', async (_, answer, text, isHidden) => {
    const { page } = await open(answer);

    const titles = [...page().querySelectorAll('h1')].map((title) => [
      title.textContent,
      title.classList.contains('hidden-from-sight'),
    ]);
    expect(titles).toEqual([[text, isHidden]]);
  });

  it('says that the campaign is loading until the answer comes', async () => {
    const { content, links: shownLinks } = await open(new Promise<ReadSpaceOutcome>(() => undefined));

    expect(content()).toEqual(['Retour au tableau de bord', 'Haversack', waiting]);
    expect(shownLinks()).toEqual(links);
  });

  it('shows the name of the space as its title, then its folders', async () => {
    const { read, listFolders, page, title, links: shownLinks } = await open(found);

    expect(read).toHaveBeenCalledExactlyOnceWith('brumes');
    expect(listFolders).toHaveBeenCalledExactlyOnceWith('brumes');
    expect(title()).toBe('Les Brumes');
    expect([...page().querySelectorAll('li a')].map((link) => link.textContent)).toEqual(['Notes', 'Joueurs']);
    expect(shownLinks()).toEqual(links);
  });

  it('replaces a bare address by that of the first folder shown, once the folders are there', async () => {
    const { address, replaced, page } = await open(found);

    expect(address()).toBe('/spaces/brumes/folders/notes');
    expect(replaced()).toBe(true);
    expect([...page().querySelectorAll('[aria-current="page"]')].map((link) => link.textContent)).toEqual(['Notes']);
  });

  it.each([
    ['while the folders load', () => new Promise<ListFoldersOutcome>(() => undefined)],
    ['when they could not be read', () => Promise.resolve({ status: 'unavailable' } as const)],
  ])('keeps the bare address %s', async (_, folders) => {
    const { address, page } = await openAt('/spaces/brumes', folders, found);

    expect(address()).toBe('/spaces/brumes');
    expect(page().querySelectorAll('[role="alert"], ui-loading')).toHaveLength(1);
  });

  it('leaves a navigation under way alone when the folders arrive during it', async () => {
    let answer: (outcome: ListFoldersOutcome) => void = () => undefined;
    const held = new Promise<ListFoldersOutcome>((resolve) => (answer = resolve));
    leaving = new Promise((resolve) => {
      letLeave = () => {
        resolve(true);
      };
    });
    const { harness, address } = await openAt('/spaces/brumes', () => held, found);

    const navigation = TestBed.inject(Router).navigateByUrl('/elsewhere');
    answer({ status: 'found', folders: [notes] });
    await held;
    TestBed.tick();
    letLeave();
    await navigation;
    await harness.fixture.whenStable();

    expect(address()).toBe('/elsewhere');
  });

  it.each(['players', 'elsewhere'])('keeps the folder the address names, here %s', async (folderId) => {
    const { address } = await openAt(`/spaces/brumes/folders/${folderId}`, foldersOf, found);

    expect(address()).toBe(`/spaces/brumes/folders/${folderId}`);
  });

  it('replaces the address again when it comes back to the bare one', async () => {
    const { go, address } = await openAt('/spaces/brumes/folders/players', foldersOf, found);

    await go('/spaces/brumes');

    expect(address()).toBe('/spaces/brumes/folders/notes');
  });

  it.each([
    ['while it loads', new Promise<ReadSpaceOutcome>(() => undefined)],
    ['when not found', { status: 'notFound' } as const],
    ['when the reading failed', { status: 'unavailable' } as const],
  ])('does not ask for the folders of a space %s', async (_, answer) => {
    const { listFolders } = await open(answer);

    expect(listFolders).not.toHaveBeenCalled();
  });

  it('says that the campaign is not found, with nothing to try again', async () => {
    const { page, content, links: shownLinks } = await open({ status: 'notFound' });

    expect(content()).toEqual(['Retour au tableau de bord', 'Haversack', notFound]);
    expect(page().querySelector('button')).toBeNull();
    expect(shownLinks()).toEqual(links);
  });

  it('says that the reading failed, and opens the same space on the next try', async () => {
    const { read, harness, page, title, links: shownLinks } = await open({ status: 'unavailable' }, found);

    expect(page().querySelector('[role="alert"] span')?.textContent).toBe(failure);
    expect(page().querySelector('[role="alert"] button')?.textContent).toBe('Réessayer');
    expect(shownLinks()).toEqual(links);

    page().querySelector('button')?.click();
    await harness.fixture.whenStable();

    expect(read.mock.calls).toEqual([['brumes'], ['brumes']]);
    expect(title()).toBe('Les Brumes');
    expect(page().querySelector('[role="alert"]')).toBeNull();
  });

  it('opens the second space when the address passes from one to another, and retries that one', async () => {
    const cendres: ReadSpaceOutcome = { status: 'found', space: { id: 'cendres', name: 'Les Cendres' } };
    const { read, listFolders, harness, page, title } = await open(found, { status: 'unavailable' }, cendres);
    const first = harness.routeDebugElement?.componentInstance as unknown;

    await harness.navigateByUrl('/spaces/cendres');

    expect(harness.routeDebugElement?.componentInstance).toBe(first);
    expect(read).toHaveBeenLastCalledWith('cendres');
    expect(title()).toBe('Haversack');

    page().querySelector('button')?.click();
    await harness.fixture.whenStable();

    expect(read.mock.calls).toEqual([['brumes'], ['cendres'], ['cendres']]);
    expect(listFolders.mock.calls).toEqual([['brumes'], ['cendres']]);
    expect(title()).toBe('Les Cendres');
  });

  it('opens the first folder of the space reached, never one of the space left, and is not made again', async () => {
    const cendres: ReadSpaceOutcome = { status: 'found', space: { id: 'cendres', name: 'Les Cendres' } };
    const { harness, go, address } = await open(found, cendres);
    const first = harness.routeDebugElement?.componentInstance as unknown;

    await go('/spaces/cendres');

    expect(address()).toBe('/spaces/cendres/folders/factions');
    expect(harness.routeDebugElement?.componentInstance).toBe(first);
  });
});

describe('a document created from the view of its space', () => {
  beforeAll(addModalMethods);

  async function openNotes() {
    const view = await openAt('/spaces/brumes/folders/notes', foldersOf, found);
    const { harness, page } = view;
    const injector = present(harness.routeDebugElement, 'view').injector;
    const settle = () => harness.fixture.whenStable();
    const press = async (text: string) => {
      present(
        [...page().querySelectorAll('button')].find((button) => button.textContent.trim() === text),
        `button « ${text} »`,
      ).click();
      await settle();
    };

    return {
      ...view,
      press,
      dialog: () => page().querySelector('dialog'),
      list: async (folderId: string, pageAsked = 1) => {
        await injector.get(DocumentsStore).load('brumes', folderId, pageAsked);
        await settle();
      },
      ask: async (title: string) => {
        injector.get(NewDocumentStore).open(title);
        await settle();
      },
      holdCreation: () => {
        let answer: (outcome: CreateDocumentOutcome) => void = () => undefined;
        view.createDocument.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
        return async () => {
          answer({ status: 'created', documentId: 'aria' });
          await settle();
        };
      },
    };
  }

  it('offers its window for the folder the address names, under its name', async () => {
    const { ask, dialog } = await openNotes();

    await ask('Aria');

    expect(dialog()?.open).toBe(true);
    expect(dialog()?.querySelector('p')?.textContent).toBe('Dans le dossier Notes.');
  });

  it('offers no window at the address of an unknown folder, and offers it again on the way back', async () => {
    const { go, list, dialog } = await openNotes();
    await list('notes');

    await go('/spaces/brumes/folders/elsewhere');
    expect(dialog()).toBeNull();

    await go('/spaces/brumes/folders/notes');
    expect(dialog()).not.toBeNull();
  });

  // The folders of the space left stay in the store until those of the space reached are asked for: a window made for
  // one of them would be gone again before the screen is stable, so every node added is looked at.
  it('never makes a window for a folder of the space left', async () => {
    const cendres: ReadSpaceOutcome = { status: 'found', space: { id: 'cendres', name: 'Les Cendres' } };
    const { go, list, page, dialog, read, harness } = await openNotes();
    await list('notes');
    let answer: (outcome: ReadSpaceOutcome) => void = () => undefined;
    read.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    await go('/spaces/cendres/folders/notes');
    const added: Node[] = [];
    const observer = new MutationObserver((records) => {
      added.push(...records.flatMap((record) => [...record.addedNodes]));
    });
    observer.observe(page(), { childList: true, subtree: true });

    answer(cendres);
    await new Promise((resolve) => setTimeout(resolve));
    await harness.fixture.whenStable();
    observer.disconnect();

    expect(page().querySelector('main h1')?.textContent).toBe('Les Cendres');
    expect(added.map((node) => node.nodeName)).not.toContain('APP-NEW-DOCUMENT');
    expect(dialog()).toBeNull();
  });

  it('opens the awaited document of the folder open', async () => {
    const { list, ask, press, createDocument, address } = await openNotes();
    await list('notes');
    await ask('Aria');

    await press('Créer');

    expect(createDocument).toHaveBeenCalledExactlyOnceWith('brumes', 'notes', 'Aria', expect.any(String));
    expect(address()).toBe('/spaces/brumes/documents/aria');
  });

  it('reads the page shown and the counts again for a document no longer awaited', async () => {
    const { list, ask, press, holdCreation, listDocuments, listFolders, address } = await openNotes();
    await list('notes', 2);
    await ask('Aria');
    const answer = holdCreation();
    await press('Créer');
    await press('Annuler');

    await answer();

    expect(address()).toBe('/spaces/brumes/folders/notes');
    expect(listDocuments.mock.calls).toEqual([
      ['brumes', 'notes', 2],
      ['brumes', 'notes', 2],
    ]);
    expect(listFolders).toHaveBeenCalledTimes(2);
  });

  it('reads the counts alone once the address names another folder', async () => {
    const { go, list, ask, press, holdCreation, listDocuments, listFolders, address } = await openNotes();
    await list('notes');
    await ask('Aria');
    const answer = holdCreation();
    await press('Créer');
    await go('/spaces/brumes/folders/players');

    await answer();

    expect(address()).toBe('/spaces/brumes/folders/players');
    expect(listDocuments.mock.calls).toEqual([['brumes', 'notes', 1]]);
    expect(listFolders).toHaveBeenCalledTimes(2);
  });
});

describe('a search from the view of its space', () => {
  beforeAll(addModalMethods);

  async function openSearch(address = '/spaces/brumes/folders/notes', ...answers: ReadSpaceOutcome[]) {
    const view = await openAt(address, foldersOf, ...(answers.length > 0 ? answers : [found]));
    const { harness, page } = view;
    document.body.append(harness.fixture.nativeElement as HTMLElement);
    const settle = () => harness.fixture.whenStable();
    const bar = () => page().querySelector<HTMLInputElement>('input[type="search"]');

    return {
      ...view,
      settle,
      bar,
      zone: () => page().querySelector('section'),
      isWide: () => page().querySelector('app-frame')?.classList.contains('wide'),
      search: async (text: string) => {
        const input = present(bar(), 'bar');
        input.value = text;
        input.dispatchEvent(new Event('input'));
        input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
        await settle();
      },
      press: async (text: string) => {
        present(
          [...page().querySelectorAll('button')].find((button) => button.textContent.trim() === text),
          `button « ${text} »`,
        ).click();
        await settle();
      },
    };
  }

  it('offers the search once the space is read, and searches that space', async () => {
    let answer: (outcome: ReadSpaceOutcome) => void = () => undefined;
    const held = new Promise<ReadSpaceOutcome>((resolve) => (answer = resolve));
    const view = await openAt('/spaces/brumes', foldersOf, held);
    expect(view.page().querySelector('input[type="search"]')).toBeNull();

    answer(found);
    await held;
    await view.harness.fixture.whenStable();

    expect(view.page().querySelector('input[type="search"]')).not.toBeNull();
    expect(view.searchTitles).not.toHaveBeenCalled();
  });

  it('puts the bar and the zone before the folders and the documents', async () => {
    const { page, search, searchTitles } = await openSearch();

    await search('ar');

    expect(searchTitles).toHaveBeenCalledExactlyOnceWith('brumes', 'ar');
    const order = [...page().querySelectorAll('h1, input[type="search"], section, app-folder-list')];
    expect(order.map((element) => element.tagName)).toEqual(['H1', 'INPUT', 'SECTION', 'APP-FOLDER-LIST']);
  });

  it('opens the document of the result chosen', async () => {
    const { page, settle, search, address } = await openSearch();
    await search('ar');

    present(page().querySelector<HTMLElement>('section li a'), 'result').click();
    await settle();

    expect(address()).toBe('/spaces/brumes/documents/aria');
  });

  it('opens the window of a new document of the title searched, in the folder open', async () => {
    const { page, search, press, searchTitles, createDocument } = await openSearch();
    searchTitles.mockResolvedValueOnce({ status: 'found', results: [], totalCount: 0 });
    await search('drakon');

    await press('Créer « drakon »');

    const dialog = present(page().querySelector('dialog'), 'window');
    expect(dialog.open).toBe(true);
    expect(dialog.querySelector('p')?.textContent).toBe('Dans le dossier Notes.');
    expect(dialog.querySelector('input')?.value).toBe('drakon');
    await press('Créer');
    expect(createDocument).toHaveBeenCalledExactlyOnceWith('brumes', 'notes', 'drakon', expect.any(String));
  });

  it('offers no creation while the address names no folder of the space', async () => {
    const { page, search, searchTitles } = await openSearch('/spaces/brumes/folders/elsewhere');
    searchTitles.mockResolvedValueOnce({ status: 'found', results: [], totalCount: 0 });

    await search('drakon');

    expect(page().querySelector('ui-empty-state .explanation')?.textContent.trim()).toBe('Modifiez votre saisie.');
    expect(page().querySelector('ui-empty-state button')).toBeNull();
  });

  it('closes the zone and puts the focus on the folders when asked to open them', async () => {
    const { page, zone, search, press, searchTitles } = await openSearch();
    searchTitles.mockResolvedValueOnce({ status: 'failed' });
    await search('ar');

    await press('Ouvrir les dossiers');

    expect(zone()).toBeNull();
    expect(document.activeElement).toBe(page().querySelector('app-folder-list h2'));
    expect(document.activeElement?.textContent).toBe('Dossiers');
  });

  it('keeps its frame wide, with the zone closed or open, so that opening it moves nothing', async () => {
    const { isWide, search, press } = await openSearch();
    expect(isWide()).toBe(true);

    await search('ar');
    expect(isWide()).toBe(true);
    await press('Fermer');

    expect(isWide()).toBe(true);
  });

  it.each([
    ['while it loads', new Promise<ReadSpaceOutcome>(() => undefined)],
    ['when not found', { status: 'notFound' } as const],
  ])('keeps its frame wide over a campaign %s', async (_, answer) => {
    const { page } = await open(answer);

    expect(page().querySelector('app-frame')?.classList.contains('wide')).toBe(true);
  });

  it('keeps neither the text nor the results of the space left', async () => {
    const cendres: ReadSpaceOutcome = { status: 'found', space: { id: 'cendres', name: 'Les Cendres' } };
    const { go, bar, zone, search, searchTitles } = await openSearch('/spaces/brumes/folders/notes', found, cendres);
    await search('ar');

    await go('/spaces/cendres');

    expect(bar()?.value).toBe('');
    expect(zone()).toBeNull();
    await search('ar');
    expect(searchTitles).toHaveBeenLastCalledWith('cendres', 'ar');
  });

  it('keeps no zone over a campaign that is not found', async () => {
    const { go, bar, zone, search } = await openSearch('/spaces/brumes/folders/notes', found, { status: 'notFound' });
    await search('ar');

    await go('/spaces/cendres');

    expect(bar()).toBeNull();
    expect(zone()).toBeNull();
  });

  // The window is closed while its document is being created: the screen stays, on a search that found nothing.
  async function createUnawaited() {
    const view = await openSearch();
    view.searchTitles.mockResolvedValueOnce({ status: 'found', results: [], totalCount: 0 });
    let answer: (outcome: CreateDocumentOutcome) => void = () => undefined;
    view.createDocument.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    await view.search('drakon');
    await view.press('Créer « drakon »');
    await view.press('Créer');
    await view.press('Annuler');
    // The window of a browser gives the focus back to what opened it, which jsdom does not.
    present(
      [...view.page().querySelectorAll('button')].find((button) => button.textContent.trim() === 'Créer « drakon »'),
      'button « Créer »',
    ).focus();

    return {
      ...view,
      finishCreation: async () => {
        answer({ status: 'created', documentId: 'aria' });
        await new Promise((resolve) => setTimeout(resolve));
        await view.settle();
      },
    };
  }

  it('asks again for the search shown once a document no longer awaited is created', async () => {
    const { page, finishCreation, searchTitles, address } = await createUnawaited();

    await finishCreation();

    expect(searchTitles.mock.calls).toEqual([
      ['brumes', 'drakon'],
      ['brumes', 'drakon'],
    ]);
    expect(page().querySelector('ui-empty-state button')).toBeNull();
    expect(page().querySelector('section li a')?.textContent).toBe('Aria');
    expect(document.activeElement).toBe(page().querySelector('section h2'));
    expect(address()).toBe('/spaces/brumes/folders/notes');
  });

  it('sends that search on the next Enter when the zone was closed before the document was created', async () => {
    const { zone, press, search, finishCreation, searchTitles } = await createUnawaited();
    await press('Fermer');

    await finishCreation();
    expect(searchTitles).toHaveBeenCalledOnce();
    expect(zone()).toBeNull();
    await search('drakon');

    expect(searchTitles).toHaveBeenCalledTimes(2);
    expect(zone()?.querySelector('li a')?.textContent).toBe('Aria');
  });

  it('sends no search for a document created without one', async () => {
    const { harness, settle, press, createDocument, searchTitles, zone } = await openSearch();
    let answer: (outcome: CreateDocumentOutcome) => void = () => undefined;
    createDocument.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    present(harness.routeDebugElement, 'view').injector.get(NewDocumentStore).open('Aria');
    await settle();
    await press('Créer');
    await press('Annuler');

    answer({ status: 'created', documentId: 'aria' });
    await new Promise((resolve) => setTimeout(resolve));
    await settle();

    expect(searchTitles).not.toHaveBeenCalled();
    expect(zone()).toBeNull();
  });
});

describe('a view of its space reached to open the folders', () => {
  async function arrive({
    state = { focusFolders: true },
    nextRead = found,
  }: { state?: Record<string, unknown>; nextRead?: ReadSpaceOutcome | Promise<ReadSpaceOutcome> } = {}) {
    const view = await openAt('/spaces/brumes/documents/aria', foldersOf, found, nextRead);
    const router = TestBed.inject(Router);
    const settle = () => view.harness.fixture.whenStable();
    const title = () => view.page().querySelector('app-folder-list h2');

    await router.navigate(['/spaces', 'brumes', 'folders', 'notes'], { state });
    await settle();

    return { ...view, router, settle, title };
  }

  it('puts the focus on « Dossiers » once its folders are there', async () => {
    const { title } = await arrive();

    expect(title()?.textContent).toBe('Dossiers');
    expect(document.activeElement).toBe(title());
  });

  it('leaves the focus alone on a navigation that carries another state', async () => {
    const { title } = await arrive({ state: { page: 2 } });

    expect(title()).not.toBeNull();
    expect(document.activeElement).not.toBe(title());
  });

  it('moves the focus once, never again in the campaign the same view reaches next', async () => {
    let answer: (outcome: ReadSpaceOutcome) => void = () => undefined;
    const held = new Promise<ReadSpaceOutcome>((resolve) => (answer = resolve));
    const { go, settle, title } = await arrive({ nextRead: held });

    await go('/spaces/cendres');
    // The list has left with the space left: the one of the space reached is a new one.
    expect(title()).toBeNull();
    answer({ status: 'found', space: { id: 'cendres', name: 'Les Cendres' } });
    await held;
    await settle();

    expect(title()).not.toBeNull();
    expect(document.activeElement).not.toBe(title());
  });

  it('leaves the focus alone on a step back to that address, which restores what asked for it', async () => {
    const { router, go, settle, address, title } = await arrive();
    router.setUpLocationChangeListener();
    await go('/elsewhere');

    TestBed.inject(Location).back();
    await new Promise((resolve) => setTimeout(resolve));
    await settle();

    expect(address()).toBe('/spaces/brumes/folders/notes');
    expect(router.lastSuccessfulNavigation()?.extras.state).toMatchObject({ focusFolders: true });
    expect(title()).not.toBeNull();
    expect(document.activeElement).not.toBe(title());
  });

  // A reload starts the app on the entry of the history it left, state included.
  it('leaves the focus alone on a reload of that address', async () => {
    const view = await openAt(undefined, foldersOf, found);
    const router = TestBed.inject(Router);
    TestBed.inject(Location).go('/spaces/brumes/folders/notes', '', { navigationId: 2, focusFolders: true });

    router.initialNavigation();
    await new Promise((resolve) => setTimeout(resolve));
    await view.harness.fixture.whenStable();

    expect(router.lastSuccessfulNavigation()?.extras.state).toMatchObject({ focusFolders: true });
    const title = view.page().querySelector('app-folder-list h2');
    expect(title).not.toBeNull();
    expect(document.activeElement).not.toBe(title);
  });
});
