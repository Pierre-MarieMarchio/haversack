import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { LIBRARY_PORT, type CreateDocumentOutcome } from '../ports/library.port';

interface NewDocumentState {
  /** Counts the openings of the form: each one is a send of its own. */
  readonly opening: number;
  readonly initialTitle: string;
  readonly status: 'idle' | 'sending' | 'limitReached' | 'failed';
}

export const NewDocumentStore = signalStore(
  withState<NewDocumentState>({ opening: 0, initialTitle: '', status: 'idle' }),
  withMethods((store, port = inject(LIBRARY_PORT)) => {
    let attempt: { readonly content: string; readonly idempotencyKey: string } | undefined;

    function idempotencyKeyFor(folderId: string, title: string): string {
      const content = JSON.stringify([folderId, title]);

      if (attempt?.content !== content) {
        attempt = { content, idempotencyKey: crypto.randomUUID() };
      }

      return attempt.idempotencyKey;
    }

    return {
      open(title = ''): void {
        attempt = undefined;
        patchState(store, { opening: store.opening() + 1, initialTitle: title, status: 'idle' });
      },
      /** Answers `undefined`, and sends nothing, while this opening is already sending. */
      async create(spaceId: string, folderId: string, title: string): Promise<CreateDocumentOutcome | undefined> {
        if (store.status() === 'sending') {
          return undefined;
        }

        const opening = store.opening();
        patchState(store, { status: 'sending' });

        const outcome = await port.createDocument(spaceId, folderId, title, idempotencyKeyFor(folderId, title));

        if (store.opening() === opening) {
          patchState(store, { status: outcome.status === 'created' ? 'idle' : outcome.status });
        }

        return outcome;
      },
    };
  }),
);
