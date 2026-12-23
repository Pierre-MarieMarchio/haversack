import { isProblemDetails, type ApiClient } from '@haversack/api-client';
import type { SearchOutcome, SearchPort } from '../ports/search.port';

export class OnlineSearch implements SearchPort {
  constructor(private readonly api: ApiClient) {}

  async searchTitles(spaceId: string, text: string): Promise<SearchOutcome> {
    const answer = await this.api
      .POST('/api/v1/spaces/{spaceId}/search', { params: { path: { spaceId } }, body: { text } })
      .catch(() => undefined);
    const data = answer?.data;

    if (data?.results !== undefined) {
      return {
        status: 'found',
        results: data.results.map(({ id, title, lastChangedAt }) => ({ id, title, lastChangedAt })),
        totalCount: Number(data.totalCount),
      };
    }

    const error = answer?.error;

    return isProblemDetails(error) && error.code === 'request.validationFailed'
      ? { status: 'nothingToSearch' }
      : { status: 'failed' };
  }
}
