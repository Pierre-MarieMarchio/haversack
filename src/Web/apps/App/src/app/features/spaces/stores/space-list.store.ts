import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { setAllEntities, withEntities } from '@ngrx/signals/entities';
import type { SpaceSummary } from '../models/space.model';
import { SPACES_PORT } from '../ports/spaces.port';

interface SpaceListState {
  readonly status: 'loading' | 'loaded' | 'unavailable';
}

export const SpaceListStore = signalStore(
  withState<SpaceListState>({ status: 'loading' }),
  withEntities<SpaceSummary>(),
  withMethods((store, port = inject(SPACES_PORT)) => ({
    async load(): Promise<void> {
      patchState(store, { status: 'loading' });
      const outcome = await port.list();

      if (outcome.status === 'listed') {
        patchState(store, setAllEntities(outcome.spaces), { status: 'loaded' });
      } else {
        patchState(store, { status: 'unavailable' });
      }
    },
  })),
);
