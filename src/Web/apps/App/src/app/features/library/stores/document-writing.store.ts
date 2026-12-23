import { DestroyRef, inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import type { DocumentContent } from '../models/document.model';
import { LIBRARY_PORT } from '../ports/library.port';
import { isSameContent } from '../rules/content.rules';
import { OpenDocumentStore } from './open-document.store';

const delayAfterTyping = 2000;

export type WritingStatus = 'saving' | 'saved' | 'tooLarge' | 'changedElsewhere' | 'failed';

// `behind`: the server holds an earlier send of ours, so only the version was out of date.
type SendResult = Exclude<WritingStatus, 'saving'> | 'refused' | 'behind';

interface DocumentWritingState {
  readonly status: WritingStatus;
}

/** What is written on the document open when this store is made, until the server keeps it. */
export const DocumentWritingStore = signalStore(
  withState<DocumentWritingState>({ status: 'saved' }),
  withMethods((store, port = inject(LIBRARY_PORT), opened = inject(OpenDocumentStore)) => {
    const destroyRef = inject(DestroyRef);
    const spaceId = opened.spaceId();
    const document = opened.document();

    if (spaceId === null || document === null) {
      throw new Error('DocumentWritingStore is made once a document is open.');
    }

    const target = { spaceId, documentId: document.id };
    let saved = document.content;
    let waiting: DocumentContent | undefined;
    // It may have reached the server: only sending it again, as it was, tells a lost answer from another's change.
    let unanswered: DocumentContent | undefined;
    // A later refusal says nothing of the attempt that got no answer: the server may hold any of these.
    const maybeKept = new Set<DocumentContent>();
    let delay: ReturnType<typeof setTimeout> | undefined;
    let sending: Promise<boolean> | undefined;
    let isClosed = false;
    const givenUp = new AbortController();

    destroyRef.onDestroy(close);

    function close(): void {
      isClosed = true;
      stopDelay();
    }

    function stopDelay(): void {
      clearTimeout(delay);
      delay = undefined;
    }

    function takeNext(): DocumentContent | undefined {
      if (unanswered !== undefined) {
        return unanswered;
      }

      const content = waiting;
      waiting = undefined;

      // While the server may hold a lost send, the last confirmed save no longer says what it holds.
      const isAlreadyThere = content !== undefined && maybeKept.size === 0 && isSameContent(content, saved);

      return isAlreadyThere ? undefined : content;
    }

    /** Resolves to whether all that was written is saved. */
    function send(): Promise<boolean> {
      if (isClosed || store.status() === 'changedElsewhere') {
        return Promise.resolve(false);
      }

      if (sending === undefined) {
        const content = takeNext();

        if (content === undefined) {
          patchState(store, { status: 'saved' });
          return Promise.resolve(true);
        }

        sending = sendNext(content);
      }

      return sending;
    }

    async function sendNext(content: DocumentContent): Promise<boolean> {
      patchState(store, { status: 'saving' });
      const result = await save(content);
      sending = undefined;
      unanswered = result === 'failed' ? content : undefined;

      if (result === 'failed') {
        maybeKept.add(content);
      }

      if (result === 'tooLarge' || result === 'refused' || result === 'behind') {
        waiting ??= content;
      }

      // The store is still saving: what waits goes next.
      if (result === 'behind') {
        return false;
      }

      if (result === 'saved') {
        saved = content;
        maybeKept.clear();

        // Written during the send.
        if (waiting !== undefined) {
          return false;
        }
      }

      // To the writer, a refusal reads as any other failure.
      patchState(store, { status: result === 'refused' ? 'failed' : result });

      return result === 'saved';
    }

    function hasMoreToSend(): boolean {
      return !isClosed && store.status() === 'saving';
    }

    async function sendAfterDelay(): Promise<void> {
      // What is already on its way goes first, whatever it answers.
      await sending;

      do {
        await send();
      } while (delay === undefined && hasMoreToSend());
    }

    async function save(content: DocumentContent): Promise<SendResult> {
      const version = opened.versionOf(target.documentId);

      if (version === undefined) {
        return 'failed';
      }

      const outcome = await port.saveContent(target.spaceId, target.documentId, content, version, givenUp.signal);

      // The same document may be open again: a late answer no longer says anything of it.
      if (isClosed) {
        return 'failed';
      }

      switch (outcome.status) {
        case 'saved':
          opened.keepVersion(target.documentId, outcome.version);
          return 'saved';
        case 'conflict':
          return readAgain(content);
        case 'refused':
        case 'tooLarge':
        case 'failed':
          return outcome.status;
      }
    }

    async function readAgain(sent: DocumentContent): Promise<SendResult> {
      const outcome = await port.readDocument(target.spaceId, target.documentId, givenUp.signal);

      if (isClosed || outcome.status !== 'found') {
        return 'failed';
      }

      const held = outcome.document.content;
      const isSent = isSameContent(held, sent);

      if (!isSent && ![...maybeKept].some((content) => isSameContent(held, content))) {
        return 'changedElsewhere';
      }

      opened.keepVersion(target.documentId, outcome.version, outcome.document.title);

      if (isSent) {
        return 'saved';
      }

      saved = held;
      maybeKept.clear();

      return 'behind';
    }

    return {
      /** Cuts what is on its way, and nothing more is sent: the writer chose to lose it. */
      giveUp(): void {
        close();
        givenUp.abort();
      },
      write(content: DocumentContent): void {
        if (isClosed || store.status() === 'changedElsewhere') {
          return;
        }

        waiting = content;
        patchState(store, { status: 'saving' });
        stopDelay();
        delay = setTimeout(() => {
          delay = undefined;
          void sendAfterDelay();
        }, delayAfterTyping);
      },
      /** Sends now, for a retry or before leaving, and resolves to whether all is saved. */
      async flush(): Promise<boolean> {
        do {
          stopDelay();

          if (await send()) {
            return true;
          }
        } while (hasMoreToSend());

        return false;
      },
    };
  }),
);
