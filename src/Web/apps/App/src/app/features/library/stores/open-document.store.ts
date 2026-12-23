import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import type { LibraryDocument } from '../models/document.model';
import { LIBRARY_PORT } from '../ports/library.port';

interface OpenDocumentState {
  readonly status: 'loading' | 'found' | 'notFound' | 'unavailable';
  readonly spaceId: string | null;
  readonly document: LibraryDocument | null;
  /** The only place the version of the open document lives: whatever writes the document reads it here. */
  readonly version: string | null;
}

export const OpenDocumentStore = signalStore(
  withState<OpenDocumentState>({ status: 'loading', spaceId: null, document: null, version: null }),
  withMethods((store, port = inject(LIBRARY_PORT)) => {
    let generation = 0;

    return {
      async open(spaceId: string, documentId: string): Promise<void> {
        const asked = ++generation;
        patchState(store, { status: 'loading', spaceId, document: null, version: null });

        const outcome = await port.readDocument(spaceId, documentId);

        if (asked !== generation) {
          return;
        }

        patchState(
          store,
          outcome.status === 'found'
            ? { status: outcome.status, document: outcome.document, version: outcome.version }
            : { status: outcome.status },
        );
      },
      /** Reads the open document again, only to know whether the server answers: nothing kept here changes. */
      async isServerAnswering(): Promise<boolean> {
        const spaceId = store.spaceId();
        const document = store.document();

        if (spaceId === null || document === null) {
          return false;
        }

        const outcome = await port.readDocument(spaceId, document.id);

        return outcome.status !== 'unavailable';
      },
      /** Answers `undefined` once another document took the place of this one. */
      versionOf(documentId: string): string | undefined {
        return store.document()?.id === documentId ? (store.version() ?? undefined) : undefined;
      },
      /** A newer version, after a save or a new reading, which also gives the title read with it. */
      keepVersion(documentId: string, version: string, title?: string): void {
        const document = store.document();

        if (document?.id !== documentId) {
          return;
        }

        patchState(store, { version });

        // The screen takes the focus for a new document: an unchanged title keeps the same one.
        if (title !== undefined && title !== document.title) {
          patchState(store, { document: { ...document, title } });
        }
      },
    };
  }),
);
