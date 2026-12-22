import { createApiClient } from '@haversack/api-client';
import { FakeApi, json, type Answer } from '../../../../testing/fake-api';
import type { SpaceDraft } from '../models/space.model';
import { OnlineSpaces } from './online-spaces';

const spacesPath = '/api/v1/spaces';
const spacePath = `${spacesPath}/a-space`;

const draft: SpaceDraft = {
  name: 'Les Brumes',
  description: 'Une enquête dans le brouillard.',
  gameSystem: 'Brindlewood',
  type: 'ONE_SHOT',
};
const space = {
  id: 'a-space',
  name: 'Les Brumes',
  description: 'Une enquête dans le brouillard.',
  gameSystem: 'Brindlewood',
  type: 'ONE_SHOT',
  createdAt: '2026-12-22T10:00:00Z',
  lastModifiedAt: null,
};

const created: Answer = () => json(201, space);
const inProgress: Answer = () => json(409, { code: 'idempotency.inProgress' });
const networkFailure: Answer = () => new TypeError('Failed to fetch');

function inTurn(...answers: Answer[]): Answer {
  return () => (answers.shift() ?? networkFailure)();
}

describe('OnlineSpaces', () => {
  let api: FakeApi;
  let spaces: OnlineSpaces;

  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['setTimeout'] });
    api = new FakeApi();
    spaces = new OnlineSpaces(createApiClient({ baseUrl: 'http://site.test', fetch: api.fetch }));
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  describe('create', () => {
    it('posts the space under its idempotency key', async () => {
      api.answer(spacesPath, created);

      await spaces.create(draft, 'a-key');

      const [request] = api.seen;
      expect(request.method).toBe('POST');
      expect(request.headers.get('Idempotency-Key')).toBe('a-key');
      expect(await request.json()).toEqual(draft);
    });

    it('gives the id of the space it created', async () => {
      api.answer(spacesPath, created);

      const outcome = await spaces.create(draft, 'a-key');

      expect(outcome).toEqual({ status: 'created', spaceId: 'a-space' });
    });

    it.each<[string, Answer]>([
      ['a network failure', networkFailure],
      ['a refused input', () => json(400, { code: 'request.validationFailed' })],
      ['a key used for something else', () => json(409, { code: 'idempotency.keyReused' })],
      ['too many requests', () => json(429, { code: 'rateLimit.exceeded' })],
      ['a server error', () => json(500, { code: 'unexpected' })],
      ['a proxy with no API behind it', () => new Response('<html>Bad Gateway</html>', { status: 502 })],
      ['a success that is no space', () => new Response('<html></html>', { status: 200 })],
    ])('is unavailable, without asking again, on %s', async (_name, answer) => {
      api.answer(spacesPath, answer);

      const outcome = await spaces.create(draft, 'a-key');

      expect(outcome).toEqual({ status: 'unavailable' });
      expect(api.seen).toHaveLength(1);
    });

    it('asks again a second later, under the same key, while the first request is still running', async () => {
      api.answer(spacesPath, inTurn(inProgress, inProgress, created));

      const creating = spaces.create(draft, 'a-key');
      await vi.advanceTimersByTimeAsync(999);
      expect(api.seen).toHaveLength(1);
      await vi.advanceTimersByTimeAsync(1);
      expect(api.seen).toHaveLength(2);
      await vi.advanceTimersByTimeAsync(1000);

      expect(await creating).toEqual({ status: 'created', spaceId: 'a-space' });
      expect(api.seen.map((request) => request.headers.get('Idempotency-Key'))).toEqual(['a-key', 'a-key', 'a-key']);
    });

    it('gives up after asking three more times', async () => {
      api.answer(spacesPath, inProgress);

      const creating = spaces.create(draft, 'a-key');
      await vi.advanceTimersByTimeAsync(60_000);

      expect(await creating).toEqual({ status: 'unavailable' });
      expect(api.seen).toHaveLength(4);
    });
  });

  describe('read', () => {
    it('gives the space the API holds', async () => {
      api.answer(spacePath, () => json(200, space));

      const outcome = await spaces.read('a-space');

      expect(outcome).toEqual({ status: 'found', space: { id: 'a-space', name: 'Les Brumes' } });
      expect(api.to(spacePath).map((request) => request.method)).toEqual(['GET']);
    });

    it.each<[string, Answer]>([
      ['a space that is not the caller’s', () => json(404, { code: 'space.notFound' })],
      ['an address that names no route', () => json(404, { code: 'route.notFound' })],
      ['a 404 that is no problem details', () => new Response('<html></html>', { status: 404 })],
      ['the empty identifier', () => json(400, { code: 'request.validationFailed' })],
    ])('finds nothing on %s', async (_name, answer) => {
      api.answer(spacePath, answer);

      const outcome = await spaces.read('a-space');

      expect(outcome).toEqual({ status: 'notFound' });
    });

    it.each<[string, Answer]>([
      ['a network failure', networkFailure],
      ['another bad request', () => new Response('<html>Bad Request</html>', { status: 400 })],
      ['a session that ended', () => json(401, { code: 'auth.unauthorized' })],
      ['too many requests', () => json(429, { code: 'rateLimit.exceeded' })],
      ['a server error', () => json(500, { code: 'unexpected' })],
      ['a success that is no space', () => new Response('<html></html>', { status: 200 })],
    ])('is unavailable on %s', async (_name, answer) => {
      api.answer(spacePath, answer);

      const outcome = await spaces.read('a-space');

      expect(outcome).toEqual({ status: 'unavailable' });
    });
  });
});
