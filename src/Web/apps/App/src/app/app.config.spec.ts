import { TestBed } from '@angular/core/testing';
import { FakeApi, json, tokens } from '../testing/fake-api';
import { appConfig } from './app.config';
import { OnlineSession } from './core/session/online/online-session';
import { SESSION_PORT } from './core/session/ports/session.port';
import { SPACES_PORT } from './features/spaces/ports/spaces.port';

describe('appConfig', () => {
  it('reads a space with the token of the person who signed in', async () => {
    const api = new FakeApi().answer('/api/v1/auth/login', () => json(200, { status: 'authenticated', tokens }));
    TestBed.configureTestingModule({
      providers: [
        ...appConfig.providers,
        { provide: OnlineSession, useValue: new OnlineSession({ baseUrl: 'http://site.test', fetch: api.fetch }) },
      ],
    });

    await TestBed.inject(SESSION_PORT).signIn('ada@example.test', 'a password');
    await TestBed.inject(SPACES_PORT).read('a-space');

    expect(api.to('/api/v1/spaces/a-space').map((request) => request.headers.get('Authorization'))).toEqual(['Bearer access']);
  });
});
