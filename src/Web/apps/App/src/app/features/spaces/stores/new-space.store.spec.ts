import { TestBed } from '@angular/core/testing';
import type { SpaceDraft } from '../models/space.model';
import { SPACES_PORT, type CreateSpaceOutcome, type ReadSpaceLimitOutcome, type SpacesPort } from '../ports/spaces.port';
import { NewSpaceStore } from './new-space.store';

const draft: SpaceDraft = { name: 'Les Brumes', description: null, gameSystem: null, type: 'CAMPAIGN' };
const created: CreateSpaceOutcome = { status: 'created', spaceId: 'a-space' };
const unavailable: CreateSpaceOutcome = { status: 'unavailable' };
const limitReached: CreateSpaceOutcome = { status: 'limitReached' };

function limitOf(limit: number, active = limit): ReadSpaceLimitOutcome {
  return { status: 'read', spaceLimit: { active, limit } };
}

describe('NewSpaceStore', () => {
  const create = vi.fn<SpacesPort['create']>();
  const readLimit = vi.fn<SpacesPort['readLimit']>();
  let store: InstanceType<typeof NewSpaceStore>;

  const keys = () => create.mock.calls.map(([, key]) => key);

  beforeEach(() => {
    create.mockReset().mockResolvedValue(created);
    readLimit.mockReset().mockResolvedValue(limitOf(3));
    const port: Pick<SpacesPort, 'create' | 'readLimit'> = { create, readLimit };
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

  it.each([
    [3, 3],
    [3, 4],
    [5, 5],
  ])('has failed on a limit of %i, with %i active spaces, once the creation is refused for it', async (limit, active) => {
    create.mockResolvedValueOnce(limitReached);
    readLimit.mockResolvedValueOnce(limitOf(limit, active));

    const outcome = await store.create(draft);

    expect(outcome).toEqual(limitReached);
    expect(store.status()).toBe('failed');
    expect(store.reachedLimit()).toBe(limit);
  });

  it('is still sending until the limit is read', async () => {
    let answer: (outcome: ReadSpaceLimitOutcome) => void = () => undefined;
    create.mockResolvedValueOnce(limitReached);
    readLimit.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));

    const creating = store.create(draft);
    await vi.waitFor(() => {
      expect(readLimit).toHaveBeenCalled();
    });

    expect(store.status()).toBe('sending');
    answer(limitOf(3));
    await creating;
    expect(store.status()).toBe('failed');
  });

  it('has a plain failure when the limit cannot be read after the refusal', async () => {
    create.mockResolvedValueOnce(limitReached);
    readLimit.mockResolvedValueOnce({ status: 'unavailable' });

    await store.create(draft);

    expect(store.status()).toBe('failed');
    expect(store.reachedLimit()).toBeNull();
  });

  it('does not read the limit after another failure', async () => {
    create.mockResolvedValueOnce(unavailable);

    await store.create(draft);

    expect(readLimit).not.toHaveBeenCalled();
    expect(store.reachedLimit()).toBeNull();
  });

  it('forgets the reached limit once a later try fails otherwise', async () => {
    create.mockResolvedValueOnce(limitReached).mockResolvedValueOnce(unavailable);
    await store.create(draft);

    await store.create(draft);

    expect(store.status()).toBe('failed');
    expect(store.reachedLimit()).toBeNull();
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
