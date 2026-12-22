import type { SessionLock } from '@haversack/api-client';
import { SignedInMarker, signedInMarkerKey } from '../services/signed-in-marker';
import type { SignInOutcome } from '../ports/session.port';
import { OnlineSession } from './online-session';

const loginPath = '/api/v1/auth/login';
const refreshPath = '/api/v1/auth/refresh';
const logoutPath = '/api/v1/auth/logout';

type Answer = () => Response | Error | Promise<Response>;

class FakeApi {
  readonly seen: Request[] = [];
  private readonly answers = new Map<string, Answer>();

  answer(path: string, answer: Answer): this {
    this.answers.set(path, answer);
    return this;
  }

  readonly fetch = (input: RequestInfo | URL, init?: RequestInit): Promise<Response> => {
    const request = new Request(input, init);
    this.seen.push(request);

    const answer = this.answers.get(new URL(request.url).pathname)?.() ?? json(404, { code: 'test.unexpected' });

    return answer instanceof Error ? Promise.reject(answer) : Promise.resolve(answer);
  };

  to(path: string): Request[] {
    return this.seen.filter((request) => new URL(request.url).pathname === path);
  }
}

function json(status: number, body: unknown): Response {
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
}

const tokens = { accessToken: 'access', accessTokenExpiresAt: '2026-12-21T10:15:00Z', refreshTokenExpiresAt: '2026-12-28T10:00:00Z' };
const throughTheLock: SessionLock = (task) => task();

function onlineSession(api: FakeApi): OnlineSession {
  return new OnlineSession({ baseUrl: 'http://site.test', fetch: api.fetch, lock: throughTheLock });
}

function anotherTabSignsOut(): void {
  localStorage.removeItem(signedInMarkerKey);
  window.dispatchEvent(new StorageEvent('storage', { key: signedInMarkerKey, newValue: null, storageArea: localStorage }));
}

