import { TestBed } from '@angular/core/testing';
import type { Folder } from '../../models/folder.model';
import { LIBRARY_PORT, type LibraryPort, type ListFoldersOutcome } from '../../ports/library.port';
import { FolderList } from './folder-list';

const characters: Folder = { id: 'characters', name: 'Personnages', isUnsorted: false };
const players: Folder = { id: 'players', name: 'Joueurs', isUnsorted: false };
const unsorted: Folder = { id: 'unsorted', name: 'Non classés', isUnsorted: true };

const found: ListFoldersOutcome = { status: 'found', folders: [characters, players, unsorted] };
const notReady = 'Les dossiers de cette campagne ne sont pas encore prêts. Réessayez un peu plus tard.';
const failure = "Haversack ne répond pas pour l'instant. Réessayez dans un instant.";

async function show(...answers: (ListFoldersOutcome | Promise<ListFoldersOutcome>)[]) {
  const listFolders = vi.fn<LibraryPort['listFolders']>();
  for (const answer of answers) {
    listFolders.mockReturnValueOnce(Promise.resolve(answer));
  }
  const library: LibraryPort = { listFolders };
  TestBed.configureTestingModule({ providers: [{ provide: LIBRARY_PORT, useValue: library }] });
  const fixture = TestBed.createComponent(FolderList);
  fixture.componentRef.setInput('spaceId', 'brumes');
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;

  return {
    listFolders,
    fixture,
    element,
    title: () => element.querySelector('h2'),
    names: () => [...element.querySelectorAll('li')].map((item) => item.textContent),
    button: () => element.querySelector('button'),
  };
}

describe('FolderList', () => {
  it.each([
    ['while it loads', new Promise<ListFoldersOutcome>(() => undefined)],
    ['once the folders are there', found],
    ['when they are not ready', { status: 'notReady' } as const],
    ['when the reading failed', { status: 'unavailable' } as const],
  ])('has the title of the folders, %s', async (_, answer) => {
    const { title } = await show(answer);

    expect(title()?.textContent).toBe('Dossiers');
  });

  it('says that the folders are loading until the answer comes', async () => {
    const { element, names } = await show(new Promise<ListFoldersOutcome>(() => undefined));

    expect(element.querySelector('[role="status"]')?.textContent).toBe('Chargement des dossiers…');
    expect(names()).toEqual([]);
  });

  it('shows the names in the order received, the unsorted one hidden, none of them to click', async () => {
    const { element, names, listFolders } = await show(found);

    expect(listFolders).toHaveBeenCalledExactlyOnceWith('brumes');
    expect(names()).toEqual(['Personnages', 'Joueurs']);
    expect(element.querySelectorAll('a, button')).toHaveLength(0);
    expect(element.querySelector('[role="status"], [role="alert"]')).toBeNull();
  });

  it('says that the folders are not ready, and offers to try again', async () => {
    const { element, button, names } = await show({ status: 'notReady' });

    expect(element.querySelector('[role="status"] span')?.textContent).toBe(notReady);
    expect(button()?.textContent).toBe('Réessayer');
    expect(names()).toEqual([]);
  });

  it('says that the reading failed, and offers to try again', async () => {
    const { element, button, names } = await show({ status: 'unavailable' });

    expect(element.querySelector('[role="alert"] span')?.textContent).toBe(failure);
    expect(button()?.textContent).toBe('Réessayer');
    expect(names()).toEqual([]);
  });

  it.each(['notReady', 'unavailable'] as const)(
    'reads the folders again from a button the keyboard reaches, and keeps the focus on the title, when %s',
    async (status) => {
      const { listFolders, fixture, title, button, names } = await show({ status }, found);

      button()?.focus();
      expect(document.activeElement).toBe(button());
      expect(button()?.tabIndex).toBe(0);

      button()?.click();
      await fixture.whenStable();

      expect(listFolders.mock.calls).toEqual([['brumes'], ['brumes']]);
      expect(names()).toEqual(['Personnages', 'Joueurs']);
      expect(document.activeElement).toBe(title());
    },
  );

  it('reads the folders of the other space when it is given one', async () => {
    const factions: Folder = { id: 'factions', name: 'Factions', isUnsorted: false };
    const { listFolders, fixture, names } = await show(found, { status: 'found', folders: [factions] });

    fixture.componentRef.setInput('spaceId', 'cendres');
    await fixture.whenStable();

    expect(listFolders).toHaveBeenLastCalledWith('cendres');
    expect(names()).toEqual(['Factions']);
  });
});
