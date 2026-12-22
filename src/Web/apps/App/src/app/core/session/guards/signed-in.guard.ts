import { inject } from '@angular/core';
import { Router, type CanActivateFn, type CanMatchFn } from '@angular/router';
import { SessionStore } from '../stores/session.store';

export const signedInGuard: CanActivateFn = async () => {
  const store = inject(SessionStore);
  const router = inject(Router);

  await store.restore();

  if (store.status() === 'signedIn') {
    return true;
  }

  return router.createUrlTree([store.status() === 'unavailable' ? '/' : '/sign-in']);
};

export const signedInMatch: CanMatchFn = async () => {
  const store = inject(SessionStore);

  await store.restore();

  return store.status() === 'signedIn';
};
