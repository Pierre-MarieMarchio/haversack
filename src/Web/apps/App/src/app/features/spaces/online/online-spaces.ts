import { isProblemDetails, type ApiClient, type components } from '@haversack/api-client';
import { retryWhileInProgress } from '../../../core/idempotency/online/retry-while-in-progress';
import type { SpaceDraft, SpaceSummary } from '../models/space.model';
import type { CreateSpaceOutcome, ListSpacesOutcome, ReadSpaceOutcome, SpacesPort } from '../ports/spaces.port';

export class OnlineSpaces implements SpacesPort {
  constructor(private readonly api: ApiClient) {}

  async create(draft: SpaceDraft, idempotencyKey: string): Promise<CreateSpaceOutcome> {
    const answer = await retryWhileInProgress(() => this.post(draft, idempotencyKey));

    return answer?.data === undefined ? { status: 'unavailable' } : { status: 'created', spaceId: answer.data.id };
  }

  async read(spaceId: string): Promise<ReadSpaceOutcome> {
    const answer = await this.api.GET('/api/v1/spaces/{spaceId}', { params: { path: { spaceId } } }).catch(() => undefined);

    if (answer?.data !== undefined) {
      return { status: 'found', space: { id: answer.data.id, name: answer.data.name } };
    }

    return answer !== undefined && namesNoSpace(answer.response.status, answer.error)
      ? { status: 'notFound' }
      : { status: 'unavailable' };
  }

  async list(): Promise<ListSpacesOutcome> {
    const answer = await this.api
      .GET('/api/v1/spaces', { params: { query: { PageSize: 100 } } })
      .catch(() => undefined);

    return answer?.data === undefined
      ? { status: 'unavailable' }
      : { status: 'listed', spaces: answer.data.items.flatMap(toSpaceSummaries) };
  }

  private post(draft: SpaceDraft, idempotencyKey: string) {
    return this.api
      .POST('/api/v1/spaces', { body: draft, headers: { 'Idempotency-Key': idempotencyKey } })
      .catch(() => undefined);
  }
}

function toSpaceSummaries({ id, name, type }: components['schemas']['SpaceSummaryResponse']): SpaceSummary[] {
  return type === 'CAMPAIGN' || type === 'ONE_SHOT' ? [{ id, name, type }] : [];
}

// The API answers 400, and not 404, to the empty identifier.
function namesNoSpace(status: number, error: unknown): boolean {
  return status === 404 || (status === 400 && isProblemDetails(error) && error.code === 'request.validationFailed');
}
