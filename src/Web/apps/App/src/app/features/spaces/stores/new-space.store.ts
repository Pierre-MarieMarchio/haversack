import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import type { SpaceDraft } from '../models/space.model';
import { SPACES_PORT, type CreateSpaceOutcome } from '../ports/spaces.port';

interface NewSpaceState {
  readonly status: 'idle' | 'sending' | 'failed';
}

export const NewSpaceStore = signalStore(
  withState<NewSpaceState>({ status: 'idle' }),
  withMethods((store, port = inject(SPACES_PORT)) => {
    let attempt: { readonly content: string; readonly idempotencyKey: string } | undefined;

    // Kept from the first send, not from a failure: a second send can leave before the first answer.
    function idempotencyKeyFor(draft: SpaceDraft): string {
      const content = JSON.stringify(draft);

      if (attempt?.content !== content) {
        attempt = { content, idempotencyKey: crypto.randomUUID() };
      }

      return attempt.idempotencyKey;
    }

    return {
      async create(draft: SpaceDraft): Promise<CreateSpaceOutcome> {
        patchState(store, { status: 'sending' });
        const outcome = await port.create(draft, idempotencyKeyFor(draft));
        patchState(store, { status: outcome.status === 'created' ? 'idle' : 'failed' });
        return outcome;
      },
    };
  }),
);
