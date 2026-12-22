import { createApiClient } from '@haversack/api-client';
import { FakeApi, json, type Answer } from '../../../../testing/fake-api';
import { OnlineLibrary } from './online-library';

const foldersPath = '/api/v1/spaces/a-space/folders';

const characters = { id: 'characters', name: 'Personnages', isUnsorted: false };
const unsorted = { id: 'unsorted', name: 'Non classés', isUnsorted: true };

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
});
