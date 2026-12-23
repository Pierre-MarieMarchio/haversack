import { createApiClient } from '@haversack/api-client';
import { FakeApi, json, type Answer } from '../../../../testing/fake-api';
import { OnlineSearch } from './online-search';

const searchPath = '/api/v1/spaces/a-space/search';

const aria = { id: 'aria', title: 'Aria', lastChangedAt: '2026-12-22T10:00:00Z' };
const brom = { id: 'brom', title: 'Brom', lastChangedAt: '2026-12-20T10:00:00Z' };

describe('OnlineSearch', () => {
  let api: FakeApi;
  let search: OnlineSearch;

  beforeEach(() => {
    api = new FakeApi();
    search = new OnlineSearch(createApiClient({ baseUrl: 'http://site.test', fetch: api.fetch }));
  });

  it('sends the text in the body, never in the address, and gives the results in order with their total', async () => {
    api.answer(searchPath, () => json(200, { results: [aria, brom], totalCount: 23 }));

    const outcome = await search.searchTitles('a-space', '10 %');

    expect(outcome).toEqual({ status: 'found', results: [aria, brom], totalCount: 23 });
    expect(api.to(searchPath).map((request) => [request.method, new URL(request.url).search])).toEqual([['POST', '']]);
    expect(await api.seen[0].json()).toEqual({ text: '10 %' });
  });

  it('reads a total the API writes as text', async () => {
    api.answer(searchPath, () => json(200, { results: [], totalCount: '0' }));

    const outcome = await search.searchTitles('a-space', 'drakon');

    expect(outcome).toEqual({ status: 'found', results: [], totalCount: 0 });
  });

  it('says there is nothing to search when the API refuses the text', async () => {
    api.answer(searchPath, () => json(400, { code: 'request.validationFailed' }));

    const outcome = await search.searchTitles('a-space', '¨');

    expect(outcome).toEqual({ status: 'nothingToSearch' });
  });

  it.each<[string, Answer]>([
    ['a network failure', () => new TypeError('Failed to fetch')],
    ['a space that is not the caller’s', () => json(404, { code: 'space.notFound' })],
    ['another refusal of the request', () => json(400, { code: 'request.malformed' })],
    ['a session that ended', () => json(401, { code: 'auth.unauthorized' })],
    ['too many requests', () => json(429, { code: 'rateLimit.exceeded' })],
    ['a server error', () => json(500, { code: 'unexpected' })],
    ['a success that is no answer', () => new Response('<html></html>', { status: 200 })],
    ['a success that holds no results', () => json(200, {})],
  ])('fails on %s', async (_name, answer) => {
    api.answer(searchPath, answer);

    const outcome = await search.searchTitles('a-space', 'aria');

    expect(outcome).toEqual({ status: 'failed' });
    expect(api.seen).toHaveLength(1);
  });
});
