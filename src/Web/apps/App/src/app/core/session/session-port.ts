import { InjectionToken } from '@angular/core';

export type SignInOutcome = 'signedIn' | 'refused' | 'tooManyRequests' | 'unavailable' | 'twoFactorRequired';

export type RestoreOutcome = 'signedIn' | 'signedOut' | 'unavailable';

export interface SessionPort {
  restore(): Promise<RestoreOutcome>;
  signIn(email: string, password: string): Promise<SignInOutcome>;
  signOut(): Promise<void>;
  onSignedOutElsewhere(listener: () => void): () => void;
}

export const SESSION_PORT = new InjectionToken<SessionPort>('SessionPort');
