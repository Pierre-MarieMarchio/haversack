import { inject } from '@angular/core';
import { patchState, signalStore, withHooks, withMethods, withState } from '@ngrx/signals';
import { SESSION_PORT } from '../../../core/session/ports/session.port';
import type { Space } from '../models/space.model';
import { SPACES_PORT } from '../ports/spaces.port';

interface OpenSpaceState {
  readonly status: 'closed' | 'loading' | 'open' | 'notFound' | 'unavailable';
  readonly space: Space | null;
}

const closedSpace: OpenSpaceState = { status: 'closed', space: null };

export const OpenSpaceStore = signalStore(
  { providedIn: 'root' },
  withState<OpenSpaceState>(closedSpace),
  withMethods((store, port = inject(SPACES_PORT)) => {
    let generation = 0;

    return {
      async open(spaceId: string): Promise<void> {
        const asked = ++generation;
        patchState(store, { status: 'loading', space: null });

        const outcome = await port.read(spaceId);

        if (asked !== generation) {
          return;
        }

        patchState(
          store,
          outcome.status === 'found' ? { status: 'open', space: outcome.space } : { status: outcome.status, space: null },
        );
      },
      close(): void {
        generation++;
        patchState(store, closedSpace);
      },
    };
  }),
  withHooks((store, session = inject(SESSION_PORT)) => {
    let stopListening: (() => void) | undefined;

    return {
      onInit() {
        stopListening = session.onSignedOut(() => {
          store.close();
        });
      },
      onDestroy() {
        stopListening?.();
      },
    };
  }),
);
