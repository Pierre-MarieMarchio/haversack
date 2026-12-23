import { TestBed } from '@angular/core/testing';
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
    TestBed.configureTestingModule({ providers: [FoldersStore, { provide: LIBRARY_PORT, useValue: library }] });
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
});
