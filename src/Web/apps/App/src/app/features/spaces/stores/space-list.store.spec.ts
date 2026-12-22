import { TestBed } from '@angular/core/testing';
import type { SpaceSummary } from '../models/space.model';
import { SPACES_PORT, type ListSpacesOutcome, type SpacesPort } from '../ports/spaces.port';
import { SpaceListStore } from './space-list.store';

// Neither the order of the names nor that of the ids, so that a sort of the store's own would show.
const cendres: SpaceSummary = { id: 'b', name: 'Les Cendres', type: 'ONE_SHOT' };
const brumes: SpaceSummary = { id: 'c', name: 'Les Brumes', type: 'CAMPAIGN' };
const ombres: SpaceSummary = { id: 'a', name: 'Les Ombres', type: 'CAMPAIGN' };
const listed: ListSpacesOutcome = { status: 'listed', spaces: [cendres, brumes, ombres] };
const unavailable: ListSpacesOutcome = { status: 'unavailable' };

describe('SpaceListStore', () => {
  const list = vi.fn<SpacesPort['list']>();
  let store: InstanceType<typeof SpaceListStore>;

  function heldAnswer(): (outcome: ListSpacesOutcome) => void {
    let answer: (outcome: ListSpacesOutcome) => void = () => undefined;
    list.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    return answer;
  }

  beforeEach(() => {
    list.mockReset().mockResolvedValue(listed);
    const spaces: Pick<SpacesPort, 'list'> = { list };
    TestBed.configureTestingModule({ providers: [SpaceListStore, { provide: SPACES_PORT, useValue: spaces }] });
    store = TestBed.inject(SpaceListStore);
  });

  it('is loading, with no space, until the port answers', async () => {
    const answer = heldAnswer();

    const loading = store.load();

    expect(store.status()).toBe('loading');
    expect(store.entities()).toEqual([]);
    answer(listed);
    await loading;
  });

  it('holds the spaces in the order the port gives them', async () => {
    await store.load();

    expect(store.status()).toBe('loaded');
    expect(store.entities()).toEqual([cendres, brumes, ombres]);
  });

  it('is unavailable, with no space, when the port is', async () => {
    list.mockResolvedValue(unavailable);

    await store.load();

    expect(store.status()).toBe('unavailable');
    expect(store.entities()).toEqual([]);
  });

  it('is loading again on a new try, then holds the spaces', async () => {
    list.mockResolvedValueOnce(unavailable);
    await store.load();
    const answer = heldAnswer();

    const retrying = store.load();

    expect(store.status()).toBe('loading');
    answer(listed);
    await retrying;
    expect(store.status()).toBe('loaded');
    expect(store.entities()).toEqual([cendres, brumes, ombres]);
  });
});
