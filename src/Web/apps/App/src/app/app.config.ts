import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { routes } from './app.routes';
import { OnlineSession } from './core/session/online/online-session';
import { SESSION_PORT } from './core/session/ports/session.port';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    { provide: SESSION_PORT, useFactory: () => new OnlineSession() }
  ]
};
