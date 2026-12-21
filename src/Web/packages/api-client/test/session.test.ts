import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  cookieModePaths,
  createApiClient,
  createBrowserSession,
  refreshTokenModeHeader,
  serverSessionMiddleware,
  sessionMiddleware,
  type BrowserSession,
  type SessionLock,
} from '../src/index.ts';

type Answer = Response | Promise<Response> | Error;

class FakeApi {
  readonly seen: Request[] = [];
  readonly bodies: string[] = [];
  private readonly answers = new Map<string, (() => Answer)[]>();

  answer(path: string, ...answers: (() => Answer)[]): this {
    this.answers.set(path, [...(this.answers.get(path) ?? []), ...answers]);
    return this;
  }

  readonly fetch = async (input: RequestInfo | URL, init?: RequestInit): Promise<Response> => {
    const request = new Request(input, init);
    this.seen.push(request);
    this.bodies.push(await request.clone().text());

    const path = new URL(request.url).pathname;
    const answer = this.answers.get(path)?.shift()?.() ?? json(404, { code: 'test.unexpected' });

    if (answer instanceof Error) {
      throw answer;
    }

    return answer;
  };

  to(path: string): Request[] {
    return this.seen.filter((request) => new URL(request.url).pathname === path);
  }
}

function json(status: number, body: unknown): Response {
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
}

function tokens(accessToken: string) {
  return { accessToken, accessTokenExpiresAt: '2026-10-20T10:15:00Z', refreshTokenExpiresAt: '2026-11-03T10:00:00Z' };
}

const refreshed = (accessToken: string) => () => json(200, tokens(accessToken));
const refused = () => () => json(401, { code: 'auth.refreshToken.invalid', status: 401 });
const ok = (body: unknown = {}) => () => json(200, body);
const unauthorized = () => () => json(401, { code: 'auth.unauthorized', status: 401 });

function deferred<T = Response>() {
  let resolve: (value: T) => void = () => undefined;
  const promise = new Promise<T>((settle) => {
    resolve = settle;
  });
  return { promise, resolve };
}

function session(api: FakeApi, lock?: SessionLock): BrowserSession {
  return createBrowserSession({ baseUrl: 'http://site.test', fetch: api.fetch, ...(lock === undefined ? {} : { lock }) });
}

const throughTheLock: SessionLock = (task) => task();

function lockHeldUntilReleased() {
  const release = deferred<undefined>();
  const lock: SessionLock = async (task) => {
    await release.promise;
    return task();
  };
  return {
    lock,
    release: () => {
      release.resolve(undefined);
    },
  };
}

const aMacrotask = () => new Promise((resolve) => setTimeout(resolve, 0));

interface Operation {
  parameters: { query?: never; header?: never; path?: never; cookie?: never };
  requestBody?: { content: { 'application/json': Record<string, unknown> } };
  responses: {
    200: { headers: Record<string, unknown>; content: { 'application/json': Record<string, unknown> } };
    401: { headers: Record<string, unknown>; content: { 'application/json': Record<string, unknown> } };
  };
}

interface Route {
  parameters: { query?: never; header?: never; path?: never; cookie?: never };
  get: Operation;
  post: Operation;
  put?: never;
  delete?: never;
  options?: never;
  head?: never;
  patch?: never;
  trace?: never;
}

type TestPaths = Record<string, Route>;

function client(api: FakeApi, browserSession: BrowserSession) {
  return createApiClient<TestPaths>({
    baseUrl: 'http://site.test',
    fetch: (request) => api.fetch(request),
    middleware: [sessionMiddleware(browserSession)],
  });
}

