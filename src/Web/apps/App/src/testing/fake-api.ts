export type Answer = () => Response | Error | Promise<Response>;

export class FakeApi {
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

export function json(status: number, body: unknown): Response {
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
}

export const tokens = {
  accessToken: 'access',
  accessTokenExpiresAt: '2026-12-21T10:15:00Z',
  refreshTokenExpiresAt: '2026-12-28T10:00:00Z',
};
