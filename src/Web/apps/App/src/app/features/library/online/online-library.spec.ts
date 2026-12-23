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

const networkFailure: Answer = () => new TypeError('Failed to fetch');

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
});