describe('the browser session', () => {
  it('starts signed out and holds the access token a sign-in answered', () => {
    const browserSession = session(new FakeApi());
    const changes: boolean[] = [];
    browserSession.onChange((signedIn) => changes.push(signedIn));

    expect(browserSession.isSignedIn()).toBe(false);

    browserSession.signedIn(tokens('access-1'));

    expect(browserSession.accessToken()).toBe('access-1');
    expect(browserSession.isSignedIn()).toBe(true);
    expect(changes).toEqual([true]);
  });

  it('refreshes through the cookie: a bodiless POST carrying the mode header, same-origin credentials', async () => {
    const api = new FakeApi().answer('/api/v1/auth/refresh', refreshed('access-2'));
    const browserSession = session(api);

    await expect(browserSession.refresh()).resolves.toBe('signedIn');

    const [request] = api.to('/api/v1/auth/refresh');
    expect(request?.method).toBe('POST');
    expect(request?.headers.get('X-Refresh-Token-Mode')).toBe('cookie');
    expect(request?.credentials).toBe('same-origin');
    expect(api.bodies).toEqual(['']);
    expect(browserSession.accessToken()).toBe('access-2');
  });

  it('recovers a session from the cookie after a page reload, with nothing kept from before', async () => {
    const api = new FakeApi().answer('/api/v1/auth/refresh', refreshed('access-after-reload'));
    const reloaded = session(api);

    expect(reloaded.isSignedIn()).toBe(false);
    await expect(reloaded.refresh()).resolves.toBe('signedIn');
    expect(reloaded.accessToken()).toBe('access-after-reload');
  });

  it('shares one refresh request between concurrent callers', async () => {
    const pending = deferred();
    const api = new FakeApi().answer('/api/v1/auth/refresh', () => pending.promise, refreshed('access-4'));
    const browserSession = session(api);

    const first = browserSession.refresh();
    const second = browserSession.refresh();
    pending.resolve(json(200, tokens('access-3')));

    await expect(Promise.all([first, second])).resolves.toEqual(['signedIn', 'signedIn']);
    expect(api.to('/api/v1/auth/refresh')).toHaveLength(1);

    await browserSession.refresh();
    expect(api.to('/api/v1/auth/refresh')).toHaveLength(2);
    expect(browserSession.accessToken()).toBe('access-4');
  });

  it('signs out locally when the refresh is refused', async () => {
    const api = new FakeApi().answer('/api/v1/auth/refresh', refused());
    const browserSession = session(api);
    browserSession.signedIn(tokens('access-1'));
    const changes: boolean[] = [];
    browserSession.onChange((signedIn) => changes.push(signedIn));

    await expect(browserSession.refresh()).resolves.toBe('refused');

    expect(browserSession.isSignedIn()).toBe(false);
    expect(browserSession.accessToken()).toBeUndefined();
    expect(changes).toEqual([false]);
  });

  it.each([
    ['never reached the API', () => new TypeError('Failed to fetch')],
    ['was throttled', () => json(429, { code: 'rateLimit.exceeded', status: 429 })],
    ['failed on the server', () => json(500, { code: 'server.error', status: 500 })],
    ['answered with a body that cannot be read', () => new Response('<html>', { status: 200 })],
  ])('keeps the session through a refresh that %s, and says it was unavailable', async (_, answer) => {
    const api = new FakeApi().answer('/api/v1/auth/refresh', answer);
    const browserSession = session(api);
    browserSession.signedIn(tokens('access-1'));
    const changes: boolean[] = [];
    browserSession.onChange((signedIn) => changes.push(signedIn));

    await expect(browserSession.refresh()).resolves.toBe('unavailable');

    expect(browserSession.accessToken()).toBe('access-1');
    expect(changes).toEqual([]);
  });

  it('keeps a sign-in that lands while an older refresh is being refused', async () => {
    const pending = deferred();
    const api = new FakeApi().answer('/api/v1/auth/refresh', () => pending.promise);
    const browserSession = session(api);

    const refresh = browserSession.refresh();
    browserSession.signedIn(tokens('access-signed-in'));
    pending.resolve(json(401, { code: 'auth.refreshToken.invalid' }));

    await expect(refresh).resolves.toBe('signedIn');
    expect(browserSession.accessToken()).toBe('access-signed-in');
  });

  it('answers the state of the moment, signed out, when the session was forgotten during the refresh', async () => {
    const pending = deferred();
    const api = new FakeApi().answer('/api/v1/auth/refresh', () => pending.promise);
    const browserSession = session(api);
    browserSession.signedIn(tokens('access-1'));

    const refresh = browserSession.refresh();
    browserSession.forget();
    pending.resolve(json(200, tokens('access-2')));

    await expect(refresh).resolves.toBe('refused');
    expect(browserSession.isSignedIn()).toBe(false);
  });

  it('answers the state of the moment even when the refresh then fails to reach the API', async () => {
    let fail: (reason: Error) => void = () => undefined;
    const api = new FakeApi().answer('/api/v1/auth/refresh', () => new Promise<Response>((_, reject) => {
      fail = reject;
    }));
    const browserSession = session(api);

    const refresh = browserSession.refresh();
    await vi.waitFor(() => {
      expect(api.to('/api/v1/auth/refresh')).toHaveLength(1);
    });
    browserSession.signedIn(tokens('access-signed-in'));
    fail(new TypeError('Failed to fetch'));

    await expect(refresh).resolves.toBe('signedIn');
  });

  it('signs out through a bodiless logout carrying the mode header', async () => {
    const api = new FakeApi().answer('/api/v1/auth/logout', () => new Response(null, { status: 204 }));
    const browserSession = session(api);
    browserSession.signedIn(tokens('access-1'));

    await browserSession.signOut();

    const [request] = api.to('/api/v1/auth/logout');
    expect(request?.method).toBe('POST');
    expect(request?.headers.get('X-Refresh-Token-Mode')).toBe('cookie');
    expect(request?.credentials).toBe('same-origin');
    expect(api.bodies).toEqual(['']);
    expect(browserSession.isSignedIn()).toBe(false);
  });

  it('clears the local session even when the logout call fails', async () => {
    const api = new FakeApi()
      .answer('/api/v1/auth/logout', () => new TypeError('Failed to fetch'), () => json(500, { code: 'server.error' }));
    const browserSession = session(api);

    browserSession.signedIn(tokens('access-1'));
    await expect(browserSession.signOut()).resolves.toBeUndefined();
    expect(browserSession.isSignedIn()).toBe(false);

    browserSession.signedIn(tokens('access-2'));
    await expect(browserSession.signOut()).resolves.toBeUndefined();
    expect(browserSession.isSignedIn()).toBe(false);
  });

  it('lets a refresh in flight finish before logging out, without signing back in', async () => {
    const pending = deferred();
    const api = new FakeApi()
      .answer('/api/v1/auth/refresh', () => pending.promise)
      .answer('/api/v1/auth/logout', () => new Response(null, { status: 204 }));
    const browserSession = session(api);
    browserSession.signedIn(tokens('access-1'));

    const refresh = browserSession.refresh();
    const signOut = browserSession.signOut();
    pending.resolve(json(200, tokens('access-2')));
    await Promise.all([refresh, signOut]);

    expect(api.seen.map((request) => new URL(request.url).pathname)).toEqual(['/api/v1/auth/refresh', '/api/v1/auth/logout']);
    expect(browserSession.isSignedIn()).toBe(false);
  });

  describe('the lock between tabs', () => {
    it('sends no refresh before the lock is granted, and one once it is', async () => {
      const { lock, release } = lockHeldUntilReleased();
      const api = new FakeApi().answer('/api/v1/auth/refresh', refreshed('access-2'));
      const browserSession = session(api, lock);

      const refresh = browserSession.refresh();
      await aMacrotask();
      expect(api.seen).toHaveLength(0);

      release();
      await expect(refresh).resolves.toBe('signedIn');
      expect(api.to('/api/v1/auth/refresh')).toHaveLength(1);
    });

    it('stays signed out when the session was forgotten while the refresh waited for the lock', async () => {
      const { lock, release } = lockHeldUntilReleased();
      const api = new FakeApi().answer('/api/v1/auth/refresh', refreshed('access-2'));
      const browserSession = session(api, lock);
      browserSession.signedIn(tokens('access-1'));

      const refresh = browserSession.refresh();
      browserSession.forget();
      release();

      await expect(refresh).resolves.toBe('refused');
      expect(browserSession.isSignedIn()).toBe(false);
    });

    it('says the refresh was unavailable, and keeps the token, when the lock itself fails', async () => {
      const failingLock: SessionLock = () => Promise.reject(new DOMException('Denied', 'SecurityError'));
      const api = new FakeApi();
      const browserSession = session(api, failingLock);
      browserSession.signedIn(tokens('access-1'));

      await expect(browserSession.refresh()).resolves.toBe('unavailable');

      expect(browserSession.accessToken()).toBe('access-1');
      expect(api.seen).toHaveLength(0);
    });

    it('asks for the lock once for refreshes of the same page that overlap', async () => {
      let asked = 0;
      const countingLock: SessionLock = (task) => {
        asked++;
        return task();
      };
      const api = new FakeApi().answer('/api/v1/auth/refresh', refreshed('access-2'));
      const browserSession = session(api, countingLock);

      await Promise.all([browserSession.refresh(), browserSession.refresh()]);

      expect(asked).toBe(1);
    });

    it('signs out locally at once, and sends the logout only once the lock is granted', async () => {
      const { lock, release } = lockHeldUntilReleased();
      const api = new FakeApi().answer('/api/v1/auth/logout', () => new Response(null, { status: 204 }));
      const browserSession = session(api, lock);
      browserSession.signedIn(tokens('access-1'));

      const signOut = browserSession.signOut();
      await aMacrotask();

      expect(browserSession.isSignedIn()).toBe(false);
      expect(api.seen).toHaveLength(0);

      release();
      await signOut;
      expect(api.to('/api/v1/auth/logout')).toHaveLength(1);
    });

    it('sends the logout without waiting for the answer of a refresh that holds no lock', async () => {
      const pending = deferred();
      const api = new FakeApi()
        .answer('/api/v1/auth/refresh', () => pending.promise)
        .answer('/api/v1/auth/logout', () => new Response(null, { status: 204 }));
      const browserSession = session(api, throughTheLock);
      browserSession.signedIn(tokens('access-1'));

      const refresh = browserSession.refresh();
      await browserSession.signOut();

      expect(api.to('/api/v1/auth/logout')).toHaveLength(1);
      pending.resolve(json(200, tokens('access-2')));
      await expect(refresh).resolves.toBe('refused');
    });

    describe('by default', () => {
      afterEach(() => {
        vi.unstubAllGlobals();
      });

      it('goes through navigator.locks, under one name for the refresh and the logout', async () => {
        const names: string[] = [];
        vi.stubGlobal('navigator', {
          locks: {
            request: (name: string, task: () => Promise<unknown>) => {
              names.push(name);
              return task();
            },
          },
        });
        const api = new FakeApi()
          .answer('/api/v1/auth/refresh', refreshed('access-2'))
          .answer('/api/v1/auth/logout', () => new Response(null, { status: 204 }));
        const browserSession = session(api);

        await browserSession.refresh();
        await browserSession.signOut();

        expect(names).toHaveLength(2);
        expect(names[0]).not.toBe('');
        expect(names[1]).toBe(names[0]);
      });

      it('lets a logout wait for the refresh of its own page when the browser has no locks', async () => {
        vi.stubGlobal('navigator', {});
        const pending = deferred();
        const api = new FakeApi()
          .answer('/api/v1/auth/refresh', () => pending.promise)
          .answer('/api/v1/auth/logout', () => new Response(null, { status: 204 }));
        const browserSession = session(api);
        browserSession.signedIn(tokens('access-1'));

        const refresh = browserSession.refresh();
        const signOut = browserSession.signOut();
        await aMacrotask();
        expect(api.to('/api/v1/auth/logout')).toHaveLength(0);

        pending.resolve(json(200, tokens('access-2')));
        await Promise.all([refresh, signOut]);

        expect(api.seen.map((request) => new URL(request.url).pathname)).toEqual(['/api/v1/auth/refresh', '/api/v1/auth/logout']);
      });

      it('refreshes after a logout that failed, when the browser has no locks', async () => {
        vi.stubGlobal('navigator', {});
        const api = new FakeApi()
          .answer('/api/v1/auth/logout', () => new TypeError('Failed to fetch'))
          .answer('/api/v1/auth/refresh', refreshed('access-2'));
        const browserSession = session(api);

        await browserSession.signOut();

        await expect(browserSession.refresh()).resolves.toBe('signedIn');
      });
    });
  });

  describe('forgetting', () => {
    it('drops the access token and tells the listeners, without any call to the API', async () => {
      const api = new FakeApi();
      const browserSession = session(api);
      browserSession.signedIn(tokens('access-1'));
      const changes: boolean[] = [];
      browserSession.onChange((signedIn) => changes.push(signedIn));

      browserSession.forget();
      await aMacrotask();

      expect(browserSession.isSignedIn()).toBe(false);
      expect(browserSession.accessToken()).toBeUndefined();
      expect(changes).toEqual([false]);
      expect(api.seen).toHaveLength(0);
    });
  });

  it('stops telling a listener once it unsubscribed', () => {
    const browserSession = session(new FakeApi());
    const changes: boolean[] = [];
    const unsubscribe = browserSession.onChange((signedIn) => changes.push(signedIn));

    unsubscribe();
    browserSession.signedIn(tokens('access-1'));

    expect(changes).toEqual([]);
  });

  describe('storage', () => {
    const writes: string[] = [];

    function recordingStorage(name: string): Storage {
      return {
        length: 0,
        clear: () => writes.push(`${name}.clear`),
        getItem: () => null,
        key: () => null,
        removeItem: (key: string) => writes.push(`${name}.removeItem(${key})`),
        setItem: (key: string) => writes.push(`${name}.setItem(${key})`),
      };
    }

    beforeEach(() => {
      writes.length = 0;
      vi.stubGlobal('localStorage', recordingStorage('localStorage'));
      vi.stubGlobal('sessionStorage', recordingStorage('sessionStorage'));
    });

    afterEach(() => {
      vi.unstubAllGlobals();
    });

    it('never writes a token to web storage', async () => {
      const api = new FakeApi()
        .answer('/api/v1/auth/refresh', refreshed('access-2'), refused())
        .answer('/api/v1/auth/logout', () => new Response(null, { status: 204 }));
      const browserSession = session(api);

      browserSession.signedIn(tokens('access-1'));
      await browserSession.refresh();
      await browserSession.refresh();
      browserSession.signedIn(tokens('access-3'));
      await browserSession.signOut();

      expect(writes).toEqual([]);
    });
  });
});

