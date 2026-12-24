import { createEnvironmentInjector, EnvironmentInjector } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import type { DocumentContent } from '../models/document.model';
import {
  LIBRARY_PORT,
  type LibraryPort,
  type ReadDocumentOutcome,
  type SaveContentOutcome,
  type SaveTitleOutcome,
} from '../ports/library.port';
import { DocumentWritingStore } from './document-writing.store';
import { OpenDocumentStore } from './open-document.store';

function text(value: string): DocumentContent {
  return {
    format: 1,
    blocks: [{ type: 'TEXT', content: [{ type: 'paragraph', content: [{ type: 'text', text: value }] }] }],
  };
}

const atOpening = text('at the opening');
const first = text('first');
const second = text('second');

function found(content: DocumentContent, version: string, title = 'Aria', id = 'aria'): ReadDocumentOutcome {
  return { status: 'found', document: { id, folderId: 'characters', title, content }, version };
}

function saved(version: string): SaveTitleOutcome {
  return { status: 'saved', version };
}

const conflict: SaveTitleOutcome = { status: 'conflict' };

const refusals = [
  ['tooLarge', 'tooLarge'],
  ['failed', 'failed'],
  ['refused', 'failed'],
] as const;

describe('DocumentWritingStore', () => {
  const readDocument = vi.fn<LibraryPort['readDocument']>();
  const saveContent = vi.fn<LibraryPort['saveContent']>();
  const saveTitle = vi.fn<LibraryPort['saveTitle']>();
  let opened: InstanceType<typeof OpenDocumentStore>;
  let injector: EnvironmentInjector;
  let store: InstanceType<typeof DocumentWritingStore>;

  const sent = () => saveContent.mock.calls.map(([, , content, version]) => [content, version]);
  const sentTitles = () => saveTitle.mock.calls.map(([, , title, version]) => [title, version]);
  const elapse = (milliseconds: number) => vi.advanceTimersByTimeAsync(milliseconds);
  const pause = () => elapse(2000);

  function heldAnswer(): (outcome: SaveContentOutcome) => void {
    let answer: (outcome: SaveContentOutcome) => void = () => undefined;
    saveContent.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    return answer;
  }

  beforeEach(async () => {
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
    readDocument.mockReset().mockResolvedValue(found(atOpening, '"1"'));
    saveContent.mockReset().mockResolvedValue(saved('"2"'));
    saveTitle.mockReset().mockResolvedValue(saved('"3"'));
    const port: Pick<LibraryPort, 'readDocument' | 'saveContent' | 'saveTitle'> = { readDocument, saveContent, saveTitle };
    TestBed.configureTestingModule({ providers: [OpenDocumentStore, { provide: LIBRARY_PORT, useValue: port }] });
    opened = TestBed.inject(OpenDocumentStore);
    await opened.open('brumes', 'aria');
    readDocument.mockClear();
    injector = createEnvironmentInjector([DocumentWritingStore], TestBed.inject(EnvironmentInjector));
    store = injector.get(DocumentWritingStore);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('says saved, and sends nothing, before anything is written', async () => {
    await pause();

    expect(store.status()).toBe('saved');
    expect(saveContent).not.toHaveBeenCalled();
  });

  it('sends two seconds after the last keystroke, each keystroke starting the delay again', async () => {
    store.write(first);
    await elapse(1999);
    store.write(second);
    await elapse(1999);

    expect(saveContent).not.toHaveBeenCalled();
    await elapse(1);
    expect(saveContent).toHaveBeenCalledExactlyOnceWith('brumes', 'aria', second, '"1"', expect.any(AbortSignal));
  });

  it('is saving from the keystroke until the server keeps the content, and keeps the new version', async () => {
    const answer = heldAnswer();
    const held = opened.document();

    store.write(first);
    expect(store.status()).toBe('saving');
    await pause();
    expect(store.status()).toBe('saving');
    answer(saved('"2"'));
    await elapse(0);

    expect(store.status()).toBe('saved');
    expect(opened.version()).toBe('"2"');
    expect(opened.document()).toBe(held);
  });

  it('once given up, keeps nothing of a save answered late', async () => {
    const answer = heldAnswer();
    store.write(first);
    await pause();

    store.giveUp();
    answer(saved('"2"'));
    await elapse(0);

    expect(saveContent.mock.calls[0][4].aborted).toBe(true);
    expect(opened.version()).toBe('"1"');
  });

  it('once given up, keeps nothing of a reading answered late, and sends nothing more', async () => {
    let answer: (outcome: ReadDocumentOutcome) => void = () => undefined;
    readDocument.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    saveContent.mockResolvedValueOnce(conflict);
    store.write(first);
    await pause();

    store.giveUp();
    answer(found(first, '"2"'));
    await elapse(0);
    store.write(second);
    await pause();

    await expect(store.flush()).resolves.toBe(false);
    expect(opened.version()).toBe('"1"');
    expect(saveContent).toHaveBeenCalledOnce();
  });

  it('sends the next content under the version the last save gave', async () => {
    store.write(first);
    await pause();
    store.write(second);
    await pause();

    expect(sent()).toEqual([
      [first, '"1"'],
      [second, '"2"'],
    ]);
  });

  it.each([
    ['the one read at the opening', [] as DocumentContent[], text('at the opening')],
    ['the one of the last save', [first], text('first')],
  ])('does not send a content equal to %s', async (_name, before, content) => {
    for (const earlier of before) {
      store.write(earlier);
      await pause();
    }
    saveContent.mockClear();

    store.write(content);
    await pause();

    expect(saveContent).not.toHaveBeenCalled();
    expect(store.status()).toBe('saved');
  });

  it('sends one content at a time, and what was written during a send once it is answered', async () => {
    const answer = heldAnswer();
    store.write(first);
    await pause();

    store.write(second);
    await pause();
    expect(sent()).toEqual([[first, '"1"']]);
    answer(saved('"2"'));
    await elapse(0);

    expect(sent()).toEqual([
      [first, '"1"'],
      [second, '"2"'],
    ]);
    expect(store.status()).toBe('saved');
  });

  it.each([
    ['tooLarge', [second]],
    ['failed', [first, second]],
    ['refused', [second]],
  ] as const)(
    'sends what was written during a send, its delay over, even when that send answers %s',
    async (status, after) => {
      const answer = heldAnswer();
      store.write(first);
      await pause();

      store.write(second);
      await pause();
      answer({ status });
      await elapse(0);

      expect(saveContent.mock.calls.slice(1).map(([, , content]) => content)).toEqual(after);
      expect(store.status()).toBe('saved');
    },
  );

  it('still waits for the delay of what was written during a send answered before its end', async () => {
    const answer = heldAnswer();
    store.write(first);
    await pause();

    store.write(second);
    await elapse(500);
    answer(saved('"2"'));
    await elapse(1499);
    expect(saveContent).toHaveBeenCalledOnce();
    expect(store.status()).toBe('saving');
    await elapse(1);

    expect(saveContent).toHaveBeenCalledTimes(2);
    expect(store.status()).toBe('saved');
  });

  it.each(refusals)('is not saved, and asks no more, on %s: the cause is %s', async (outcome, status) => {
    saveContent.mockResolvedValue({ status: outcome });

    store.write(first);
    await pause();
    await elapse(10_000);

    expect(store.status()).toBe(status);
    expect(saveContent).toHaveBeenCalledOnce();
    expect(opened.version()).toBe('"1"');
  });

  it.each(['tooLarge', 'failed', 'refused'] as const)('starts the delay again at the next keystroke after %s', async (status) => {
    saveContent.mockResolvedValueOnce({ status });
    store.write(first);
    await pause();

    store.write(second);
    expect(store.status()).toBe('saving');
    await elapse(1999);
    expect(saveContent).toHaveBeenCalledOnce();
    await elapse(1);

    expect(sent().at(-1)?.[0]).toEqual(second);
    expect(store.status()).toBe('saved');
  });

  it.each(['tooLarge', 'failed', 'refused'] as const)('sends at once when asked to try again after %s', async (status) => {
    saveContent.mockResolvedValueOnce({ status });
    store.write(first);
    await pause();

    const isSaved = await store.flush();

    expect(isSaved).toBe(true);
    expect(sent()).toEqual([
      [first, '"1"'],
      [first, '"1"'],
    ]);
    expect(store.status()).toBe('saved');
  });

  it('keeps a content too large as unsaved, which leaving finds refused again', async () => {
    saveContent.mockResolvedValue({ status: 'tooLarge' });
    store.write(first);
    await pause();

    const isSaved = await store.flush();

    expect(isSaved).toBe(false);
    expect(store.status()).toBe('tooLarge');
    expect(saveContent).toHaveBeenCalledTimes(2);
  });

  it('sends what is written after a refused content alone, the refused one not sent again', async () => {
    saveContent.mockResolvedValueOnce({ status: 'refused' });
    store.write(first);
    await pause();

    store.write(second);
    await pause();

    expect(sent()).toEqual([
      [first, '"1"'],
      [second, '"1"'],
    ]);
    expect(store.status()).toBe('saved');
  });

  it('keeps a refused content as unsaved, which leaving finds refused again', async () => {
    saveContent.mockResolvedValue({ status: 'refused' });
    store.write(first);
    await pause();

    const isSaved = await store.flush();

    expect(isSaved).toBe(false);
    expect(store.status()).toBe('failed');
    expect(sent()).toEqual([
      [first, '"1"'],
      [first, '"1"'],
    ]);
  });

  it('sends a content that got no answer, or a server error, again first, as it was', async () => {
    saveContent.mockResolvedValueOnce({ status: 'failed' });
    store.write(first);
    await pause();

    store.write(second);
    await pause();

    expect(sent()).toEqual([
      [first, '"1"'],
      [first, '"1"'],
      [second, '"2"'],
    ]);
    expect(store.status()).toBe('saved');
  });

  it('sends the content that got no answer, then the return to what was saved before it', async () => {
    saveContent.mockResolvedValueOnce({ status: 'failed' });
    store.write(first);
    await pause();

    store.write(atOpening);
    await pause();

    expect(sent()).toEqual([
      [first, '"1"'],
      [first, '"1"'],
      [atOpening, '"2"'],
    ]);
  });

  it('is saved, with the version and the title read, when the server already holds what a conflict refused', async () => {
    saveContent.mockResolvedValueOnce(conflict);
    const reordered = JSON.parse(
      '{"blocks":[{"content":[{"content":[{"text":"first","type":"text"}],"type":"paragraph"}],"type":"TEXT"}],"format":1}',
    ) as DocumentContent;
    readDocument.mockResolvedValue(found(reordered, '"5"', 'Aria l’ancienne'));

    store.write(first);
    await pause();

    expect(readDocument).toHaveBeenCalledExactlyOnceWith('brumes', 'aria', expect.any(AbortSignal));
    expect(store.status()).toBe('saved');
    expect(opened.version()).toBe('"5"');
    expect(opened.document()?.title).toBe('Aria l’ancienne');
    expect(saveContent).toHaveBeenCalledOnce();
  });

  it('finds a lost send already kept, at each conflict, and sends what was written since after it', async () => {
    saveContent.mockResolvedValueOnce({ status: 'failed' }).mockResolvedValueOnce(conflict);
    readDocument.mockResolvedValueOnce(found(first, '"5"'));
    store.write(first);
    await pause();

    store.write(second);
    await pause();
    saveContent.mockResolvedValueOnce(conflict);
    readDocument.mockResolvedValueOnce(found(atOpening, '"9"'));
    store.write(atOpening);
    await pause();

    expect(sent()).toEqual([
      [first, '"1"'],
      [first, '"1"'],
      [second, '"5"'],
      [atOpening, '"2"'],
    ]);
    expect(store.status()).toBe('saved');
    expect(opened.version()).toBe('"9"');
  });

  it('says that the document changed elsewhere, and sends nothing more, when the server holds something else', async () => {
    saveContent.mockResolvedValueOnce(conflict);
    readDocument.mockResolvedValue(found(text('theirs'), '"5"', 'Theirs'));
    store.write(first);
    await pause();
    expect(store.status()).toBe('changedElsewhere');

    store.write(second);
    await pause();
    const isSaved = await store.flush();

    expect(isSaved).toBe(false);
    expect(store.status()).toBe('changedElsewhere');
    expect(saveContent).toHaveBeenCalledOnce();
    expect(opened.version()).toBe('"5"');
    expect(opened.document()?.title).toBe('Theirs');
    expect(vi.getTimerCount()).toBe(0);
  });

  const refused: SaveContentOutcome = { status: 'refused' };
  const unanswered: SaveContentOutcome = { status: 'failed' };
  const third = text('third');

  // A got no answer, then was refused when sent again: the server may hold it, and nothing sends it first any more.
  async function loseThenRefuseTheFirst(): Promise<void> {
    saveContent.mockResolvedValueOnce(unanswered).mockResolvedValueOnce(refused);
    store.write(first);
    await pause();
    store.write(second);
    await pause();
  }

  it('finds in the server a lost send refused since, and saves what was written after it', async () => {
    await loseThenRefuseTheFirst();
    saveContent.mockResolvedValueOnce(refused).mockResolvedValueOnce(conflict);
    readDocument.mockResolvedValue(found(first, '"5"', 'Aria l’ancienne'));
    await store.flush();

    const isSaved = await store.flush();

    expect(isSaved).toBe(true);
    expect(sent()).toEqual([
      [first, '"1"'],
      [first, '"1"'],
      [second, '"1"'],
      [second, '"1"'],
      [second, '"5"'],
    ]);
    expect(store.status()).toBe('saved');
    expect(opened.document()?.title).toBe('Aria l’ancienne');
  });

  it.each([
    ['the first', first],
    ['the second', second],
  ])('remembers every lost send refused since: the server holds %s', async (_name, held) => {
    await loseThenRefuseTheFirst();
    saveContent.mockResolvedValueOnce(unanswered).mockResolvedValueOnce(refused);
    await store.flush();
    await store.flush();
    saveContent.mockResolvedValueOnce(conflict);
    readDocument.mockResolvedValue(found(held, '"5"'));

    store.write(third);
    await pause();

    expect(sent().slice(-2)).toEqual([
      [third, '"1"'],
      [third, '"5"'],
    ]);
    expect(store.status()).toBe('saved');
  });

  it('still says that the document changed elsewhere, lost sends remembered or not', async () => {
    await loseThenRefuseTheFirst();
    saveContent.mockResolvedValueOnce(conflict);
    readDocument.mockResolvedValue(found(text('theirs'), '"5"'));

    await store.flush();

    expect(store.status()).toBe('changedElsewhere');
    expect(opened.version()).toBe('"5"');
    expect(saveContent).toHaveBeenCalledTimes(3);
  });

  it('forgets the lost sends once a save is confirmed', async () => {
    await loseThenRefuseTheFirst();
    await store.flush();
    saveContent.mockResolvedValueOnce(conflict);
    readDocument.mockResolvedValue(found(first, '"5"'));

    store.write(third);
    await pause();

    expect(store.status()).toBe('changedElsewhere');
  });

  it('forgets the lost sends once a version is taken from the server', async () => {
    await loseThenRefuseTheFirst();
    saveContent.mockResolvedValueOnce(unanswered).mockResolvedValueOnce(refused);
    await store.flush();
    await store.flush();
    saveContent.mockResolvedValueOnce(conflict).mockResolvedValueOnce(conflict);
    readDocument.mockResolvedValueOnce(found(first, '"5"')).mockResolvedValueOnce(found(second, '"9"'));

    store.write(third);
    await pause();

    expect(store.status()).toBe('changedElsewhere');
  });

  it('sends the return to what was saved while the server may hold a lost send', async () => {
    saveContent.mockResolvedValueOnce(unanswered).mockResolvedValueOnce(refused);
    store.write(first);
    await pause();
    store.write(atOpening);
    await pause();
    saveContent.mockResolvedValueOnce(conflict);
    readDocument.mockResolvedValue(found(first, '"5"'));

    await store.flush();

    expect(sent().slice(-2)).toEqual([
      [atOpening, '"1"'],
      [atOpening, '"5"'],
    ]);
    expect(store.status()).toBe('saved');
  });

  it('sends only the first content through an outage, then the last one written', async () => {
    saveContent.mockResolvedValue(unanswered);
    store.write(first);
    await pause();
    for (let keystroke = 1; keystroke <= 20; keystroke++) {
      store.write(text(`keystroke ${String(keystroke)}`));
      await pause();
    }
    saveContent.mockResolvedValue(saved('"2"'));

    await store.flush();

    expect([...new Set(sent().map(([content]) => content))]).toEqual([first, text('keystroke 20')]);
    expect(sent()).toHaveLength(23);
    expect(store.status()).toBe('saved');
  });

  it.each(['notFound', 'unavailable'] as const)(
    'has failed, and keeps the send, when the reading after a conflict answers %s',
    async (status) => {
      saveContent.mockResolvedValueOnce(conflict);
      readDocument.mockResolvedValue({ status });
      store.write(first);
      await pause();
      expect(store.status()).toBe('failed');

      store.write(second);
      await pause();

      expect(sent()).toEqual([
        [first, '"1"'],
        [first, '"1"'],
        [second, '"2"'],
      ]);
    },
  );

  it('sends without waiting for the delay on flush, and says that all is saved', async () => {
    store.write(first);

    const flushed = store.flush();

    expect(saveContent).toHaveBeenCalledOnce();
    expect(await flushed).toBe(true);
    expect(vi.getTimerCount()).toBe(0);
  });

  it('says on flush that all is saved, without a send, when nothing waits', async () => {
    const isSaved = await store.flush();

    expect(isSaved).toBe(true);
    expect(saveContent).not.toHaveBeenCalled();
  });

  it('sends what was written during the send before a flush resolves', async () => {
    const answer = heldAnswer();
    store.write(first);
    const flushed = store.flush();

    store.write(second);
    answer(saved('"2"'));

    expect(await flushed).toBe(true);
    expect(sent()).toEqual([
      [first, '"1"'],
      [second, '"2"'],
    ]);
    expect(vi.getTimerCount()).toBe(0);
  });

  it('says on flush that not all is saved when the send fails, without sending again', async () => {
    saveContent.mockResolvedValue({ status: 'failed' });
    store.write(first);

    const isSaved = await store.flush();

    expect(isSaved).toBe(false);
    expect(saveContent).toHaveBeenCalledOnce();
  });

  it('shares one send between two flushes asked at once', async () => {
    const answer = heldAnswer();
    store.write(first);

    const flushes = [store.flush(), store.flush()];
    answer(saved('"2"'));

    expect(await Promise.all(flushes)).toEqual([true, true]);
    expect(saveContent).toHaveBeenCalledOnce();
  });

  it('sends nothing, and leaves no timer, once destroyed during the delay', async () => {
    store.write(first);

    injector.destroy();

    expect(vi.getTimerCount()).toBe(0);
    store.write(second);
    store.writeTitle('Brom');
    expect(vi.getTimerCount()).toBe(0);
    expect(await store.flush()).toBe(false);
    await pause();
    expect(saveContent).not.toHaveBeenCalled();
  });

  it.each([
    ['its delay still running', 500],
    ['its delay over', 2000],
  ])('sends nothing more once destroyed during a send, what waits having %s', async (_name, waited) => {
    const answer = heldAnswer();
    store.write(first);
    const flushed = store.flush();
    store.write(second);
    await elapse(waited);

    injector.destroy();
    expect(vi.getTimerCount()).toBe(0);
    answer(saved('"2"'));
    await pause();

    expect(await flushed).toBe(false);
    expect(saveContent).toHaveBeenCalledOnce();
  });

  it('does not read the document again for a conflict answered after its destruction', async () => {
    const answer = heldAnswer();
    store.write(first);
    await pause();

    injector.destroy();
    answer(conflict);
    await pause();

    expect(readDocument).not.toHaveBeenCalled();
  });

  it('sends nothing of a document under the version of another one, opened in its place', async () => {
    readDocument.mockResolvedValue(found(atOpening, '"9"', 'Brom', 'brom'));
    store.write(first);
    await opened.open('brumes', 'brom');

    await pause();

    expect(saveContent).not.toHaveBeenCalled();
    expect(store.status()).toBe('failed');
  });

  describe('with the title', () => {
    function heldTitleAnswer(): (outcome: SaveTitleOutcome) => void {
      let answer: (outcome: SaveTitleOutcome) => void = () => undefined;
      saveTitle.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
      return answer;
    }

    it('shows the title read at the opening, with nothing to say of it', () => {
      expect(store.title()).toBe('Aria');
      expect(store.titleProblem()).toBeNull();
      expect(store.isAllSaved()).toBe(true);
    });

    it('sends the title two seconds after the last keystroke, without its outer spaces, and shows it as typed', async () => {
      store.writeTitle('Aria la ');
      await elapse(1999);
      store.writeTitle('Aria la Grise ');
      await elapse(1999);
      expect(saveTitle).not.toHaveBeenCalled();
      expect(store.status()).toBe('saving');
      await elapse(1);

      expect(saveTitle).toHaveBeenCalledExactlyOnceWith('brumes', 'aria', 'Aria la Grise', '"1"', expect.any(AbortSignal));
      expect(store.title()).toBe('Aria la Grise ');
      expect(store.status()).toBe('saved');
      expect(store.isAllSaved()).toBe(true);
      expect(opened.version()).toBe('"3"');
      expect(opened.document()?.title).toBe('Aria la Grise');
    });

    it('sends the text then the title, one at a time, the second under the version of the first', async () => {
      const answer = heldAnswer();
      store.writeTitle('Brom');
      store.write(first);
      await pause();
      expect(saveTitle).not.toHaveBeenCalled();
      expect(store.isAllSaved()).toBe(false);

      answer(saved('"2"'));
      await elapse(0);

      expect(sent()).toEqual([[first, '"1"']]);
      expect(sentTitles()).toEqual([['Brom', '"2"']]);
      expect(store.status()).toBe('saved');
    });

    it.each(['failed', 'refused'] as const)('saves the text while each send of the title answers %s', async (status) => {
      saveTitle.mockResolvedValue({ status });

      store.writeTitle('Brom');
      store.write(first);
      await pause();
      await elapse(10_000);

      expect(sent()).toEqual([[first, '"1"']]);
      expect(saveTitle).toHaveBeenCalledOnce();
      expect(store.status()).toBe('failed');
      expect(store.isAllSaved()).toBe(false);
      expect(store.titleProblem()).toBeNull();

      store.write(second);
      await pause();

      expect(sent().at(-1)).toEqual([second, '"2"']);
      expect(saveTitle).toHaveBeenCalledTimes(2);
    });

    it('asks no more when the title is refused on a version the reading finds unchanged', async () => {
      saveTitle.mockResolvedValue(conflict);

      store.writeTitle('Brom');
      await pause();
      await elapse(10_000);

      expect(saveTitle).toHaveBeenCalledOnce();
      expect(store.status()).toBe('failed');
      expect(store.isAllSaved()).toBe(false);
    });

    it('asks no more when both are refused on a version the readings find unchanged', async () => {
      let sends = 0;
      // Bounded, so a loop fails the test instead of hanging it.
      const refusedAFewTimes = () => Promise.resolve(++sends > 10 ? saved('"9"') : conflict);
      saveContent.mockImplementation(refusedAFewTimes);
      saveTitle.mockImplementation(refusedAFewTimes);

      store.writeTitle('Brom');
      store.write(first);
      await pause();
      await elapse(10_000);

      expect(saveContent).toHaveBeenCalledOnce();
      expect(saveTitle).toHaveBeenCalledOnce();
      expect(store.status()).toBe('failed');
    });

    it.each(['failed', 'refused'] as const)(
      'sends again a text which answered %s once the conflict of the title gives a newer version, its text unchanged',
      async (status) => {
        // The keystroke in the title sends the text once more before the title goes.
        saveContent.mockResolvedValueOnce({ status }).mockResolvedValueOnce({ status });
        store.write(first);
        await pause();
        saveTitle.mockResolvedValueOnce(conflict);
        readDocument.mockResolvedValue(found(atOpening, '"5"'));

        store.writeTitle('Brom');
        await pause();

        expect(sent()).toEqual([
          [first, '"1"'],
          [first, '"1"'],
          [first, '"5"'],
        ]);
        expect(sentTitles()).toEqual([
          ['Brom', '"1"'],
          ['Brom', '"2"'],
        ]);
        expect(store.isAllSaved()).toBe(true);
      },
    );

    it('takes the version read and sends the title again when only the text changed elsewhere, its own stale from then on', async () => {
      saveTitle.mockResolvedValueOnce(conflict);
      readDocument.mockResolvedValue(found(text('theirs'), '"5"'));
      store.writeTitle('Brom');
      await pause();

      expect(sentTitles()).toEqual([
        ['Brom', '"1"'],
        ['Brom', '"5"'],
      ]);
      expect(store.status()).toBe('saved');
      expect(store.isAllSaved()).toBe(true);

      store.write(first);
      expect(store.status()).toBe('changedElsewhere');
      await pause();
      await store.flush();

      expect(saveContent).not.toHaveBeenCalled();
      expect(store.isAllSaved()).toBe(false);
    });

    it('shows the title changed elsewhere, nothing typed in it, and saves the text under the version read', async () => {
      saveContent.mockResolvedValueOnce(conflict);
      readDocument.mockResolvedValue(found(atOpening, '"5"', 'Theirs'));
      store.write(first);
      await pause();

      expect(store.title()).toBe('Theirs');
      expect(store.titleProblem()).toBeNull();
      expect(sent()).toEqual([
        [first, '"1"'],
        [first, '"5"'],
      ]);
      expect(store.status()).toBe('saved');

      store.writeTitle('Brom');
      await pause();

      expect(sentTitles()).toEqual([['Brom', '"2"']]);
    });

    it('says at once that the title changed on both sides, and goes on saving the text', async () => {
      saveTitle.mockResolvedValueOnce(conflict);
      readDocument.mockResolvedValue(found(atOpening, '"5"', 'Theirs'));
      store.writeTitle('Brom');
      await pause();

      expect(store.titleProblem()).toBe('changedElsewhere');
      expect(store.title()).toBe('Brom');
      expect(opened.document()?.title).toBe('Theirs');
      expect(store.status()).toBe('saved');
      expect(store.isAllSaved()).toBe(false);

      store.write(first);
      await pause();

      expect(sent()).toEqual([[first, '"5"']]);
      await expect(store.flush()).resolves.toBe(false);
    });

    it('never sends a title in conflict again, the version moved by the text, the field emptied and typed again', async () => {
      saveTitle.mockResolvedValueOnce(conflict);
      readDocument.mockResolvedValue(found(atOpening, '"5"', 'Theirs'));
      store.writeTitle('Brom');
      await pause();
      store.write(first);
      await pause();

      store.writeTitle('');
      await pause();
      store.writeTitle('Cael');
      await pause();
      await store.flush();

      expect(saveTitle).toHaveBeenCalledOnce();
      expect(store.titleProblem()).toBe('changedElsewhere');
      expect(store.title()).toBe('Cael');
    });

    it('says at once that a text which failed changed elsewhere, at the conflict of the title', async () => {
      saveContent.mockResolvedValueOnce({ status: 'failed' });
      store.write(first);
      await pause();
      saveContent.mockResolvedValue({ status: 'failed' });
      saveTitle.mockResolvedValueOnce(conflict);
      readDocument.mockResolvedValue(found(text('theirs'), '"5"'));

      store.writeTitle('Brom');
      await pause();

      expect(store.status()).toBe('changedElsewhere');
      await expect(store.flush()).resolves.toBe(false);
      expect(saveContent).toHaveBeenCalledTimes(2);
    });

    it('says at once that a text written during the send of the title changed elsewhere', async () => {
      const answer = heldTitleAnswer();
      readDocument.mockResolvedValue(found(text('theirs'), '"5"'));
      store.writeTitle('Brom');
      await pause();
      store.write(first);

      answer(conflict);
      await elapse(0);

      expect(store.status()).toBe('changedElsewhere');
      await expect(store.flush()).resolves.toBe(false);
      expect(saveContent).not.toHaveBeenCalled();
      expect(sentTitles().at(-1)).toEqual(['Brom', '"5"']);
    });

    it('says a conflict of the title still to be sent, at the conflict of the text', async () => {
      const answer = heldAnswer();
      readDocument.mockResolvedValue(found(atOpening, '"5"', 'Theirs'));
      store.write(first);
      await pause();
      store.writeTitle('Brom');

      answer(conflict);
      await elapse(0);
      await pause();

      expect(store.titleProblem()).toBe('changedElsewhere');
      expect(saveTitle).not.toHaveBeenCalled();
      expect(sent().at(-1)).toEqual([first, '"5"']);
    });

    it('is saved, with no conflict, when the reading already holds the title which still waits', async () => {
      const answer = heldAnswer();
      readDocument.mockResolvedValue(found(atOpening, '"5"', 'Le garde'));
      store.write(first);
      await pause();
      store.writeTitle('Le garde ');

      answer(conflict);
      await elapse(0);

      expect(store.titleProblem()).toBeNull();
      expect(store.title()).toBe('Le garde ');
      await pause();
      expect(saveTitle).not.toHaveBeenCalled();
      expect(store.isAllSaved()).toBe(true);

      store.writeTitle('Brom');
      await pause();

      expect(sentTitles()).toEqual([['Brom', '"2"']]);
    });

    it('is saved, with no conflict, when the reading already holds the text which still waits', async () => {
      const answer = heldTitleAnswer();
      readDocument.mockResolvedValue(found(first, '"5"'));
      store.writeTitle('Brom');
      await pause();
      store.write(first);

      answer(conflict);
      await elapse(0);

      expect(store.status()).not.toBe('changedElsewhere');
      await pause();
      expect(saveContent).not.toHaveBeenCalled();
      expect(store.isAllSaved()).toBe(true);

      store.write(second);
      await pause();

      expect(sent()).toEqual([[second, '"3"']]);
    });

    it('sends the title written after a lost one which the reading finds kept', async () => {
      saveTitle.mockResolvedValueOnce({ status: 'failed' });
      store.writeTitle('Brom');
      await pause();
      saveContent.mockResolvedValueOnce(conflict);
      readDocument.mockResolvedValue(found(atOpening, '"5"', 'Brom'));

      store.writeTitle('Cael');
      store.write(first);
      await pause();

      expect(sentTitles()).toEqual([
        ['Brom', '"1"'],
        ['Cael', '"2"'],
      ]);
      expect(store.titleProblem()).toBeNull();
      expect(store.isAllSaved()).toBe(true);
    });

    it('sends the old title typed back over one changed elsewhere', async () => {
      saveContent.mockResolvedValueOnce(conflict);
      readDocument.mockResolvedValue(found(atOpening, '"5"', 'Theirs'));
      store.write(first);
      await pause();

      store.writeTitle('Aria');
      await pause();

      expect(sentTitles()).toEqual([['Aria', '"2"']]);
    });

    it('sends what was typed since a title refused on its version, which the server already holds', async () => {
      const answer = heldTitleAnswer();
      readDocument.mockResolvedValue(found(atOpening, '"5"', 'Brom'));
      store.writeTitle('Brom');
      await pause();
      store.writeTitle('Cael');

      answer(conflict);
      await pause();

      expect(store.titleProblem()).toBeNull();
      expect(sentTitles()).toEqual([
        ['Brom', '"1"'],
        ['Cael', '"5"'],
      ]);
    });

    it('sends again a title which got no answer, the field emptied since', async () => {
      saveTitle.mockResolvedValueOnce({ status: 'failed' });
      store.writeTitle('Brom');
      await pause();

      store.writeTitle('');
      await pause();

      expect(sentTitles()).toEqual([
        ['Brom', '"1"'],
        ['Brom', '"1"'],
      ]);
      expect(store.titleProblem()).toBe('missing');
    });

    it.each(['Brom', 'Brom '])('finds %o kept, its answer lost, with no conflict', async (typed) => {
      saveTitle.mockResolvedValueOnce({ status: 'failed' }).mockResolvedValueOnce(conflict);
      readDocument.mockResolvedValue(found(atOpening, '"5"', 'Brom'));
      store.writeTitle(typed);
      await pause();

      const isSaved = await store.flush();

      expect(isSaved).toBe(true);
      expect(store.titleProblem()).toBeNull();
      expect(store.status()).toBe('saved');
      expect(store.title()).toBe(typed);
      expect(saveTitle).toHaveBeenCalledTimes(2);
    });

    it.each([
      ['', 'missing'],
      ['   ', 'missing'],
      ['a'.repeat(501), 'tooLong'],
    ])('does not send %o, and says %s when it would have gone', async (typed, problem) => {
      store.writeTitle(typed);
      await elapse(1999);
      expect(store.titleProblem()).toBeNull();
      await elapse(1);

      expect(store.titleProblem()).toBe(problem);
      expect(saveTitle).not.toHaveBeenCalled();
      expect(store.status()).toBe('saved');
      expect(store.isAllSaved()).toBe(false);
      await expect(store.flush()).resolves.toBe(false);
      expect(opened.document()?.title).toBe('Aria');
    });

    it('follows the title once its problem is said, and saves it when valid again', async () => {
      store.writeTitle('');
      await pause();

      store.writeTitle('a'.repeat(501));
      expect(store.titleProblem()).toBe('tooLong');
      store.writeTitle('Brom');
      expect(store.titleProblem()).toBeNull();
      await pause();

      expect(sentTitles()).toEqual([['Brom', '"1"']]);
      expect(store.isAllSaved()).toBe(true);
    });

    it('holds the text no longer than the time limit of a title with no answer', async () => {
      // As the adapter answers a call it cuts, after 3 minutes.
      saveTitle.mockImplementationOnce(() => new Promise((resolve) => setTimeout(resolve, 180_000, { status: 'failed' })));
      store.writeTitle('Brom');
      await pause();
      store.write(first);
      await elapse(179_999);
      expect(saveContent).not.toHaveBeenCalled();

      await elapse(1);

      expect(sent()).toEqual([[first, '"1"']]);
    });

    it('cuts the send of the title once given up', async () => {
      heldTitleAnswer();
      store.writeTitle('Brom');
      await pause();

      store.giveUp();

      expect(saveTitle.mock.calls[0]?.[4].aborted).toBe(true);
    });

    it('sends at once on flush, and says that all is saved', async () => {
      store.writeTitle('Brom');

      const flushed = store.flush();

      expect(saveTitle).toHaveBeenCalledOnce();
      await expect(flushed).resolves.toBe(true);
      expect(vi.getTimerCount()).toBe(0);
    });

    it('sends at once on leaving the field, which then shows the title without its outer spaces', async () => {
      store.writeTitle('  Brom  ');

      store.leaveTitle();

      expect(sentTitles()).toEqual([['Brom', '"1"']]);
      expect(store.title()).toBe('Brom');
      await elapse(0);
      expect(store.isAllSaved()).toBe(true);
    });

    it('keeps an empty title as typed on leaving the field, and says it is missing', () => {
      store.writeTitle('  ');

      store.leaveTitle();

      expect(store.title()).toBe('  ');
      expect(store.titleProblem()).toBe('missing');
      expect(saveTitle).not.toHaveBeenCalled();
    });
  });
});
