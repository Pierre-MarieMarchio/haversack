import { Component, effect, inject } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { SessionStore } from './core/session/stores/session.store';

@Component({
  imports: [RouterOutlet],
  selector: 'app-root',
  template: '<router-outlet />',
})
export class App {
  constructor() {
    const session = inject(SessionStore);
    const router = inject(Router);
    let wasSignedIn = false;

    effect(() => {
      const isSignedIn = session.status() === 'signedIn';
      if (wasSignedIn && !isSignedIn) {
        void router.navigateByUrl('/', { onSameUrlNavigation: 'reload' });
      }
      wasSignedIn = isSignedIn;
    });
  }
}