describe('the session middleware', () => {
  it('sends the held access token as a bearer token, and none while signed out', async () => {
    const api = new FakeApi().answer('/api/v1/notes', ok(), ok());
    const browserSession = session(api);
    const notes = client(api, browserSession);

    await notes.GET('/api/v1/notes');
    browserSession.signedIn(tokens('access-1'));
    await notes.GET('/api/v1/notes');

    expect(api.seen.map((request) => request.headers.get('Authorization'))).toEqual([null, 'Bearer access-1']);
  });

  it.each(cookieModePaths)('asks for cookie mode on %s', async (path) => {
    const api = new FakeApi().answer(path, ok());
    const browserSession = session(api);
    browserSession.signedIn(tokens('access-1'));

    await client(api, browserSession).POST(path, { body: {} });

    expect(api.seen[0]?.headers.get('X-Refresh-Token-Mode')).toBe(refreshTokenModeHeader['X-Refresh-Token-Mode']);
    expect(api.seen[0]?.headers.has('Authorization')).toBe(false);
  });

  it.each(['/api/v1/notes', '/api/v1/auth/me', '/api/v1/auth/passkeys/sign-in/options', '/api/v1/auth/logout-all'])(
    'leaves the mode header off %s',
    async (path) => {
      const api = new FakeApi().answer(path, ok());

      await client(api, session(api)).POST(path, { body: {} });

      expect(api.seen[0]?.headers.has('X-Refresh-Token-Mode')).toBe(false);
    },
  );

  it('refreshes once on a 401 and replays the request with the new token', async () => {
    const api = new FakeApi()
      .answer('/api/v1/notes', unauthorized(), ok({ id: 'n-1' }))
      .answer('/api/v1/auth/refresh', refreshed('access-2'));
    const browserSession = session(api);
    browserSession.signedIn(tokens('access-1'));

    const { data, response } = await client(api, browserSession).POST('/api/v1/notes', { body: { title: 'Groceries' } });

    expect(response.status).toBe(200);
    expect(data).toEqual({ id: 'n-1' });
    const calls = api.to('/api/v1/notes');
    expect(calls.map((request) => request.headers.get('Authorization'))).toEqual(['Bearer access-1', 'Bearer access-2']);
    expect(api.bodies.filter((body) => body.includes('Groceries'))).toHaveLength(2);
  });

  it('retries once, not twice, when the replayed request is refused again', async () => {
    const api = new FakeApi()
      .answer('/api/v1/notes', unauthorized(), unauthorized(), ok())
      .answer('/api/v1/auth/refresh', refreshed('access-2'), refreshed('access-3'));
    const browserSession = session(api);
    browserSession.signedIn(tokens('access-1'));

    const { response } = await client(api, browserSession).GET('/api/v1/notes');

    expect(response.status).toBe(401);
    expect(api.to('/api/v1/notes')).toHaveLength(2);
    expect(api.to('/api/v1/auth/refresh')).toHaveLength(1);
  });

  it('answers the original 401 and signs out when the refresh is refused', async () => {
    const api = new FakeApi()
      .answer('/api/v1/notes', unauthorized())
      .answer('/api/v1/auth/refresh', refused());
    const browserSession = session(api);
    browserSession.signedIn(tokens('access-1'));

    const { response, error } = await client(api, browserSession).GET('/api/v1/notes');

    expect(response.status).toBe(401);
    expect(error).toMatchObject({ code: 'auth.unauthorized' });
    expect(api.to('/api/v1/notes')).toHaveLength(1);
    expect(browserSession.isSignedIn()).toBe(false);
  });

  it('answers the original 401 and keeps the session when the refresh is unavailable', async () => {
    const api = new FakeApi()
      .answer('/api/v1/notes', unauthorized(), ok())
      .answer('/api/v1/auth/refresh', () => json(500, { code: 'server.error', status: 500 }));
    const browserSession = session(api);
    browserSession.signedIn(tokens('access-1'));

    const { response } = await client(api, browserSession).GET('/api/v1/notes');

    expect(response.status).toBe(401);
    expect(api.to('/api/v1/notes')).toHaveLength(1);
    expect(browserSession.accessToken()).toBe('access-1');
  });

  it('hands back a 401 that asks for a new sign-in without refreshing, since a refresh keeps the sign-in time', async () => {
    const reAuthenticationRequired = () => () =>
      new Response(JSON.stringify({ code: 'auth.account.reAuthenticationRequired', status: 401 }), {
        status: 401,
        headers: {
          'Content-Type': 'application/problem+json',
          'WWW-Authenticate': 'Bearer error="insufficient_user_authentication", max_age=300',
        },
      });
    const api = new FakeApi().answer('/api/v1/auth/delete-account', reAuthenticationRequired());
    const browserSession = session(api);
    browserSession.signedIn(tokens('access-1'));

    const { response, error } = await client(api, browserSession).POST('/api/v1/auth/delete-account', { body: {} });

    expect(response.status).toBe(401);
    expect(error).toMatchObject({ code: 'auth.account.reAuthenticationRequired' });
    expect(api.to('/api/v1/auth/delete-account')).toHaveLength(1);
    expect(api.to('/api/v1/auth/refresh')).toHaveLength(0);
    expect(browserSession.isSignedIn()).toBe(true);
  });

  it('never refreshes on a 401 from a sign-in, refresh or logout call', async () => {
    const api = new FakeApi().answer('/api/v1/auth/login', unauthorized());
    const browserSession = session(api);

    const { response } = await client(api, browserSession).POST('/api/v1/auth/login', { body: {} });

    expect(response.status).toBe(401);
    expect(api.to('/api/v1/auth/refresh')).toHaveLength(0);
  });

  it('shares one refresh between calls refused at the same time', async () => {
    const pending = deferred();
    const api = new FakeApi()
      .answer('/api/v1/notes', unauthorized(), unauthorized(), ok(), ok())
      .answer('/api/v1/auth/refresh', () => pending.promise);
    const browserSession = session(api);
    browserSession.signedIn(tokens('access-1'));
    const notes = client(api, browserSession);

    const calls = Promise.all([notes.GET('/api/v1/notes'), notes.GET('/api/v1/notes')]);
    await vi.waitFor(() => {
      expect(api.to('/api/v1/auth/refresh')).toHaveLength(1);
    });
    pending.resolve(json(200, tokens('access-2')));
    const answers = await calls;

    expect(answers.map(({ response }) => response.status)).toEqual([200, 200]);
    expect(api.to('/api/v1/auth/refresh')).toHaveLength(1);
  });

  it('replays without refreshing when another call already renewed the token', async () => {
    const api = new FakeApi().answer('/api/v1/notes', () => {
      browserSession.signedIn(tokens('access-2'));
      return json(401, { code: 'auth.unauthorized' });
    }, ok());
    const browserSession = session(api);
    browserSession.signedIn(tokens('access-1'));

    const { response } = await client(api, browserSession).GET('/api/v1/notes');

    expect(response.status).toBe(200);
    expect(api.to('/api/v1/auth/refresh')).toHaveLength(0);
    expect(api.to('/api/v1/notes').map((request) => request.headers.get('Authorization')))
      .toEqual(['Bearer access-1', 'Bearer access-2']);
  });
});

describe('the server session middleware', () => {
  it('sends X-CSRF on every call, which the server of a server-rendered app requires on a call that changes state', async () => {
    const api = new FakeApi().answer('/api/v1/notes', ok(), ok());
    const server = createApiClient<TestPaths>({ baseUrl: 'http://app.test', fetch: api.fetch, middleware: [serverSessionMiddleware()] });

    await server.GET('/api/v1/notes');
    await server.POST('/api/v1/notes', { body: {} });

    expect(api.seen.map((request) => request.headers.get('X-CSRF'))).toEqual(['1', '1']);
    expect(api.seen.map((request) => request.headers.get('Authorization'))).toEqual([null, null]);
  });
});
