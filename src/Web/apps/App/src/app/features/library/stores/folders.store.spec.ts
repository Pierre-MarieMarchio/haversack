import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import type { Folder } from '../models/folder.model';
import { LIBRARY_PORT, type LibraryPort, type ListFoldersOutcome } from '../ports/library.port';
import { FoldersStore } from './folders.store';

const characters: Folder = { id: 'characters', name: 'Personnages', isUnsorted: false, documentCount: 3 };
const factions: Folder = { id: 'factions', name: 'Factions', isUnsorted: false, documentCount: 0 };

function found(folder: Folder): ListFoldersOutcome {
  return { status: 'found', folders: [folder] };
}

describe('FoldersStore', () => {
  const listFolders = vi.fn<LibraryPort['listFolders']>();
  let store: InstanceType<typeof FoldersStore>;

  function heldAnswer(): (outcome: ListFoldersOutcome) => void {
    let answer: (outcome: ListFoldersOutcome) => void = () => undefined;
    listFolders.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    return answer;
  }

  beforeEach(() => {
    listFolders.mockReset().mockResolvedValue(found(characters));
    const library: Pick<LibraryPort, 'listFolders'> = { listFolders };
    TestBed.configureTestingModule({
      providers: [FoldersStore, { provide: LIBRARY_PORT, useValue: library }, provideRouter([{ path: '**', children: [] }])],
    });
    store = TestBed.inject(FoldersStore);
  });

  it('is loading, with nothing of the previous space, until the port answers', async () => {
    await store.load('brumes');
    const answer = heldAnswer();

    const loading = store.load('cendres');

    expect(store.status()).toBe('loading');
    expect(store.entities()).toEqual([]);
    answer(found(factions));
    await loading;
  });

  it('holds the folders the port finds', async () => {
    await store.load('brumes');

    expect(listFolders).toHaveBeenCalledExactlyOnceWith('brumes');
    expect(store.status()).toBe('found');
    expect(store.entities()).toEqual([characters]);
  });

  it.each(['notReady', 'unavailable'] as const)('takes the status %s from the port, with no folder', async (status) => {
    listFolders.mockResolvedValue({ status });

    await store.load('brumes');

    expect(store.status()).toBe(status);
    expect(store.entities()).toEqual([]);
  });

  it('keeps the folders of the space asked for last, whichever answer comes last', async () => {
    const answerForBrumes = heldAnswer();
    listFolders.mockResolvedValueOnce(found(factions));

    const loadingBrumes = store.load('brumes');
    await store.load('cendres');
    answerForBrumes(found(characters));
    await loadingBrumes;

    expect(store.status()).toBe('found');
    expect(store.entities()).toEqual([factions]);
  });

  it('reads the folders again when asked again after a failure', async () => {
    listFolders.mockResolvedValueOnce({ status: 'unavailable' });
    await store.load('brumes');

    await store.load('brumes');

    expect(listFolders.mock.calls).toEqual([['brumes'], ['brumes']]);
    expect(store.status()).toBe('found');
    expect(store.entities()).toEqual([characters]);
  });

  it('says whose folders it holds, from the moment they are asked for', async () => {
    expect(store.spaceId()).toBeNull();
    await store.load('brumes');
    const answer = heldAnswer();

    const loading = store.load('cendres');

    expect(store.spaceId()).toBe('cendres');
    answer(found(factions));
    await loading;
  });

  it('reads the folders again behind those shown, which stay until the answer', async () => {
    await store.load('brumes');
    const answer = heldAnswer();

    const refreshing = store.refresh();

    expect(store.status()).toBe('found');
    expect(store.entities()).toEqual([characters]);
    answer({ status: 'found', folders: [{ ...characters, documentCount: 4 }, factions] });
    await refreshing;
    expect(listFolders.mock.calls).toEqual([['brumes'], ['brumes']]);
    expect(store.entities()).toEqual([{ ...characters, documentCount: 4 }, factions]);
  });

  it.each(['notReady', 'unavailable'] as const)('keeps the folders shown when reading them again is %s', async (status) => {
    await store.load('brumes');
    listFolders.mockResolvedValue({ status });

    await store.refresh();

    expect(listFolders).toHaveBeenCalledTimes(2);
    expect(store.status()).toBe('found');
    expect(store.entities()).toEqual([characters]);
  });

  it('does not let an earlier refresh undo a later one', async () => {
    await store.load('brumes');
    const answerForFirst = heldAnswer();
    listFolders.mockResolvedValueOnce(found(factions));

    const first = store.refresh();
    await store.refresh();
    answerForFirst(found(characters));
    await first;

    expect(store.entities()).toEqual([factions]);
  });

  it('does not let a refresh put back the folders of a space left', async () => {
    await store.load('brumes');
    const answer = heldAnswer();
    listFolders.mockResolvedValueOnce(found(factions));

    const refreshing = store.refresh();
    await store.load('cendres');
    answer(found(characters));
    await refreshing;

    expect(store.entities()).toEqual([factions]);
  });

  it('does not cut short a reading under way', async () => {
    const answer = heldAnswer();
    const loading = store.load('brumes');

    await store.refresh();
    answer(found(characters));
    await loading;

    expect(store.status()).toBe('found');
    expect(store.entities()).toEqual([characters]);
  });

  it.each([
    ['its own', '/spaces/brumes/folders/characters', characters],
    ['its second page', '/spaces/brumes/folders/characters?page=2', characters],
    ['that of an unknown folder', '/spaces/brumes/folders/elsewhere', null],
    ['one that begins with a folder held', '/spaces/brumes/folders/characters-old', null],
    ['that of a folder of another space', '/spaces/cendres/folders/characters', null],
    ['that of a document', '/spaces/brumes/documents/characters', null],
    ['that of the space alone', '/spaces/brumes', null],
  ])('holds the folder the address names as open, the address being %s', async (_, address, open) => {
    await store.load('brumes');

    await TestBed.inject(Router).navigateByUrl(address);

    expect(store.openFolder()).toEqual(open);
  });

  it('has no open folder left once the address leaves it', async () => {
    await store.load('brumes');
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/spaces/brumes/folders/characters');
    expect(store.openFolder()).toEqual(characters);

    await router.navigateByUrl('/spaces/brumes/documents/aria');

    expect(store.openFolder()).toBeNull();
  });

  it('has its open folder as soon as the folders the address names are read', async () => {
    await TestBed.inject(Router).navigateByUrl('/spaces/brumes/folders/characters');
    expect(store.openFolder()).toBeNull();

    await store.load('brumes');

    expect(store.openFolder()).toEqual(characters);
  });
});
