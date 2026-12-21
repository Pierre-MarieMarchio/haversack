import { inject } from '@angular/core';
import { patchState, signalStore, withHooks, withMethods, withState } from '@ngrx/signals';
import { SESSION_PORT, type SignInOutcome } from './session-port';

type SessionStatus = 'unknown' | 'signedOut' | 'signedIn' | 'unavailable';

interface SessionState {
  readonly status: SessionStatus;
  readonly signInOutcome: SignInOutcome | null;
}

const emptiedSession: SessionState = { status: 'signedOut', signInOutcome: null };

export const SessionStore = signalStore(
  { providedIn: 'root' },
  withState<SessionState>({ status: 'unknown', signInOutcome: null }),
  withMethods((store, port = inject(SESSION_PORT)) => {
    let restoration: Promise<void> | undefined;

    async function restoreOnce(): Promise<void> {
      patchState(store, { status: await port.restore() });
    }

    return {
      restore(): Promise<void> {
        restoration ??= restoreOnce();
        return restoration;
      },
      retry(): Promise<void> {
        restoration = restoreOnce();
        return restoration;
      },
      async signIn(email: string, password: string): Promise<void> {
        const signInOutcome = await port.signIn(email, password);
        patchState(store, signInOutcome === 'signedIn' ? { status: 'signedIn', signInOutcome } : { signInOutcome });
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
