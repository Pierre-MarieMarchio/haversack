import { isProblemDetails, type ApiClient, type components } from '@haversack/api-client';
import type { SpaceDraft, SpaceSummary } from '../models/space.model';
import type {
  CreateSpaceOutcome,
  ListSpacesOutcome,
  ReadSpaceLimitOutcome,
  ReadSpaceOutcome,
  SpacesPort,
} from '../ports/spaces.port';

const retriesWhileInProgress = 3;
const retryDelayInMilliseconds = 1000;

export class OnlineSpaces implements SpacesPort {
  constructor(private readonly api: ApiClient) {}

  async create(draft: SpaceDraft, idempotencyKey: string): Promise<CreateSpaceOutcome> {
    let answer = await this.post(draft, idempotencyKey);

    for (let retry = 0; retry < retriesWhileInProgress && hasCode(answer?.error, 'idempotency.inProgress'); retry++) {
      await pause(retryDelayInMilliseconds);
      answer = await this.post(draft, idempotencyKey);
    }

    if (answer?.data !== undefined) {
      return { status: 'created', spaceId: answer.data.id };
    }

    return hasCode(answer?.error, 'space.limitReached') ? { status: 'limitReached' } : { status: 'unavailable' };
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

  async readLimit(): Promise<ReadSpaceLimitOutcome> {
    const answer = await this.api.GET('/api/v1/spaces/limit').catch(() => undefined);

    return answer?.data === undefined
      ? { status: 'unavailable' }
      : { status: 'read', spaceLimit: { active: Number(answer.data.active), limit: Number(answer.data.limit) } };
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

function hasCode(error: unknown, code: string): boolean {
  return isProblemDetails(error) && error.code === code;
}

// The API answers 400, and not 404, to the empty identifier.
function namesNoSpace(status: number, error: unknown): boolean {
  return status === 404 || (status === 400 && hasCode(error, 'request.validationFailed'));
}

function pause(milliseconds: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, milliseconds));
}
