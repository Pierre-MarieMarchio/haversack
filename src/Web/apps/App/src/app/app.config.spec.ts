import { TestBed } from '@angular/core/testing';
import { FakeApi, json, tokens } from '../testing/fake-api';
import { appConfig } from './app.config';
import { OnlineSession } from './core/session/online/online-session';
import { SESSION_PORT } from './core/session/ports/session.port';
import { LIBRARY_PORT } from './features/library/ports/library.port';
import { SEARCH_PORT } from './features/search/ports/search.port';
import { SPACES_PORT } from './features/spaces/ports/spaces.port';

async function signedIn(): Promise<FakeApi> {
  const api = new FakeApi().answer('/api/v1/auth/login', () => json(200, { status: 'authenticated', tokens }));
  TestBed.configureTestingModule({
    providers: [
      ...appConfig.providers,
      { provide: OnlineSession, useValue: new OnlineSession({ baseUrl: 'http://site.test', fetch: api.fetch }) },
    ],
  });
  await TestBed.inject(SESSION_PORT).signIn('ada@example.test', 'a password');
  return api;
}

function tokensSentTo(api: FakeApi, path: string): (string | null)[] {
  return api.to(path).map((request) => request.headers.get('Authorization'));
}

describe('appConfig', () => {
  it('reads a space with the token of the person who signed in', async () => {
    const api = await signedIn();

    await TestBed.inject(SPACES_PORT).read('a-space');

    expect(tokensSentTo(api, '/api/v1/spaces/a-space')).toEqual(['Bearer access']);
  });

  it('reads the folders of a space with the token of the person who signed in', async () => {
    const api = await signedIn();

    await TestBed.inject(LIBRARY_PORT).listFolders('a-space');

    expect(tokensSentTo(api, '/api/v1/spaces/a-space/folders')).toEqual(['Bearer access']);
  });

  it('searches the titles of a space with the token of the person who signed in', async () => {
    const api = await signedIn();

    await TestBed.inject(SEARCH_PORT).searchTitles('a-space', 'aria');

    expect(tokensSentTo(api, '/api/v1/spaces/a-space/search')).toEqual(['Bearer access']);
  });
});
