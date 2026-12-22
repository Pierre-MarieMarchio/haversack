import { TestBed } from '@angular/core/testing';
import type { SpaceDraft } from '../models/space.model';
import { SPACES_PORT, type CreateSpaceOutcome, type SpacesPort } from '../ports/spaces.port';
import { NewSpaceStore } from './new-space.store';

const draft: SpaceDraft = { name: 'Les Brumes', description: null, gameSystem: null, type: 'CAMPAIGN' };
const created: CreateSpaceOutcome = { status: 'created', spaceId: 'a-space' };
const unavailable: CreateSpaceOutcome = { status: 'unavailable' };

describe('NewSpaceStore', () => {
  const create = vi.fn<SpacesPort['create']>();
  let store: InstanceType<typeof NewSpaceStore>;

  const keys = () => create.mock.calls.map(([, key]) => key);

  beforeEach(() => {
    create.mockReset().mockResolvedValue(created);
    const port: Pick<SpacesPort, 'create'> = { create };
    TestBed.configureTestingModule({ providers: [NewSpaceStore, { provide: SPACES_PORT, useValue: port }] });
    store = TestBed.inject(NewSpaceStore);
  });

  it('sends the input to the port under a key, and returns the outcome', async () => {
    const outcome = await store.create(draft);

    expect(outcome).toEqual(created);
    expect(create).toHaveBeenCalledExactlyOnceWith(draft, expect.stringMatching(/^[0-9a-f-]{36}$/));
  });

  it('is sending until the port answers', async () => {
    let answer: (outcome: CreateSpaceOutcome) => void = () => undefined;
    create.mockReturnValue(new Promise((resolve) => (answer = resolve)));

    const creating = store.create(draft);

    expect(store.status()).toBe('sending');
    answer(created);
    await creating;
    expect(store.status()).toBe('idle');
  });

  it('has failed once the port cannot create the space, until the next try', async () => {
    create.mockResolvedValueOnce(unavailable);
    await store.create(draft);
    expect(store.status()).toBe('failed');

    const creating = store.create(draft);

    expect(store.status()).toBe('sending');
    await creating;
    expect(store.status()).toBe('idle');
  });

  it('keeps the same key after a failure', async () => {
    create.mockResolvedValueOnce(unavailable);

    await store.create(draft);
    await store.create({ ...draft });

    expect(keys()[1]).toBe(keys()[0]);
  });

  it('keeps the same key for two sends before the first answer', () => {
    create.mockReturnValue(new Promise(() => undefined));

    void store.create(draft);
    void store.create({ ...draft });

    expect(keys()).toHaveLength(2);
    expect(keys()[1]).toBe(keys()[0]);
  });

  it.each<[string, Partial<SpaceDraft>]>([
    ['name', { name: 'Les Cendres' }],
    ['description', { description: 'Une enquête.' }],
    ['game system', { gameSystem: 'Brindlewood' }],
    ['type', { type: 'ONE_SHOT' }],
  ])('takes another key once the %s changed', async (_field, change) => {
    await store.create(draft);
    await store.create({ ...draft, ...change });

    expect(keys()[1]).not.toBe(keys()[0]);
  });
});
