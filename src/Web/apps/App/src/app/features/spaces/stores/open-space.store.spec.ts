import { TestBed } from '@angular/core/testing';
import { SESSION_PORT, type SessionPort } from '../../../core/session/ports/session.port';
import type { Space } from '../models/space.model';
import { SPACES_PORT, type ReadSpaceOutcome, type SpacesPort } from '../ports/spaces.port';
import { OpenSpaceStore } from './open-space.store';

const brumes: Space = { id: 'brumes', name: 'Les Brumes' };
const cendres: Space = { id: 'cendres', name: 'Les Cendres' };

function found(space: Space): ReadSpaceOutcome {
  return { status: 'found', space };
}

describe('OpenSpaceStore', () => {
  const read = vi.fn<SpacesPort['read']>();
  const signedOut = new Set<() => void>();
  let store: InstanceType<typeof OpenSpaceStore>;

  function signOut(): void {
    for (const listener of signedOut) {
      listener();
    }
  }

  function heldAnswer(): (outcome: ReadSpaceOutcome) => void {
    let answer: (outcome: ReadSpaceOutcome) => void = () => undefined;
    read.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    return answer;
  }

  beforeEach(() => {
    read.mockReset().mockResolvedValue(found(brumes));
    signedOut.clear();
    const spaces: Pick<SpacesPort, 'read'> = { read };
    const session: Pick<SessionPort, 'onSignedOut'> = {
      onSignedOut: (listener) => {
        signedOut.add(listener);
        return () => {
          signedOut.delete(listener);
        };
      },
    };
    TestBed.configureTestingModule({
      providers: [
        { provide: SPACES_PORT, useValue: spaces },
        { provide: SESSION_PORT, useValue: session },
      ],
    });
    store = TestBed.inject(OpenSpaceStore);
  });

  it('holds no space before one is asked for', () => {
    expect(store.status()).toBe('closed');
    expect(store.space()).toBeNull();
  });

  it('is loading, with nothing of the previous space, until the port answers', async () => {
    await store.open('brumes');
    const answer = heldAnswer();

    const opening = store.open('cendres');

    expect(store.status()).toBe('loading');
    expect(store.space()).toBeNull();
    answer(found(cendres));
    await opening;
  });

  it('holds the space the port finds', async () => {
    await store.open('brumes');

    expect(read).toHaveBeenCalledExactlyOnceWith('brumes');
    expect(store.status()).toBe('open');
    expect(store.space()).toEqual(brumes);
  });

  it.each(['notFound', 'unavailable'] as const)('takes the status %s from the port, with no space', async (status) => {
    read.mockResolvedValue({ status });

    await store.open('brumes');

    expect(store.status()).toBe(status);
    expect(store.space()).toBeNull();
  });

  it('keeps the space asked for last, whichever answer comes last', async () => {
    const answerForBrumes = heldAnswer();
    read.mockResolvedValueOnce(found(cendres));

    const openingBrumes = store.open('brumes');
    await store.open('cendres');
    answerForBrumes(found(brumes));
    await openingBrumes;

    expect(store.status()).toBe('open');
    expect(store.space()).toEqual(cendres);
  });

  it('is emptied when the person signs out', async () => {
    await store.open('brumes');

    signOut();

    expect(store.status()).toBe('closed');
    expect(store.space()).toBeNull();
  });

  it('is not filled by an answer that comes after the sign-out', async () => {
    const answer = heldAnswer();
    const opening = store.open('brumes');

    signOut();
    answer(found(brumes));
    await opening;

    expect(store.status()).toBe('closed');
    expect(store.space()).toBeNull();
  });

  it('stops listening to the session when it is destroyed', () => {
    TestBed.resetTestingModule();

    expect(signedOut.size).toBe(0);
  });
});
