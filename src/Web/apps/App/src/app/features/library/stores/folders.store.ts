import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { removeAllEntities, setAllEntities, withEntities } from '@ngrx/signals/entities';
import type { Folder } from '../models/folder.model';
import { LIBRARY_PORT } from '../ports/library.port';

interface FoldersState {
  readonly spaceId: string | null;
  readonly status: 'loading' | 'found' | 'notReady' | 'unavailable';
}

export const FoldersStore = signalStore(
  withEntities<Folder>(),
  withState<FoldersState>({ spaceId: null, status: 'loading' }),
  withMethods((store, port = inject(LIBRARY_PORT)) => {
    let generation = 0;

    return {
      async load(spaceId: string): Promise<void> {
        const asked = ++generation;
        patchState(store, removeAllEntities(), { spaceId, status: 'loading' });

        const outcome = await port.listFolders(spaceId);

        if (asked !== generation) {
          return;
        }

        patchState(store, setAllEntities(outcome.status === 'found' ? [...outcome.folders] : []), { status: outcome.status });
      },
    };
  }),
);
