import { TestBed } from '@angular/core/testing';
import { SPACES_PORT, type ReadSpaceLimitOutcome, type SpacesPort } from '../ports/spaces.port';
import { SpaceLimitStore } from './space-limit.store';

function read(active: number, limit = 3): ReadSpaceLimitOutcome {
  return { status: 'read', spaceLimit: { active, limit } };
}

const unavailable: ReadSpaceLimitOutcome = { status: 'unavailable' };

describe('SpaceLimitStore', () => {
  const readLimit = vi.fn<SpacesPort['readLimit']>();
  let store: InstanceType<typeof SpaceLimitStore>;

  function heldAnswer(): (outcome: ReadSpaceLimitOutcome) => void {
    let answer: (outcome: ReadSpaceLimitOutcome) => void = () => undefined;
    readLimit.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    return answer;
  }

  beforeEach(() => {
    readLimit.mockReset().mockResolvedValue(read(2));
    const spaces: Pick<SpacesPort, 'readLimit'> = { readLimit };
    TestBed.configureTestingModule({ providers: [SpaceLimitStore, { provide: SPACES_PORT, useValue: spaces }] });
    store = TestBed.inject(SpaceLimitStore);
  });

  it('holds no limit, and none reached, until the port answers', async () => {
    const answer = heldAnswer();

    const loading = store.load();

    expect(store.spaceLimit()).toBeNull();
    expect(store.reached()).toBe(false);
    answer(read(3));
    await loading;
  });

  it.each([
    [0, 3, false],
    [2, 3, false],
    [3, 3, true],
    [4, 3, true],
    [3, 5, false],
    [2, 2, true],
  ])('holds %i active spaces out of %i, the limit reached: %s', async (active, limit, reached) => {
    readLimit.mockResolvedValue(read(active, limit));

    await store.load();

    expect(store.spaceLimit()).toEqual({ active, limit });
    expect(store.reached()).toBe(reached);
  });

  it('holds no limit when the port is unavailable, even after having read one', async () => {
    readLimit.mockResolvedValueOnce(read(3)).mockResolvedValueOnce(unavailable);
    await store.load();

    await store.load();

    expect(store.spaceLimit()).toBeNull();
    expect(store.reached()).toBe(false);
  });

  it('keeps the answer to the last reading, whichever answer comes last', async () => {
    const earlier = heldAnswer();
    readLimit.mockResolvedValueOnce(read(3));
    const first = store.load();
    await store.load();

    earlier(read(1));
    await first;

    expect(store.spaceLimit()).toEqual({ active: 3, limit: 3 });
  });
});
