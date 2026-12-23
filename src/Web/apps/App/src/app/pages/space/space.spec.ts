import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SESSION_PORT, type SessionPort } from '../../core/session/ports/session.port';
import { SessionStore } from '../../core/session/stores/session.store';
import type { Folder as LibraryFolder } from '../../features/library/models/folder.model';
import { LIBRARY_PORT, type LibraryPort, type ListFoldersOutcome } from '../../features/library/ports/library.port';
import { SPACES_PORT, type ReadSpaceOutcome, type SpacesPort } from '../../features/spaces/ports/spaces.port';
import { SpaceView } from './space';

@Component({ template: '' })
class Main {}

// The screen of a folder is a neighbour page: app.folder-routes.spec.ts plays the two together.
@Component({ template: '' })
class Folder {}

const found: ReadSpaceOutcome = { status: 'found', space: { id: 'brumes', name: 'Les Brumes' } };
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
  address: string,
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
  const library: Pick<LibraryPort, 'listFolders'> = { listFolders };
  TestBed.configureTestingModule({
    providers: [
      { provide: SESSION_PORT, useValue: session },
      { provide: SPACES_PORT, useValue: spaces },
      { provide: LIBRARY_PORT, useValue: library },
      provideRouter([
        { path: '', pathMatch: 'full', component: Main },
        { path: 'elsewhere', component: Main, canActivate: [() => leaving] },
        { path: 'spaces/:spaceId', component: SpaceView, children: [{ path: 'folders/:folderId', component: Folder }] },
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
