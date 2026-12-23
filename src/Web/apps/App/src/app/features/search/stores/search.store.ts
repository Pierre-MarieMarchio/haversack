import { computed, inject } from '@angular/core';
import { patchState, signalStore, withComputed, withMethods, withState } from '@ngrx/signals';
import { removeAllEntities, setAllEntities, withEntities } from '@ngrx/signals/entities';
import type { SearchResult } from '../models/search-result.model';
import { SEARCH_PORT } from '../ports/search.port';

interface SearchState {
  readonly askedText: string | null;
  readonly isSearching: boolean;
  readonly isClosed: boolean;
  /** Of the latest answer, not of the latest search: what is shown stays while the next answer is awaited. */
  readonly shown: 'nothing' | 'found' | 'nothingToSearch' | 'failed';
  readonly shownText: string;
  readonly totalCount: number;
  /** Since the last clearing. */
  readonly sentCount: number;
}

const noSearch: SearchState = {
  askedText: null,
  isSearching: false,
  isClosed: false,
  shown: 'nothing',
  shownText: '',
  totalCount: 0,
  sentCount: 0,
};

export const SearchStore = signalStore(
  withEntities<SearchResult>(),
  withState<SearchState>(noSearch),
  withComputed(({ askedText, isClosed }) => ({ isOpen: computed(() => askedText() !== null && !isClosed()) })),
  withMethods((store, port = inject(SEARCH_PORT)) => {
    let generation = 0;

    async function send(spaceId: string, text: string): Promise<void> {
      const asked = ++generation;
      patchState(store, {
        askedText: text,
        sentCount: store.sentCount() + 1,
        isSearching: true,
        shown: store.shown() === 'failed' ? 'nothing' : store.shown(),
      });

      const outcome = await port.searchTitles(spaceId, text);

      if (asked !== generation) {
        return;
      }

      const found = outcome.status === 'found' ? outcome : { results: [], totalCount: 0 };
      patchState(store, setAllEntities([...found.results]), {
        isSearching: false,
        shown: outcome.status,
        shownText: text,
        totalCount: found.totalCount,
      });
    }

    function clear(): void {
      generation++;
      patchState(store, removeAllEntities(), noSearch);
    }

    return {
      async search(spaceId: string, text: string): Promise<void> {
        patchState(store, { isClosed: false });

        if (store.askedText() !== text || store.shown() === 'failed') {
          await send(spaceId, text);
        }
      },
      async refresh(spaceId: string): Promise<void> {
        const text = store.askedText();

        if (text === null) {
          return;
        }

        // Nothing is sent for a zone nobody looks at: dropped, its text goes out again when next asked.
        if (store.isClosed()) {
          clear();
          return;
        }

        await send(spaceId, text);
      },
      close(): void {
        patchState(store, { isClosed: true });
      },
      clear,
    };
  }),
);
