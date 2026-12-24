import { computed, DestroyRef, inject } from '@angular/core';
import { patchState, signalStore, withComputed, withMethods, withState } from '@ngrx/signals';
import type { DocumentContent, LibraryDocument } from '../models/document.model';
import { LIBRARY_PORT, type SaveContentOutcome } from '../ports/library.port';
import { isSameContent } from '../rules/content.rules';
import { answered, draftOf, isDue, isUnsaved, reread, retried, taken, written, type Draft, type SendAnswer } from '../rules/draft.rules';
import { isSameTitle, titleProblemOf, type TitleProblem } from '../rules/title.rules';
import { OpenDocumentStore } from './open-document.store';

const delayAfterTyping = 2000;

export type WritingStatus = 'saving' | 'saved' | 'tooLarge' | 'changedElsewhere' | 'failed';

type LocalTitleProblem = Exclude<TitleProblem, 'changedElsewhere'> | null;

interface DocumentWritingState {
  readonly _target: { readonly spaceId: string; readonly documentId: string };
  readonly _textDraft: Draft<DocumentContent>;
  readonly _titleDraft: Draft<string>;
  /** What the field of the title shows. */
  readonly title: string;
  /** Said when the title would have gone, and it is not sent. */
  readonly _unsendableTitle: LocalTitleProblem;
}

function initialState(): DocumentWritingState {
  const opened = inject(OpenDocumentStore);
  const spaceId = opened.spaceId();
  const document = opened.document();

  if (spaceId === null || document === null) {
    throw new Error('DocumentWritingStore is made once a document is open.');
  }

  return {
    _target: { spaceId, documentId: document.id },
    _textDraft: draftOf(document.content),
    _titleDraft: draftOf(document.title),
    title: document.title,
    _unsendableTitle: null,
  };
}

function isTitleDue(draft: Draft<string>, unsendable: LocalTitleProblem): boolean {
  return unsendable === null && isDue(draft);
}

