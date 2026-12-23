import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { removeAllEntities, setAllEntities, withEntities } from '@ngrx/signals/entities';
import type { DocumentSummary } from '../models/document.model';
import { LIBRARY_PORT } from '../ports/library.port';

interface DocumentsState {
  readonly folderId: string | null;
  readonly page: number;
  readonly status: 'loading' | 'found' | 'beyondLast' | 'notFound' | 'unavailable';
  readonly totalPages: number;
  readonly totalCount: number;
}

export const DocumentsStore = signalStore(
  withEntities<DocumentSummary>(),
  withState<DocumentsState>({ folderId: null, page: 1, status: 'loading', totalPages: 0, totalCount: 0 }),
  withMethods((store, port = inject(LIBRARY_PORT)) => {
    let generation = 0;

    return {
      async load(spaceId: string, folderId: string, page: number): Promise<void> {
        const asked = ++generation;
        patchState(store, removeAllEntities(), { folderId, page, status: 'loading' });

        const outcome = await port.listDocuments(spaceId, folderId, page);

        if (asked !== generation) {
          return;
        }

        if (outcome.status !== 'found') {
          patchState(store, { status: outcome.status });
          return;
        }

        const { documents, totalPages, totalCount } = outcome;
        const status = outcome.page > Math.max(totalPages, 1) ? 'beyondLast' : 'found';
        patchState(store, setAllEntities([...documents]), { status, totalPages, totalCount });
      },
    };
  }),
);
