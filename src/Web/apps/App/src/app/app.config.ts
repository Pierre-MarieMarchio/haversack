import { ApplicationConfig, inject, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withRouterConfig } from '@angular/router';
import { routes } from './app.routes';
import { OnlineSession } from './core/session/online/online-session';
import { SESSION_PORT } from './core/session/ports/session.port';
import { OnlineLibrary } from './features/library/online/online-library';
import { LIBRARY_PORT } from './features/library/ports/library.port';
import { OnlineSearch } from './features/search/online/online-search';
import { SEARCH_PORT } from './features/search/ports/search.port';
import { OnlineSpaces } from './features/spaces/online/online-spaces';
import { SPACES_PORT } from './features/spaces/ports/spaces.port';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    // By default, « Back » refused by a guard writes the refused page over the previous one in the history.
    provideRouter(routes, withRouterConfig({ canceledNavigationResolution: 'computed' })),
    { provide: OnlineSession, useFactory: () => new OnlineSession() },
    { provide: SESSION_PORT, useExisting: OnlineSession },
    { provide: SPACES_PORT, useFactory: () => new OnlineSpaces(inject(OnlineSession).api) },
    { provide: LIBRARY_PORT, useFactory: () => new OnlineLibrary(inject(OnlineSession).api) },
    { provide: SEARCH_PORT, useFactory: () => new OnlineSearch(inject(OnlineSession).api) }
  ]
};
