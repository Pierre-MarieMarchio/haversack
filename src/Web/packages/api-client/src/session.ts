import type { Middleware } from 'openapi-fetch';
import {
  bearer,
  cookieModePaths,
  csrfHeader,
  csrfHeaderName,
  logoutPath,
  refreshPath,
  refreshTokenModeHeader,
  refreshTokenModeHeaderName,
} from './protocol.ts';

export function serverSessionMiddleware(): Middleware {
  return {
    onRequest({ request }) {
      request.headers.set(csrfHeaderName, csrfHeader[csrfHeaderName]);
      return request;
    },
  };
}

export interface SignedInTokens {
  accessToken: string;
  accessTokenExpiresAt: string;
}

export type RefreshOutcome = 'signedIn' | 'refused' | 'unavailable';

export type SessionLock = <T>(task: () => Promise<T>) => Promise<T>;

export interface BrowserSession {
  accessToken(): string | undefined;
  isSignedIn(): boolean;
  signedIn(tokens: SignedInTokens): void;
  refresh(): Promise<RefreshOutcome>;
  signOut(): Promise<void>;
  forget(): void;
  onChange(listener: (signedIn: boolean) => void): () => void;
}

export interface BrowserSessionOptions {
  readonly baseUrl?: string;
  readonly fetch?: typeof fetch;
  readonly lock?: SessionLock;
}

const lockName = 'haversack.session';

function defaultLock(): SessionLock {
  // Absent from an insecure context and from jsdom.
  const locks = navigator.locks as LockManager | undefined;

  if (locks !== undefined) {
    return (task) => locks.request(lockName, task);
  }

  let tail: Promise<unknown> = Promise.resolve();

  return (task) => {
    const run = tail.then(task);
    tail = run.catch(() => undefined);
    return run;
  };
}

export function withoutTrailingSlashes(value: string): string {
  let end = value.length;

  while (end > 0 && value[end - 1] === '/') {
    end--;
  }

  return value.slice(0, end);
}

export function createBrowserSession(options: BrowserSessionOptions = {}): BrowserSession {
  const baseUrl = withoutTrailingSlashes(options.baseUrl ?? '');
  const send = options.fetch ?? ((input: RequestInfo | URL, init?: RequestInit) => globalThis.fetch(input, init));
  const lock = options.lock ?? defaultLock();
  const listeners = new Set<(signedIn: boolean) => void>();

  let token: string | undefined;
  let generation = 0;
  let pending: Promise<RefreshOutcome> | undefined;

  function hold(next: string | undefined): void {
    const wasSignedIn = token !== undefined;
    token = next;

    if (wasSignedIn !== (token !== undefined)) {
      for (const listener of [...listeners]) {
        listener(token !== undefined);
      }
    }
  }

  function post(path: string): Promise<Response> {
    return send(baseUrl + path, {
      method: 'POST',
      headers: { ...refreshTokenModeHeader },
      credentials: 'same-origin',
    });
  }

  async function exchange(started: number): Promise<RefreshOutcome> {
    const response = await post(refreshPath).catch(() => undefined);
    const accessToken = response?.ok ? await readAccessToken(response) : undefined;

    if (started !== generation) {
      return token !== undefined ? 'signedIn' : 'refused';
    }

    if (response?.status === 401) {
      hold(undefined);
      return 'refused';
    }

    if (accessToken === undefined) {
      return 'unavailable';
    }

    hold(accessToken);
    return 'signedIn';
  }

  function forget(): void {
    generation++;
    hold(undefined);
  }

  return {
    accessToken: () => token,
    isSignedIn: () => token !== undefined,
    signedIn(tokens) {
      if (tokens.accessToken === '') {
        throw new Error('A sign-in answer carries an access token; this one is empty.');
      }

      generation++;
      hold(tokens.accessToken);
    },
    refresh() {
      const started = generation;
      pending ??= lock(() => exchange(started))
        .catch((): RefreshOutcome => 'unavailable')
        .finally(() => {
          pending = undefined;
        });

      return pending;
    },
    async signOut() {
      forget();

      try {
        await lock(() => post(logoutPath));
      } catch {
        return;
      }
    },
    forget,
    onChange(listener) {
      listeners.add(listener);

      return () => {
        listeners.delete(listener);
      };
    },
  };
}

export function sessionMiddleware(session: BrowserSession): Middleware {
  const retries = new Map<string, { readonly request: Request; readonly token: string | undefined }>();

  return {
    onRequest({ request, schemaPath, id }) {
      if (cookieModePaths.includes(schemaPath)) {
        request.headers.set(refreshTokenModeHeaderName, refreshTokenModeHeader[refreshTokenModeHeaderName]);
        return request;
      }

      const token = session.accessToken();

      if (token !== undefined) {
        request.headers.set('Authorization', bearer(token));
      }

      retries.set(id, { request: request.clone(), token });
      return request;
    },
    async onResponse({ response, id, options }) {
      const retry = retries.get(id);
      retries.delete(id);

      if (retry === undefined || response.status !== 401 || asksForANewSignIn(response)) {
        return response;
      }

      const current = session.accessToken();
      const renewed = (current !== undefined && current !== retry.token) || (await session.refresh()) === 'signedIn';
      const token = session.accessToken();

      if (!renewed || token === undefined) {
        return response;
      }

      retry.request.headers.set('Authorization', bearer(token));
      return options.fetch(retry.request);
    },
    onError({ id }) {
      retries.delete(id);
    },
  };
}

function asksForANewSignIn(response: Response): boolean {
  return response.headers.get('WWW-Authenticate')?.includes('insufficient_user_authentication') ?? false;
}

async function readAccessToken(response: Response): Promise<string | undefined> {
  try {
    const body: unknown = await response.json();

    const accessToken = typeof body === 'object' && body !== null && 'accessToken' in body ? body.accessToken : undefined;

    return typeof accessToken === 'string' && accessToken !== '' ? accessToken : undefined;
  } catch {
    return undefined;
  }
}
