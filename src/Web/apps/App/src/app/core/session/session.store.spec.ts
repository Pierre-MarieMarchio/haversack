import { TestBed } from '@angular/core/testing';
import { SESSION_PORT, type RestoreOutcome, type SessionPort, type SignInOutcome } from './session-port';
import { SessionStore } from './session.store';

class FakePort implements SessionPort {
  restores = 0;
  signOuts = 0;
  restoreOutcome: RestoreOutcome = 'signedOut';
  signInOutcome: SignInOutcome = 'signedIn';
  private readonly listeners = new Set<() => void>();

  restore(): Promise<RestoreOutcome> {
    this.restores++;
    return Promise.resolve(this.restoreOutcome);
  }

  signIn(): Promise<SignInOutcome> {
    return Promise.resolve(this.signInOutcome);
  }

  signOut(): Promise<void> {
    this.signOuts++;
    return Promise.resolve();
  }

  onSignedOutElsewhere(listener: () => void): () => void {
    this.listeners.add(listener);

    return () => {
      this.listeners.delete(listener);
    };
  }

  anotherTabSignsOut(): void {
    for (const listener of this.listeners) {
      listener();
    }
  }
}

describe('SessionStore', () => {
  let port: FakePort;
  let store: InstanceType<typeof SessionStore>;

  beforeEach(() => {
    port = new FakePort();
    TestBed.configureTestingModule({ providers: [{ provide: SESSION_PORT, useValue: port }] });
    store = TestBed.inject(SessionStore);
  });

  it('knows nothing of the session until it restores it', () => {
    expect(store.status()).toBe('unknown');
    expect(store.signInOutcome()).toBeNull();
  });

  describe('restore', () => {
    it.each<RestoreOutcome>(['signedIn', 'signedOut', 'unavailable'])('takes the status %s from the port', async (outcome) => {
      port.restoreOutcome = outcome;

      await store.restore();

      expect(store.status()).toBe(outcome);
    });

    it('asks the port once, however many navigations ask', async () => {
      port.restoreOutcome = 'unavailable';

      await Promise.all([store.restore(), store.restore()]);
      await store.restore();

      expect(port.restores).toBe(1);
    });

    it('asks again when the person retries', async () => {
      port.restoreOutcome = 'unavailable';
      await store.restore();

      port.restoreOutcome = 'signedIn';
      await store.retry();

      expect(port.restores).toBe(2);
      expect(store.status()).toBe('signedIn');
    });
  });

  describe('signIn', () => {
    it('signs in and keeps the outcome', async () => {
      await store.signIn('ada@example.test', 'a password');

      expect(store.status()).toBe('signedIn');
      expect(store.signInOutcome()).toBe('signedIn');
    });

    it.each<SignInOutcome>(['refused', 'tooManyRequests', 'unavailable', 'twoFactorRequired'])(
      'keeps the person signed out and the outcome %s',
      async (outcome) => {
        port.restoreOutcome = 'signedOut';
        await store.restore();
        port.signInOutcome = outcome;

        await store.signIn('ada@example.test', 'a password');

        expect(store.status()).toBe('signedOut');
        expect(store.signInOutcome()).toBe(outcome);
      },
    );
  });

  describe('is emptied', () => {
    beforeEach(async () => {
      await store.signIn('ada@example.test', 'a password');
    });

    it('when the person signs out', async () => {
      await store.signOut();

      expect(port.signOuts).toBe(1);
      expect(store.status()).toBe('signedOut');
      expect(store.signInOutcome()).toBeNull();
    });

    it('before the logout call comes back', async () => {
      let comeBack: () => void = () => undefined;
      port.signOut = () =>
        new Promise<void>((resolve) => {
          comeBack = resolve;
        });

      const signingOut = store.signOut();

      expect(store.status()).toBe('signedOut');
      comeBack();
      await signingOut;
    });

    it('when another tab signs out', () => {
      port.anotherTabSignsOut();

      expect(store.status()).toBe('signedOut');
      expect(store.signInOutcome()).toBeNull();
    });
  });

  it('stops listening to the other tabs when it is destroyed', async () => {
    await store.signIn('ada@example.test', 'a password');
    TestBed.resetTestingModule();

    port.anotherTabSignsOut();

    expect(store.status()).toBe('signedIn');
  });
});
