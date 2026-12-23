import { computed, inject } from '@angular/core';
import { patchState, signalStore, withComputed, withMethods, withState } from '@ngrx/signals';
import type { SpaceLimit } from '../models/space.model';
import { SPACES_PORT } from '../ports/spaces.port';

interface SpaceLimitState {
  readonly spaceLimit: SpaceLimit | null;
}

export const SpaceLimitStore = signalStore(
  withState<SpaceLimitState>({ spaceLimit: null }),
  withComputed(({ spaceLimit }) => ({
    reached: computed(() => {
      const read = spaceLimit();
      return read !== null && read.active >= read.limit;
    }),
  })),
  withMethods((store, port = inject(SPACES_PORT)) => {
    let generation = 0;

    return {
      async load(): Promise<void> {
        const asked = ++generation;
        const outcome = await port.readLimit();

        if (asked !== generation) {
          return;
        }

        patchState(store, { spaceLimit: outcome.status === 'read' ? outcome.spaceLimit : null });
      },
    };
  }),
);
