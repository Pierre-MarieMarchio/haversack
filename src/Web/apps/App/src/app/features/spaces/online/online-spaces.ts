import { isProblemDetails, type ApiClient } from '@haversack/api-client';
import type { SpaceDraft } from '../models/space.model';
import type { CreateSpaceOutcome, ReadSpaceOutcome, SpacesPort } from '../ports/spaces.port';

const retriesWhileInProgress = 3;
const retryDelayInMilliseconds = 1000;

export class OnlineSpaces implements SpacesPort {
  constructor(private readonly api: ApiClient) {}

  async create(draft: SpaceDraft, idempotencyKey: string): Promise<CreateSpaceOutcome> {
    let answer = await this.post(draft, idempotencyKey);

    for (let retry = 0; retry < retriesWhileInProgress && isInProgress(answer?.error); retry++) {
      await pause(retryDelayInMilliseconds);
      answer = await this.post(draft, idempotencyKey);
    }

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

  private post(draft: SpaceDraft, idempotencyKey: string) {
    return this.api
      .POST('/api/v1/spaces', { body: draft, headers: { 'Idempotency-Key': idempotencyKey } })
      .catch(() => undefined);
  }
}

function isInProgress(error: unknown): boolean {
  return isProblemDetails(error) && error.code === 'idempotency.inProgress';
}

// The API answers 400, and not 404, to the empty identifier.
function namesNoSpace(status: number, error: unknown): boolean {
  return status === 404 || (status === 400 && isProblemDetails(error) && error.code === 'request.validationFailed');
}

function pause(milliseconds: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, milliseconds));
}
