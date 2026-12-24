import { createApiClient, createBrowserSession, sessionMiddleware } from '@haversack/api-client';
import { FakeApi, json, type Answer } from '../../../../testing/fake-api';
import { fakeTheTimeLimit } from '../../../../testing/fake-delay';
import { OnlineLibrary } from './online-library';

const foldersPath = '/api/v1/spaces/a-space/folders';

const characters = { id: 'characters', name: 'Personnages', isUnsorted: false, documentCount: 3 };
const unsorted = { id: 'unsorted', name: 'Non classés', isUnsorted: true, documentCount: 0 };

const documentsPath = '/api/v1/spaces/a-space/folders/characters/documents';

const aria = { id: 'aria', title: 'Aria', createdAt: '2026-12-21T10:00:00Z', lastModifiedAt: null };
const brom = { id: 'brom', title: 'Brom', createdAt: '2026-12-20T10:00:00Z', lastModifiedAt: '2026-12-22T10:00:00Z' };

function pageOfDocuments(items: unknown[]) {
  return { items, page: 2, pageSize: 20, totalCount: 22, totalPages: 2, hasNextPage: false, nextCursor: null };
}

const createPath = '/api/v1/spaces/a-space/documents';
const documentPath = `${createPath}/aria`;
const contentPath = `${documentPath}/content`;

