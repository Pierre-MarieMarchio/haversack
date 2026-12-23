import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import type { LibraryDocument } from '../models/document.model';
import { LIBRARY_PORT } from '../ports/library.port';

interface OpenDocumentState {
  readonly status: 'loading' | 'found' | 'notFound' | 'unavailable';
  readonly document: LibraryDocument | null;
}

export const OpenDocumentStore = signalStore(
  withState<OpenDocumentState>({ status: 'loading', document: null }),
  withMethods((store, port = inject(LIBRARY_PORT)) => {
    let generation = 0;

    return {
      async open(spaceId: string, documentId: string): Promise<void> {
        const asked = ++generation;
        patchState(store, { status: 'loading', document: null });

        const outcome = await port.readDocument(spaceId, documentId);

        if (asked !== generation) {
          return;
        }

        patchState(store, { status: outcome.status, document: outcome.status === 'found' ? outcome.document : null });
      },
    };
  }),
);