/** What is written on the document open when this store is made, until the server keeps it. */
export const DocumentWritingStore = signalStore(
  withState(initialState),
  withComputed(({ _textDraft, _titleDraft, _unsendableTitle }) => ({
    status: computed((): WritingStatus => {
      const text = _textDraft();
      const title = _titleDraft();

      if (text.elsewhere === 'conflict') {
        return 'changedElsewhere';
      }

      if (isDue(text) || isTitleDue(title, _unsendableTitle())) {
        return 'saving';
      }

      return text.failure ?? title.failure ?? 'saved';
    }),
    titleProblem: computed((): TitleProblem | null =>
      _titleDraft().elsewhere === 'conflict' ? 'changedElsewhere' : _unsendableTitle(),
    ),
    isAllSaved: computed(() => !isUnsaved(_textDraft()) && !isUnsaved(_titleDraft())),
  })),
  withMethods((store, port = inject(LIBRARY_PORT), opened = inject(OpenDocumentStore)) => {
    const destroyRef = inject(DestroyRef);
    const { spaceId, documentId } = store._target();
    let delay: ReturnType<typeof setTimeout> | undefined;
    let sending: Promise<void> | undefined;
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

    function restartDelay(): void {
      stopDelay();
      delay = setTimeout(() => {
        delay = undefined;
        void sendAfterDelay();
      }, delayAfterTyping);
    }

    function hasMoreToSend(): boolean {
      return !isClosed && (isDue(store._textDraft()) || isTitleDue(store._titleDraft(), store._unsendableTitle()));
    }

    function allowResend(): void {
      patchState(store, { _textDraft: retried(store._textDraft()), _titleDraft: retried(store._titleDraft()) });
    }

    /** One send at a time, the text first: a second caller waits for the one on its way. */
    function send(): Promise<void> | undefined {
      if (sending === undefined && hasMoreToSend()) {
        const next = isDue(store._textDraft()) ? sendText() : sendTitle();
        sending = next.finally(() => (sending = undefined));
      }

      return sending;
    }

    async function sendAfterDelay(): Promise<void> {
      // What is already on its way goes first, whatever it answers.
      await sending;
      allowResend();

      do {
        await send();
      } while (delay === undefined && hasMoreToSend());
    }

    /** Sends now, for a retry or before leaving, and resolves to whether all is saved. */
    async function flush(): Promise<boolean> {
      allowResend();

      do {
        stopDelay();
        await send();
      } while (hasMoreToSend());

      return store.isAllSaved();
    }

    async function sendText(): Promise<void> {
      const draft = taken(store._textDraft(), isSameContent);
      patchState(store, { _textDraft: draft });
      const content = draft.unanswered;

      if (content !== undefined) {
        await sendUnderVersion(
          (version) => port.saveContent(spaceId, documentId, content, version, givenUp.signal),
          (answer) => {
            patchState(store, { _textDraft: answered(store._textDraft(), content, answer) });
          },
        );
      }
    }

    async function sendTitle(): Promise<void> {
      const { waiting, unanswered } = store._titleDraft();
      const unsendable = unanswered === undefined && waiting !== undefined ? titleProblemOf(waiting) : null;

      if (unsendable !== null) {
        patchState(store, { _unsendableTitle: unsendable });
        return;
      }

      const draft = taken(store._titleDraft(), isSameTitle);
      patchState(store, { _titleDraft: draft });
      const typed = draft.unanswered;

      if (typed !== undefined) {
        const title = typed.trim();
        await sendUnderVersion(
          (version) => port.saveTitle(spaceId, documentId, title, version, givenUp.signal),
          (answer) => {
            patchState(store, { _titleDraft: answered(store._titleDraft(), typed, answer) });
          },
          title,
        );
      }
    }

    async function sendUnderVersion(
      call: (version: string) => Promise<SaveContentOutcome>,
      keep: (answer: SendAnswer) => void,
      sentTitle?: string,
    ): Promise<void> {
      const version = opened.versionOf(documentId);

      if (version === undefined) {
        keep('failed');
        return;
      }

      const outcome = await call(version);

      // The same document may be open again: a late answer no longer says anything of it.
      if (isClosed) {
        return;
      }

      if (outcome.status === 'conflict') {
        await readAgain(version, keep);
        return;
      }

      if (outcome.status === 'saved') {
        opened.keepVersion(documentId, outcome.version, sentTitle);
      }

      keep(outcome.status);
    }

    /** `version` is the one the refused send was made under. */
    async function readAgain(version: string, keep: (answer: SendAnswer) => void): Promise<void> {
      const reading = await port.readDocument(spaceId, documentId, givenUp.signal);

      if (isClosed) {
        return;
      }

      if (reading.status !== 'found') {
        keep('failed');
        return;
      }

      keep('conflict');
      takeReading(reading.document, reading.version);

      // With nothing moved since the send, sending again would be refused again, without end.
      if (reading.version === version) {
        keep('refused');
      } else {
        allowResend();
      }
    }

    function takeReading({ title, content }: LibraryDocument, version: string): void {
      opened.keepVersion(documentId, version, title);
      patchState(store, { _textDraft: reread(store._textDraft(), content, isSameContent) });
      const titleDraft = reread(store._titleDraft(), title, isSameTitle);
      // Unlike the text, a title changed elsewhere is shown: with nothing typed here, its field starts again from it.
      patchState(
        store,
        titleDraft.elsewhere === 'stale' ? { _titleDraft: draftOf(title), title } : { _titleDraft: titleDraft },
      );
    }

    return {
      /** Cuts what is on its way, and nothing more is sent: the writer chose to lose it. */
      giveUp(): void {
        close();
        givenUp.abort();
      },
      write(content: DocumentContent): void {
        if (isClosed) {
          return;
        }

        patchState(store, { _textDraft: written(store._textDraft(), content) });
        restartDelay();
      },
      writeTitle(title: string): void {
        if (isClosed) {
          return;
        }

        patchState(store, {
          title,
          _titleDraft: written(store._titleDraft(), title),
          // Once said, it follows what is typed.
          _unsendableTitle: store._unsendableTitle() === null ? null : titleProblemOf(title),
        });
        restartDelay();
      },
      leaveTitle(): void {
        const title = store.title();

        if (titleProblemOf(title) === null) {
          patchState(store, { title: title.trim() });
        }

        void flush();
      },
      flush,
    };
  }),
);