const blocks = [{ type: 'TEXT', content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Elfe' }] }] }];
const document = {
  id: 'aria',
  folderId: 'characters',
  title: 'Aria',
  contentFormat: 1,
  blocks,
  createdAt: '2026-12-21T10:00:00Z',
  lastModifiedAt: null,
};
const created: Answer = () => json(201, document);
const inProgress: Answer = () => json(409, { code: 'idempotency.inProgress' });

const networkFailure: Answer = () => new TypeError('Failed to fetch');

function tagged(response: Response, tag: string): Response {
  response.headers.set('ETag', tag);
  return response;
}

const readable: Answer = () => tagged(json(200, document), '"7"');
const saved: Answer = () => tagged(new Response(null, { status: 204 }), '"8"');

function inTurn(...answers: Answer[]): Answer {
  return () => (answers.shift() ?? networkFailure)();
}

describe('OnlineLibrary', () => {
  let api: FakeApi;
  let library: OnlineLibrary;

  beforeEach(() => {
    api = new FakeApi();
    library = new OnlineLibrary(createApiClient({ baseUrl: 'http://site.test', fetch: api.fetch }));
  });

  it('gives the folders of the space, in the order the API keeps', async () => {
    api.answer(foldersPath, () => json(200, { folders: [characters, unsorted] }));

    const outcome = await library.listFolders('a-space');

    expect(outcome).toEqual({ status: 'found', folders: [characters, unsorted] });
    expect(api.to(foldersPath).map((request) => request.method)).toEqual(['GET']);
  });

  it('reads a count the API writes as text', async () => {
    api.answer(foldersPath, () => json(200, { folders: [{ ...characters, documentCount: '3' }] }));

    const outcome = await library.listFolders('a-space');

    expect(outcome).toEqual({ status: 'found', folders: [characters] });
  });

  it('says that the folders are not ready, without asking again, on an empty list', async () => {
    api.answer(foldersPath, () => json(200, { folders: [] }));

    const outcome = await library.listFolders('a-space');

    expect(outcome).toEqual({ status: 'notReady' });
    expect(api.seen).toHaveLength(1);
  });

  it.each<[string, Answer]>([
    ['a network failure', networkFailure],
    ['a space that is not the caller’s', () => json(404, { code: 'space.notFound' })],
    ['a session that ended', () => json(401, { code: 'auth.unauthorized' })],
    ['too many requests', () => json(429, { code: 'rateLimit.exceeded' })],
    ['a server error', () => json(500, { code: 'unexpected' })],
    ['a success that is no list', () => new Response('<html></html>', { status: 200 })],
    ['a success that holds no folders', () => json(200, {})],
  ])('is unavailable, without asking again, on %s', async (_name, answer) => {
    api.answer(foldersPath, answer);

    const outcome = await library.listFolders('a-space');

    expect(outcome).toEqual({ status: 'unavailable' });
    expect(api.seen).toHaveLength(1);
  });

  it('asks for one page of a folder, at the size the API chooses, and gives its documents in order', async () => {
    api.answer(documentsPath, () => json(200, pageOfDocuments([aria, brom])));

    const outcome = await library.listDocuments('a-space', 'characters', 2);

    expect(outcome).toEqual({
      status: 'found',
      documents: [
        { id: 'aria', title: 'Aria' },
        { id: 'brom', title: 'Brom' },
      ],
      page: 2,
      totalPages: 2,
      totalCount: 22,
    });
    expect(api.to(documentsPath).map((request) => [request.method, new URL(request.url).search])).toEqual([['GET', '?Page=2']]);
  });

  it('reads the numbers of a page the API writes as text', async () => {
    api.answer(documentsPath, () => json(200, { ...pageOfDocuments([]), page: '2', totalPages: '2', totalCount: '22' }));

    const outcome = await library.listDocuments('a-space', 'characters', 2);

    expect(outcome).toMatchObject({ page: 2, totalPages: 2, totalCount: 22 });
  });

  it('says that the folder is not found on a 404', async () => {
    api.answer(documentsPath, () => json(404, { code: 'folder.notFound' }));

    const outcome = await library.listDocuments('a-space', 'characters', 1);

    expect(outcome).toEqual({ status: 'notFound' });
    expect(api.seen).toHaveLength(1);
  });

  it.each<[string, Answer]>([
    ['a network failure', networkFailure],
    ['a session that ended', () => json(401, { code: 'auth.unauthorized' })],
    ['too many requests', () => json(429, { code: 'rateLimit.exceeded' })],
    ['a server error', () => json(500, { code: 'unexpected' })],
    ['a success that is no page', () => new Response('<html></html>', { status: 200 })],
    ['a success that holds no items', () => json(200, {})],
  ])('cannot list the documents, without asking again, on %s', async (_name, answer) => {
    api.answer(documentsPath, answer);

    const outcome = await library.listDocuments('a-space', 'characters', 1);

    expect(outcome).toEqual({ status: 'unavailable' });
    expect(api.seen).toHaveLength(1);
  });

  describe('createDocument', () => {
    const create = () => library.createDocument('a-space', 'characters', 'Aria', 'a-key');

    beforeEach(() => {
      vi.useFakeTimers({ toFake: ['setTimeout'] });
    });

    afterEach(() => {
      vi.useRealTimers();
    });

    it('posts the title and the folder under the idempotency key', async () => {
      api.answer(createPath, created);

      await create();

      const [request] = api.seen;
      expect(request.method).toBe('POST');
      expect(request.headers.get('Idempotency-Key')).toBe('a-key');
      expect(await request.json()).toEqual({ folderId: 'characters', title: 'Aria' });
    });

    it('gives the id of the document it created', async () => {
      api.answer(createPath, created);

      const outcome = await create();

      expect(outcome).toEqual({ status: 'created', documentId: 'aria' });
    });

    it('says that the limit is reached, without asking again', async () => {
      api.answer(createPath, () => json(409, { code: 'document.limitReached' }));

      const outcome = await create();

      expect(outcome).toEqual({ status: 'limitReached' });
      expect(api.seen).toHaveLength(1);
    });

    it.each<[string, Answer]>([
      ['a network failure', networkFailure],
      ['a refused input', () => json(400, { code: 'request.validationFailed' })],
      ['a folder the space does not have', () => json(404, { code: 'folder.notFound' })],
      ['a limit that could not be checked in time', () => json(409, { code: 'document.limitBusy' })],
      ['a key used for something else', () => json(409, { code: 'idempotency.keyReused' })],
      ['a server error', () => json(500, { code: 'unexpected' })],
      ['a success that is no document', () => new Response('<html></html>', { status: 200 })],
      ['a success that holds no document', () => json(201, {})],
    ])('has failed, without asking again, on %s', async (_name, answer) => {
      api.answer(createPath, answer);

      const outcome = await create();

      expect(outcome).toEqual({ status: 'failed' });
      expect(api.seen).toHaveLength(1);
    });

    it('asks again under the same key while the first request is still running', async () => {
      api.answer(createPath, inTurn(inProgress, created));

      const creating = create();
      await vi.advanceTimersByTimeAsync(1000);

      expect(await creating).toEqual({ status: 'created', documentId: 'aria' });
      expect(api.seen.map((request) => request.headers.get('Idempotency-Key'))).toEqual(['a-key', 'a-key']);
    });
  });

  describe('readDocument', () => {
    it('gives the title, the folder, the content and the version of the document', async () => {
      api.answer(documentPath, readable);

      const outcome = await library.readDocument('a-space', 'aria');

      expect(outcome).toEqual({
        status: 'found',
        document: { id: 'aria', folderId: 'characters', title: 'Aria', content: { format: 1, blocks } },
        version: '"7"',
      });
      expect(api.to(documentPath).map((request) => request.method)).toEqual(['GET']);
    });

    it('reads a content format the API writes as text', async () => {
      api.answer(documentPath, () => tagged(json(200, { ...document, contentFormat: '1' }), '"7"'));

      const outcome = await library.readDocument('a-space', 'aria');

      expect(outcome).toMatchObject({ document: { content: { format: 1 } } });
    });

    it('gives a newer format and an unknown type of block as the server says them', async () => {
      const newer = [{ type: 'TABLE', content: [] }];
      api.answer(documentPath, () => tagged(json(200, { ...document, contentFormat: 2, blocks: newer }), '"7"'));

      const outcome = await library.readDocument('a-space', 'aria');

      expect(outcome).toMatchObject({ document: { content: { format: 2, blocks: newer } } });
    });

    it.each<[string, Answer]>([
      ['a document the space does not have', () => json(404, { code: 'document.notFound' })],
      ['a space that is not the caller’s', () => json(404, { code: 'space.notFound' })],
      ['the empty identifier', () => json(400, { code: 'request.validationFailed' })],
    ])('finds nothing on %s', async (_name, answer) => {
      api.answer(documentPath, answer);

      const outcome = await library.readDocument('a-space', 'aria');

      expect(outcome).toEqual({ status: 'notFound' });
    });

    it.each<[string, Answer]>([
      ['a network failure', networkFailure],
      ['another bad request', () => new Response('<html>Bad Request</html>', { status: 400 })],
      ['a session that ended', () => json(401, { code: 'auth.unauthorized' })],
      ['too many requests', () => json(429, { code: 'rateLimit.exceeded' })],
      ['a server error', () => json(500, { code: 'unexpected' })],
      ['a success that is no document', () => new Response('<html></html>', { status: 200 })],
      ['a success that holds no document', () => json(200, {})],
      ['a document without its version', () => json(200, document)],
    ])('is unavailable on %s', async (_name, answer) => {
      api.answer(documentPath, answer);

      const outcome = await library.readDocument('a-space', 'aria');

      expect(outcome).toEqual({ status: 'unavailable' });
    });
  });

  describe('saveContent', () => {
    const content = { format: 1, blocks };
    const save = () => library.saveContent('a-space', 'aria', content, '"7"', new AbortController().signal);

    it('puts the format and the blocks under the version they were written from', async () => {
      api.answer(contentPath, saved);

      await save();

      const [request] = api.seen;
      expect(request.method).toBe('PUT');
      expect(request.headers.get('If-Match')).toBe('"7"');
      expect(await request.json()).toEqual({ contentFormat: 1, blocks });
    });

    it('gives the new version of the document', async () => {
      api.answer(contentPath, saved);

      const outcome = await save();

      expect(outcome).toEqual({ status: 'saved', version: '"8"' });
    });

    it('sends back the strong form of a version a proxy weakened', async () => {
      api.answer(documentPath, () => tagged(json(200, document), 'W/"7"'));
      api.answer(contentPath, () => tagged(new Response(null, { status: 204 }), 'W/"8"'));
      const read = await library.readDocument('a-space', 'aria');
      const version = read.status === 'found' ? read.version : '';

      const outcome = await library.saveContent('a-space', 'aria', content, version, new AbortController().signal);

      expect(api.to(contentPath).map((request) => request.headers.get('If-Match'))).toEqual(['"7"']);
      expect(outcome).toEqual({ status: 'saved', version: '"8"' });
    });

    it.each<[string, string, Answer]>([
      ['a version no longer current', 'conflict', () => json(412, { code: 'precondition.failed' })],
      ['a write lost to another', 'conflict', () => json(409, { code: 'concurrency.conflict' })],
      ['blocks written by another at once', 'conflict', () => json(409, { code: 'uniqueness.conflict' })],
      ['a document above the limit', 'tooLarge', () => json(413, { code: 'document.tooLarge' })],
      ['a request above the limit of the server', 'tooLarge', () => json(413, { code: 'request.tooLarge' })],
      ['a request a proxy finds too large', 'tooLarge', () => new Response('<html></html>', { status: 413 })],
      ['a refused content', 'refused', () => json(400, { code: 'request.validationFailed' })],
      ['a session that ended', 'refused', () => json(401, { code: 'auth.unauthorized' })],
      ['a document the space does not have', 'refused', () => json(404, { code: 'document.notFound' })],
      ['a space that is not the caller’s', 'refused', () => json(404, { code: 'space.notFound' })],
      ['a version left out', 'refused', () => json(428, { code: 'precondition.required' })],
      ['too many requests', 'refused', () => json(429, { code: 'rateLimit.exceeded' })],
      ['a network failure', 'failed', networkFailure],
      ['a server error', 'failed', () => json(500, { code: 'unexpected' })],
      ['a server that cannot answer for now', 'failed', () => json(503, { code: 'unexpected' })],
      ['a proxy that lost the server', 'failed', () => new Response('<html></html>', { status: 502 })],
      ['a success without a new version', 'failed', () => new Response(null, { status: 204 })],
      ['a success the server does not give', 'failed', () => tagged(json(200, {}), '"8"')],
    ])('takes %s as %s, without asking again', async (_name, status, answer) => {
      api.answer(contentPath, answer);

      const outcome = await save();

      expect(outcome).toEqual({ status });
      expect(api.seen).toHaveLength(1);
    });
  });

  describe('saveTitle', () => {
    const save = () => library.saveTitle('a-space', 'aria', 'Aria la Grise', '"7"', new AbortController().signal);

    it('patches the title under the version it was written from', async () => {
      api.answer(documentPath, saved);

      await save();

      const [request] = api.seen;
      expect(request.method).toBe('PATCH');
      expect(request.headers.get('If-Match')).toBe('"7"');
      expect(request.headers.get('Content-Type')).toBe('application/json');
      expect(await request.json()).toEqual({ title: 'Aria la Grise' });
    });

    it('gives the new version of the document, in its strong form', async () => {
      api.answer(documentPath, () => tagged(new Response(null, { status: 204 }), 'W/"8"'));

      const outcome = await save();

      expect(outcome).toEqual({ status: 'saved', version: '"8"' });
    });

    it.each<[string, string, Answer]>([
      ['a version no longer current', 'conflict', () => json(412, { code: 'precondition.failed' })],
      ['a write lost to another', 'conflict', () => json(409, { code: 'concurrency.conflict' })],
      ['a refused title', 'refused', () => json(400, { code: 'request.validationFailed' })],
      ['a document the space does not have', 'refused', () => json(404, { code: 'document.notFound' })],
      ['a version left out', 'refused', () => json(428, { code: 'precondition.required' })],
      ['a network failure', 'failed', networkFailure],
      ['a server error', 'failed', () => json(500, { code: 'unexpected' })],
      ['a success without a new version', 'failed', () => new Response(null, { status: 204 })],
    ])('takes %s as %s, without asking again', async (_name, status, answer) => {
      api.answer(documentPath, answer);

      const outcome = await save();

      expect(outcome).toEqual({ status });
      expect(api.seen).toHaveLength(1);
    });
  });

  describe('with an answer that never comes', () => {
    const never: Answer = () => new Promise<Response>(() => undefined);
    const content = { format: 1, blocks };
    const kept = () => new AbortController().signal;

    beforeEach(() => {
      vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
      fakeTheTimeLimit();
    });

    afterEach(() => {
      vi.useRealTimers();
      vi.restoreAllMocks();
    });

    async function after3Minutes<T>(call: Promise<T>): Promise<T> {
      const answered = vi.fn<(outcome: T) => void>();
      void call.then(answered);
      await vi.advanceTimersByTimeAsync(179_999);
      expect(answered).not.toHaveBeenCalled();
      await vi.advanceTimersByTimeAsync(1);

      expect(answered).toHaveBeenCalledOnce();
      return answered.mock.calls[0][0];
    }

    it('gives up a send after 3 minutes, not knowing whether the server kept it', async () => {
      api.answer(contentPath, never);

      const outcome = await after3Minutes(library.saveContent('a-space', 'aria', content, '"7"', kept()));

      expect(outcome).toEqual({ status: 'failed' });
      expect(api.to(contentPath)[0].signal.aborted).toBe(true);
    });

    it('gives up a send of a title after 3 minutes, not knowing whether the server kept it', async () => {
      api.answer(documentPath, never);

      const outcome = await after3Minutes(library.saveTitle('a-space', 'aria', 'Aria', '"7"', kept()));

      expect(outcome).toEqual({ status: 'failed' });
      expect(api.to(documentPath)[0].signal.aborted).toBe(true);
    });

    it('gives up after 3 minutes a send whose token renewal does not answer', async () => {
      const session = createBrowserSession({ baseUrl: 'http://site.test', fetch: api.fetch });
      const signedIn = new OnlineLibrary(
        createApiClient({ baseUrl: 'http://site.test', fetch: api.fetch, middleware: [sessionMiddleware(session)] }),
      );
      api.answer(contentPath, () => new Response(null, { status: 401 })).answer('/api/v1/auth/refresh', never);

      const outcome = await after3Minutes(signedIn.saveContent('a-space', 'aria', content, '"7"', kept()));

      expect(outcome).toEqual({ status: 'failed' });
      expect(api.to('/api/v1/auth/refresh')).toHaveLength(1);
    });

    it('gives up after 3 minutes a reading that a send waits for', async () => {
      api.answer(documentPath, never);

      const outcome = await after3Minutes(library.readDocument('a-space', 'aria', kept()));

      expect(outcome).toEqual({ status: 'unavailable' });
    });

    it.each([
      ['a send', contentPath, (givenUp: AbortSignal) => library.saveContent('a-space', 'aria', content, '"7"', givenUp)],
      ['a send of a title', documentPath, (givenUp: AbortSignal) => library.saveTitle('a-space', 'aria', 'Aria', '"7"', givenUp)],
      ['a reading', documentPath, (givenUp: AbortSignal) => library.readDocument('a-space', 'aria', givenUp)],
    ])('cuts %s at once when it is given up', async (_call, path, call) => {
      api.answer(path, never);
      const givenUp = new AbortController();
      const answered = vi.fn<() => void>();
      void call(givenUp.signal).then(answered);
      await vi.advanceTimersByTimeAsync(0);

      givenUp.abort();
      await vi.advanceTimersByTimeAsync(0);

      expect(answered).toHaveBeenCalledOnce();
      expect(api.to(path)[0].signal.aborted).toBe(true);
    });

    it('lets the reading that opens a document take its time', async () => {
      api.answer(documentPath, never);
      const answered = vi.fn<() => void>();

      void library.readDocument('a-space', 'aria').then(answered);
      await vi.advanceTimersByTimeAsync(600_000);

      expect(answered).not.toHaveBeenCalled();
    });
  });
});
