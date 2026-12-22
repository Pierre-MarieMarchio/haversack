import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SESSION_PORT, type SessionPort } from '../../core/session/ports/session.port';
import { SessionStore } from '../../core/session/stores/session.store';
import { LIBRARY_PORT, type LibraryPort } from '../../features/library/ports/library.port';
import { SPACES_PORT, type ReadSpaceOutcome, type SpacesPort } from '../../features/spaces/ports/spaces.port';
import { SpaceView } from './space';

@Component({ template: '' })
class Main {}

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

async function open(...answers: (ReadSpaceOutcome | Promise<ReadSpaceOutcome>)[]) {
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
  const listFolders = vi.fn<LibraryPort['listFolders']>(() =>
    Promise.resolve({ status: 'found', folders: [{ id: 'notes', name: 'Notes', isUnsorted: false }] }),
  );
  const library: LibraryPort = { listFolders };
  TestBed.configureTestingModule({
    providers: [
      { provide: SESSION_PORT, useValue: session },
      { provide: SPACES_PORT, useValue: spaces },
      { provide: LIBRARY_PORT, useValue: library },
      provideRouter([
        { path: '', pathMatch: 'full', component: Main },
        { path: 'spaces/:spaceId', component: SpaceView },
      ]),
    ],
  });
  await TestBed.inject(SessionStore).restore();

  const harness = await RouterTestingHarness.create('/spaces/brumes');
  const page = () => present(harness.routeNativeElement, 'page');

  return {
    read,
    listFolders,
    harness,
    page,
    title: () => page().querySelector('main h1')?.textContent,
    links: () => [...page().querySelectorAll('a')].map((link) => [link.textContent, link.getAttribute('href')]),
    content: () => [...(page().querySelector('main')?.children ?? [])].map((child) => child.textContent.trim()),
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
    const { read, listFolders, harness, title, content, links: shownLinks } = await open(found);
    await harness.fixture.whenStable();

    expect(read).toHaveBeenCalledExactlyOnceWith('brumes');
    expect(listFolders).toHaveBeenCalledExactlyOnceWith('brumes');
    expect(title()).toBe('Les Brumes');
    expect(content()).toEqual(['Retour au tableau de bord', 'Les Brumes', 'DossiersNotes']);
    expect(shownLinks()).toEqual(links);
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
});
