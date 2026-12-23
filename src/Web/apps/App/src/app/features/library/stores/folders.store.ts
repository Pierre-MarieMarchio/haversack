import { computed, inject } from '@angular/core';
import { Router } from '@angular/router';
import { patchState, signalStore, withComputed, withMethods, withState } from '@ngrx/signals';
import { removeAllEntities, setAllEntities, withEntities } from '@ngrx/signals/entities';
import type { Folder } from '../models/folder.model';
import { LIBRARY_PORT } from '../ports/library.port';
import { folderAddress } from '../rules/folder.rules';

interface FoldersState {
  readonly spaceId: string | null;
  readonly status: 'loading' | 'found' | 'notReady' | 'unavailable';
}

export const FoldersStore = signalStore(
  withEntities<Folder>(),
  withState<FoldersState>({ spaceId: null, status: 'loading' }),
  withComputed(({ entities, spaceId }, router = inject(Router)) => ({
    /** Null while the address names none of the folders held, those of another space included. */
    openFolder: computed(() => {
      const url = router.lastSuccessfulNavigation()?.finalUrl;
      const path = url && router.serializeUrl(url).split(/[?#]/, 1)[0];
      const heldSpaceId = spaceId();

      return (
        entities().find(({ id }) => heldSpaceId !== null && folderAddress(heldSpaceId, id).join('/') === path) ?? null
      );
    }),
  })),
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
      /** Reads the same folders again without emptying the screen: a failure leaves those shown. */
      async refresh(): Promise<void> {
        const spaceId = store.spaceId();

        // A reading under way brings them anyway, and a new generation would drop its answer.
        if (spaceId === null || store.status() !== 'found') {
          return;
        }

        const asked = ++generation;
        const outcome = await port.listFolders(spaceId);

        if (asked === generation && outcome.status === 'found') {
          patchState(store, setAllEntities([...outcome.folders]));
        }
      },
    };
  }),
);
