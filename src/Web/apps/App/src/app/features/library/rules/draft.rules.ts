/** A field saved without being asked, between what is written in it and what the server keeps. */
export interface Draft<T> {
  readonly kept: T;
  readonly waiting: T | undefined;
  /** Sent, with no answer yet or none at all: only sending it again, as it was, tells a lost answer from another's change. */
  readonly unanswered: T | undefined;
  /** A later refusal says nothing of the attempt that got no answer: the server may hold any of these. */
  readonly maybeKept: readonly T[];
  /** `stale`: with nothing written here to lose. A field changed elsewhere is never sent again. */
  readonly elsewhere: 'stale' | 'conflict' | null;
  readonly failure: 'tooLarge' | 'failed' | null;
}

export type SendAnswer = 'saved' | 'conflict' | 'tooLarge' | 'refused' | 'failed';

type Equality<T> = (one: T, other: T) => boolean;

export function draftOf<T>(kept: T): Draft<T> {
  return { kept, waiting: undefined, unanswered: undefined, maybeKept: [], elsewhere: null, failure: null };
}

export function written<T>(draft: Draft<T>, value: T): Draft<T> {
  return draft.elsewhere === null
    ? { ...draft, waiting: value, failure: null }
    : { ...draft, elsewhere: 'conflict' };
}

/** After a new keystroke, a departure or a retry, what failed may be sent again. */
export function retried<T>(draft: Draft<T>): Draft<T> {
  return { ...draft, failure: null };
}

export function isDue<T>({ elsewhere, failure, waiting, unanswered }: Draft<T>): boolean {
  return elsewhere === null && failure === null && (waiting !== undefined || unanswered !== undefined);
}

export function isUnsaved<T>({ elsewhere, waiting, unanswered }: Draft<T>): boolean {
  return elsewhere === 'conflict' || waiting !== undefined || unanswered !== undefined;
}

/** What goes next is `unanswered`, when there is something to send. */
export function taken<T>(draft: Draft<T>, isSame: Equality<T>): Draft<T> {
  if (draft.unanswered !== undefined) {
    return draft;
  }

  return { ...draft, waiting: undefined, unanswered: isToSend(draft, isSame) ? draft.waiting : undefined };
}

export function answered<T>(draft: Draft<T>, sent: T, answer: SendAnswer): Draft<T> {
  if (draft.elsewhere !== null) {
    return draft;
  }

  const maybeKept = draft.maybeKept.includes(sent) ? draft.maybeKept : [...draft.maybeKept, sent];
  const refused = { ...draft, unanswered: undefined, waiting: draft.waiting ?? sent };

  switch (answer) {
    case 'saved':
      return { ...draft, kept: sent, unanswered: undefined, maybeKept: [] };
    case 'conflict':
      // Refused on its version only: the server may already hold the same value, which the reading tells.
      return { ...refused, maybeKept };
    case 'tooLarge':
      return { ...refused, failure: 'tooLarge' };
    case 'refused':
      return { ...refused, failure: 'failed' };
    case 'failed':
      return { ...draft, maybeKept, failure: 'failed' };
  }
}

/** The server's value, read after a send was refused on its version, whichever field that send was of. */
export function reread<T>(draft: Draft<T>, held: T, isSame: Equality<T>): Draft<T> {
  if (draft.elsewhere !== null) {
    return draft;
  }

  const latest = draft.waiting ?? draft.unanswered;

  // Nothing written here is lost when the server already holds it, whoever wrote it.
  if (latest !== undefined && isSame(latest, held)) {
    return { ...draft, kept: latest, waiting: undefined, unanswered: undefined, maybeKept: [], failure: null };
  }

  const ours = [draft.kept, ...draft.maybeKept].find((value) => isSame(value, held));
  const read = { ...draft, kept: ours ?? held, waiting: latest, unanswered: undefined, maybeKept: [] };

  if (ours !== undefined) {
    return read;
  }

  return { ...read, elsewhere: isToSend(draft, isSame) ? 'conflict' : 'stale' };
}

// While the server may hold a lost send, the last confirmed save no longer says what it holds.
function isToSend<T>({ kept, waiting, unanswered, maybeKept }: Draft<T>, isSame: Equality<T>): boolean {
  return unanswered !== undefined || (waiting !== undefined && (maybeKept.length > 0 || !isSame(waiting, kept)));
}
