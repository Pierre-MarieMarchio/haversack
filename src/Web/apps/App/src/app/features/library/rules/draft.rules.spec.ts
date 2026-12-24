import { answered, draftOf, isDue, isUnsaved, reread, retried, taken, written, type Draft } from './draft.rules';
import { isSameTitle } from './title.rules';

const sent = (draft: Draft<string>) => taken(draft, isSameTitle);
const readAs = (draft: Draft<string>, held: string) => reread(draft, held, isSameTitle);

function refusedOnVersion(value: string): Draft<string> {
  return answered(sent(written(draftOf('Aria'), value)), value, 'conflict');
}

function unanswered(value: string): Draft<string> {
  return answered(sent(written(draftOf('Aria'), value)), value, 'failed');
}

describe('a draft', () => {
  it('has nothing to send, and nothing unsaved, before anything is written', () => {
    const draft = draftOf('Aria');

    expect(isDue(draft)).toBe(false);
    expect(isUnsaved(draft)).toBe(false);
  });

  it('sends what was written, which stays unsaved until the server answers', () => {
    const draft = sent(written(draftOf('Aria'), 'Brom'));

    expect(draft.unanswered).toBe('Brom');
    expect(isUnsaved(draft)).toBe(true);
    expect(isUnsaved(answered(draft, 'Brom', 'saved'))).toBe(false);
  });

  it('sends nothing of what the server already holds', () => {
    const draft = sent(written(draftOf('Aria'), 'Aria '));

    expect(draft.unanswered).toBeUndefined();
    expect(isUnsaved(draft)).toBe(false);
  });

  it('sends a value with no answer again, as it was, before what was written since', () => {
    const draft = sent(retried(written(unanswered('Brom'), 'Cael')));

    expect(draft.unanswered).toBe('Brom');
    expect(draft.waiting).toBe('Cael');
  });

  it.each(['tooLarge', 'refused', 'failed'] as const)('does not send again by itself after %s', (answer) => {
    const draft = answered(sent(written(draftOf('Aria'), 'Brom')), 'Brom', answer);

    expect(isDue(draft)).toBe(false);
    expect(isUnsaved(draft)).toBe(true);
    expect(isDue(retried(draft))).toBe(true);
    expect(isDue(written(draft, 'Cael'))).toBe(true);
  });

  describe('read again after a send refused on its version', () => {
    it('sends what waits again when the server holds what it held', () => {
      const draft = readAs(refusedOnVersion('Brom'), 'Aria');

      expect(draft.elsewhere).toBeNull();
      expect(sent(draft).unanswered).toBe('Brom');
    });

    it('leaves a field that failed waiting for whoever allows it to go again', () => {
      const draft = readAs(unanswered('Brom'), 'Aria');

      expect(isDue(draft)).toBe(false);
      expect(sent(retried(draft)).unanswered).toBe('Brom');
    });

    it('says stale, with nothing unsaved, a field changed elsewhere with nothing written here', () => {
      const draft = readAs(draftOf('Aria'), 'Theirs');

      expect(draft.elsewhere).toBe('stale');
      expect(isUnsaved(draft)).toBe(false);
    });

    it('takes as nothing written a value returned to what the server held', () => {
      expect(readAs(written(draftOf('Aria'), 'Aria'), 'Theirs').elsewhere).toBe('stale');
    });

    it.each([
      ['waiting', written(draftOf('Aria'), 'Brom')],
      ['without an answer', unanswered('Brom')],
      ['refused', answered(sent(written(draftOf('Aria'), 'Brom')), 'Brom', 'refused')],
      ['refused on its version', refusedOnVersion('Brom')],
      ['under way again after a lost send', sent(retried(unanswered('Brom')))],
    ])('says a conflict for a field changed elsewhere with a value %s', (_name, draft) => {
      const read = readAs(draft, 'Theirs');

      expect(read.elsewhere).toBe('conflict');
      expect(isUnsaved(read)).toBe(true);
      expect(isDue(read)).toBe(false);
    });

    it.each(['Brom', 'Brom '])('is saved, with no conflict, when the server holds %o whose answer was lost', (typed) => {
      const draft = sent(readAs(unanswered(typed), 'Brom'));

      expect(draft.elsewhere).toBeNull();
      expect(draft.failure).toBeNull();
      expect(isUnsaved(draft)).toBe(false);
    });

    it.each(['Le garde', 'Le garde '])('is saved when the server already holds %o, waiting here and never sent', (typed) => {
      const draft = readAs(written(draftOf('Aria'), typed), 'Le garde');

      expect(draft.elsewhere).toBeNull();
      expect(isUnsaved(draft)).toBe(false);
      expect(sent(written(draft, 'Brom')).unanswered).toBe('Brom');
    });

    it('finds its own lost send in the server, and sends what was written since after it', () => {
      const draft = readAs(written(unanswered('Brom'), 'Cael'), 'Brom');

      expect(draft.elsewhere).toBeNull();
      expect(sent(draft).unanswered).toBe('Cael');
    });

    it('sends what was written since a send refused on its version, which the server already holds', () => {
      const draft = readAs(written(refusedOnVersion('Brom'), 'Cael'), 'Brom');

      expect(draft.elsewhere).toBeNull();
      expect(sent(draft).unanswered).toBe('Cael');
    });
  });

  describe('changed elsewhere', () => {
    it('turns a stale field into a conflict at the first value written', () => {
      const draft = written(readAs(draftOf('Aria'), 'Theirs'), 'Brom');

      expect(draft.elsewhere).toBe('conflict');
      expect(isUnsaved(draft)).toBe(true);
      expect(isDue(draft)).toBe(false);
    });

    it('is never sent again, emptied and typed again, read again or answered late', () => {
      const conflict = readAs(written(draftOf('Aria'), 'Brom'), 'Theirs');

      const after = answered(readAs(written(written(conflict, ''), 'Cael'), 'Aria'), 'Cael', 'refused');

      expect(after.elsewhere).toBe('conflict');
      expect(isDue(retried(after))).toBe(false);
      expect(isUnsaved(after)).toBe(true);
    });

    it('stays a conflict, still unsaved, when another change elsewhere is read', () => {
      const conflict = written(readAs(draftOf('Aria'), 'Theirs'), 'Brom');

      const read = readAs(conflict, 'Theirs again');

      expect(read.elsewhere).toBe('conflict');
      expect(isUnsaved(read)).toBe(true);
    });

    it('takes nothing of the answer of a send, once in conflict', () => {
      const conflict = readAs(written(draftOf('Aria'), 'Brom'), 'Theirs');

      expect(answered(conflict, 'Brom', 'refused')).toBe(conflict);
    });
  });
});
