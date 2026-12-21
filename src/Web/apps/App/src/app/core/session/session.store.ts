import { inject } from '@angular/core';
import { patchState, signalStore, withHooks, withMethods, withState } from '@ngrx/signals';
import { SESSION_PORT, type SignInOutcome } from './session-port';

type SessionStatus = 'unknown' | 'signedOut' | 'signedIn' | 'unavailable';

interface SessionState {
  readonly status: SessionStatus;
}

const emptiedSession: SessionState = { status: 'signedOut' };

export const SessionStore = signalStore(
  { providedIn: 'root' },
  withState<SessionState>({ status: 'unknown' }),
  withMethods((store, port = inject(SESSION_PORT)) => {
    let restoration: Promise<void> | undefined;

    async function restoreOnce(): Promise<void> {
      patchState(store, { status: await port.restore() });
    }

    return {
      async restore(): Promise<void> {
        if (store.status() !== 'unknown') {
          return;
        }
        restoration ??= restoreOnce();
        await restoration;
      },
      retry(): Promise<void> {
        restoration = restoreOnce();
        return restoration;
      },
      async signIn(email: string, password: string): Promise<SignInOutcome> {
        const outcome = await port.signIn(email, password);
        if (outcome === 'signedIn') {
          patchState(store, { status: 'signedIn' });
        }
        return outcome;
      },
      async signOut(): Promise<void> {
        patchState(store, emptiedSession);
        await port.signOut();
      },
    };
  }),
  withHooks((store, port = inject(SESSION_PORT)) => {
    let stopListening: (() => void) | undefined;

    return {
      onInit() {
        stopListening = port.onSignedOutElsewhere(() => {
          patchState(store, emptiedSession);
        });
      },
      onDestroy() {
        stopListening?.();
      },
    };
  }),
);