describe('OnlineSession', () => {
  const marker = new SignedInMarker();
  let api: FakeApi;
  let session: OnlineSession;

  beforeEach(() => {
    localStorage.clear();
    api = new FakeApi();
    session = onlineSession(api);
  });

  describe('restore', () => {
    it('calls nothing and stays signed out when no account signed in here', async () => {
      const outcome = await session.restore();

      expect(outcome).toBe('signedOut');
      expect(api.seen).toEqual([]);
    });

    it('refreshes once and signs in when the marker is there and the server renews', async () => {
      marker.set();
      api.answer(refreshPath, () => json(200, tokens));

      const outcome = await session.restore();

      expect(outcome).toBe('signedIn');
      expect(api.to(refreshPath)).toHaveLength(1);
      expect(marker.has()).toBe(true);
    });

    it('signs out and clears the marker when the server refuses to renew', async () => {
      marker.set();
      api.answer(refreshPath, () => json(401, { code: 'auth.refreshToken.invalid' }));

      const outcome = await session.restore();

      expect(outcome).toBe('signedOut');
      expect(marker.has()).toBe(false);
    });

    it.each<[string, Answer]>([
      ['a network failure', () => new TypeError('Failed to fetch')],
      ['too many requests', () => json(429, { code: 'rateLimit.exceeded' })],
      ['a server error', () => json(500, { code: 'unexpected' })],
    ])('is unavailable and keeps the marker on %s', async (_name, answer) => {
      marker.set();
      api.answer(refreshPath, answer);

      const outcome = await session.restore();

      expect(outcome).toBe('unavailable');
      expect(marker.has()).toBe(true);
    });
  });

  describe('signIn', () => {
    it.each<{ name: string; answer: Answer; expected: SignInOutcome }>([
      { name: '401', answer: () => json(401, { code: 'auth.login.invalidCredentials' }), expected: 'refused' },
      { name: '400', answer: () => json(400, { code: 'request.validationFailed' }), expected: 'refused' },
      { name: '429', answer: () => json(429, { code: 'rateLimit.exceeded' }), expected: 'tooManyRequests' },
      { name: '500', answer: () => json(500, { code: 'unexpected' }), expected: 'unavailable' },
      {
        name: '502 from a proxy with no API behind it',
        answer: () => new Response('<html>Bad Gateway</html>', { status: 502 }),
        expected: 'unavailable',
      },
      { name: '504', answer: () => new Response('', { status: 504 }), expected: 'unavailable' },
      { name: 'a network failure', answer: () => new TypeError('Failed to fetch'), expected: 'unavailable' },
      { name: 'a 200 that is no login answer', answer: () => new Response('<html></html>', { status: 200 }), expected: 'unavailable' },
      {
        name: 'a second factor required',
        answer: () => json(200, { status: 'twoFactorRequired', challengeToken: 'challenge' }),
        expected: 'twoFactorRequired',
      },
      { name: 'an authenticated answer', answer: () => json(200, { status: 'authenticated', tokens }), expected: 'signedIn' },
    ])('translates $name into $expected', async ({ answer, expected }) => {
      api.answer(loginPath, answer);

      const outcome = await session.signIn('ada@example.test', 'a password');

      expect(outcome).toBe(expected);
    });

    it('posts the credentials in cookie mode', async () => {
      api.answer(loginPath, () => json(401, { code: 'auth.login.invalidCredentials' }));

      await session.signIn('ada@example.test', 'a password');

      const [request] = api.to(loginPath);
      expect(request.method).toBe('POST');
      expect(request.headers.get('X-Refresh-Token-Mode')).toBe('cookie');
      expect(await request.json()).toEqual({ email: 'ada@example.test', password: 'a password' });
    });

    it('holds the account it signs in, whatever a renewal still in flight is answered', async () => {
      marker.set();
      let refuseTheRenewal: (response: Response) => void = () => undefined;
      api.answer(refreshPath, () => new Promise<Response>((settle) => (refuseTheRenewal = settle)));
      api.answer(loginPath, () => json(200, { status: 'authenticated', tokens }));

      const restoring = session.restore();
      await session.signIn('ada@example.test', 'a password');
      refuseTheRenewal(json(401, { code: 'auth.refreshToken.invalid' }));

      expect(await restoring).toBe('signedIn');
      expect(marker.has()).toBe(true);
    });

    it('is unavailable, and sets no marker, on a 200 whose status it does not know', async () => {
      api.answer(loginPath, () => json(200, { status: 'unknown' }));

      const outcome = await session.signIn('ada@example.test', 'a password');

      expect(outcome).toBe('unavailable');
      expect(marker.has()).toBe(false);
    });

    it('sets the marker once signed in, and only then', async () => {
      api.answer(loginPath, () => json(200, { status: 'twoFactorRequired', challengeToken: 'challenge' }));
      await session.signIn('ada@example.test', 'a password');
      expect(marker.has()).toBe(false);

      api.answer(loginPath, () => json(200, { status: 'authenticated', tokens }));
      await session.signIn('ada@example.test', 'a password');

      expect(marker.has()).toBe(true);
    });
  });

  describe('signOut', () => {
    it('removes the marker before it sends the logout, so that the other tabs leave at once', async () => {
      marker.set();
      let markerWhenLogoutLeft: boolean | undefined;
      api.answer(logoutPath, () => {
        markerWhenLogoutLeft = marker.has();
        return new Response(null, { status: 204 });
      });

      await session.signOut();

      expect(api.to(logoutPath)).toHaveLength(1);
      expect(markerWhenLogoutLeft).toBe(false);
    });
  });

  describe('when the server refuses to renew a session this tab holds', () => {
    it('removes the marker before it tells its listener', async () => {
      api.answer(loginPath, () => json(200, { status: 'authenticated', tokens }));
      api.answer(refreshPath, () => json(401, { code: 'auth.refreshToken.invalid' }));
      let markerWhenTold: boolean | undefined;
      const listener = vi.fn(() => {
        markerWhenTold = marker.has();
      });
      session.onSignedOut(listener);
      await session.signIn('ada@example.test', 'a password');

      await session.restore();

      expect(listener).toHaveBeenCalledTimes(1);
      expect(markerWhenTold).toBe(false);
    });

    it('does not tell its listener of a sign-in', async () => {
      api.answer(loginPath, () => json(200, { status: 'authenticated', tokens }));
      const listener = vi.fn();
      session.onSignedOut(listener);

      await session.signIn('ada@example.test', 'a password');

      expect(listener).not.toHaveBeenCalled();
    });

    it('tells a listener that subscribed after the sign-in, once', async () => {
      api.answer(loginPath, () => json(200, { status: 'authenticated', tokens }));
      api.answer(refreshPath, () => json(401, { code: 'auth.refreshToken.invalid' }));
      await session.signIn('ada@example.test', 'a password');
      const listener = vi.fn();
      session.onSignedOut(listener);

      await session.restore();

      expect(listener).toHaveBeenCalledTimes(1);
    });

    it('stops telling a listener that unsubscribed', async () => {
      api.answer(loginPath, () => json(200, { status: 'authenticated', tokens }));
      api.answer(refreshPath, () => json(401, { code: 'auth.refreshToken.invalid' }));
      await session.signIn('ada@example.test', 'a password');
      const listener = vi.fn();
      const stop = session.onSignedOut(listener);
      stop();

      await session.restore();

      expect(listener).not.toHaveBeenCalled();
    });
  });

  describe('when another tab signs out', () => {
    it('tells its listener, even when this tab holds no token', () => {
      const listener = vi.fn();
      session.onSignedOut(listener);

      anotherTabSignsOut();

      expect(listener).toHaveBeenCalledTimes(1);
    });

    it('tells its listener when this tab holds a token', async () => {
      api.answer(loginPath, () => json(200, { status: 'authenticated', tokens }));
      await session.signIn('ada@example.test', 'a password');
      const listener = vi.fn();
      session.onSignedOut(listener);

      anotherTabSignsOut();

      expect(listener).toHaveBeenCalledTimes(1);
    });

    it('forgets its token without a call, so that a renewal in flight does not sign this tab in again', async () => {
      marker.set();
      api.answer(refreshPath, () => json(200, tokens));
      session.onSignedOut(vi.fn());

      const restoring = session.restore();
      anotherTabSignsOut();

      expect(await restoring).toBe('signedOut');
      expect(api.seen.map((request) => new URL(request.url).pathname)).toEqual([refreshPath]);
    });

    it('stops telling a listener that unsubscribed', async () => {
      api.answer(loginPath, () => json(200, { status: 'authenticated', tokens }));
      await session.signIn('ada@example.test', 'a password');
      const listener = vi.fn();
      const stop = session.onSignedOut(listener);
      stop();

      anotherTabSignsOut();

      expect(listener).not.toHaveBeenCalled();
    });
  });
});
