import { createApiClient } from '@haversack/api-client';
import { FakeApi, json, type Answer } from '../../../../testing/fake-api';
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

const document = { id: 'aria', folderId: 'characters', title: 'Aria', createdAt: '2026-12-21T10:00:00Z', lastModifiedAt: null };
const created: Answer = () => json(201, document);
const inProgress: Answer = () => json(409, { code: 'idempotency.inProgress' });

const networkFailure: Answer = () => new TypeError('Failed to fetch');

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
    it('gives the title and the folder of the document', async () => {
      api.answer(documentPath, () => json(200, document));

      const outcome = await library.readDocument('a-space', 'aria');

      expect(outcome).toEqual({ status: 'found', document: { id: 'aria', folderId: 'characters', title: 'Aria' } });
      expect(api.to(documentPath).map((request) => request.method)).toEqual(['GET']);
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
    ])('is unavailable on %s', async (_name, answer) => {
      api.answer(documentPath, answer);

      const outcome = await library.readDocument('a-space', 'aria');

      expect(outcome).toEqual({ status: 'unavailable' });
    });
  });
});
