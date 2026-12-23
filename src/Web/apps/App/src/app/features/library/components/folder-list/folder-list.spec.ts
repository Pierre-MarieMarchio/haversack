import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import type { Folder } from '../../models/folder.model';
import { LIBRARY_PORT, type LibraryPort, type ListFoldersOutcome } from '../../ports/library.port';
import { FoldersStore } from '../../stores/folders.store';
import { FolderList } from './folder-list';

@Component({ template: '' })
class Blank {}

const characters: Folder = { id: 'characters', name: 'Personnages', isUnsorted: false, documentCount: 3 };
const players: Folder = { id: 'players', name: 'Joueurs', isUnsorted: false, documentCount: 1 };
const unsorted: Folder = { id: 'unsorted', name: 'Non classés', isUnsorted: true, documentCount: 0 };

const found: ListFoldersOutcome = { status: 'found', folders: [characters, players, unsorted] };
const notReady = 'Les dossiers de cette campagne ne sont pas encore prêts. Réessayez un peu plus tard.';
const failure = "Haversack ne répond pas pour l'instant. Réessayez dans un instant.";

async function show(...answers: (ListFoldersOutcome | Promise<ListFoldersOutcome>)[]) {
  const listFolders = vi.fn<LibraryPort['listFolders']>();
  for (const answer of answers) {
    listFolders.mockReturnValueOnce(Promise.resolve(answer));
  }
  const library: Pick<LibraryPort, 'listFolders'> = { listFolders };
  TestBed.configureTestingModule({
    providers: [
      FoldersStore,
      { provide: LIBRARY_PORT, useValue: library },
      provideRouter([{ path: 'spaces/:spaceId/folders/:folderId', component: Blank }]),
    ],
  });
  const fixture = TestBed.createComponent(FolderList);
  fixture.componentRef.setInput('spaceId', 'brumes');
  fixture.componentRef.setInput('folderLink', (spaceId: string, folderId: string) => ['/spaces', spaceId, 'folders', folderId]);
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;

  return {
    listFolders,
    fixture,
    element,
    title: () => element.querySelector('h2'),
    names: () => [...element.querySelectorAll('li a')].map((link) => link.textContent),
    addresses: () => [...element.querySelectorAll('li a')].map((link) => link.getAttribute('href')),
    current: () => [...element.querySelectorAll('[aria-current]')].map((link) => [link.textContent, link.getAttribute('aria-current')]),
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

  it('shows each folder as a link to the address the screen gives it, in the order received', async () => {
    const { element, names, addresses, listFolders } = await show(found);

    expect(listFolders).toHaveBeenCalledExactlyOnceWith('brumes');
    expect(names()).toEqual(['Personnages', 'Joueurs']);
    expect(addresses()).toEqual(['/spaces/brumes/folders/characters', '/spaces/brumes/folders/players']);
    expect(element.querySelectorAll('button')).toHaveLength(0);
    expect(element.querySelector('[role="status"], [role="alert"]')).toBeNull();
  });

  it('shows the unsorted folder, last, once it holds a document', async () => {
    const { names } = await show({ status: 'found', folders: [characters, { ...unsorted, documentCount: 2 }] });

    expect(names()).toEqual(['Personnages', 'Non classés']);
  });

  it.each([
    [0, 'aucun document'],
    [1, '1 document'],
    [3, '3 documents'],
  ])('shows %i beside the link, and says « %s » to a screen reader', async (documentCount, said) => {
    const { element } = await show({ status: 'found', folders: [{ ...characters, documentCount }] });

    const [link, figure, words] = [...(element.querySelector('li')?.children ?? [])];
    expect(link.textContent).toBe('Personnages');
    expect([figure.textContent, figure.getAttribute('aria-hidden')]).toEqual([String(documentCount), 'true']);
    expect([words.textContent.trim(), words.classList.contains('hidden-from-sight')]).toEqual([said, true]);
  });

  it('marks the folder of the address as the current page, whatever page of its list is open', async () => {
    const { fixture, current } = await show(found);
    expect(current()).toEqual([]);

    await TestBed.inject(Router).navigateByUrl('/spaces/brumes/folders/players?page=2');
    await fixture.whenStable();

    expect(current()).toEqual([['Joueurs', 'page']]);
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
    const factions: Folder = { id: 'factions', name: 'Factions', isUnsorted: false, documentCount: 0 };
    const { listFolders, fixture, names } = await show(found, { status: 'found', folders: [factions] });

    fixture.componentRef.setInput('spaceId', 'cendres');
    await fixture.whenStable();

    expect(listFolders).toHaveBeenLastCalledWith('cendres');
    expect(names()).toEqual(['Factions']);
  });
});
