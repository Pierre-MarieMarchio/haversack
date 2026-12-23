import { TestBed } from '@angular/core/testing';
import { LIBRARY_PORT, type CreateDocumentOutcome, type LibraryPort } from '../ports/library.port';
import { NewDocumentStore } from './new-document.store';

const created: CreateDocumentOutcome = { status: 'created', documentId: 'a-document' };
const limitReached: CreateDocumentOutcome = { status: 'limitReached' };
const failed: CreateDocumentOutcome = { status: 'failed' };

describe('NewDocumentStore', () => {
  const createDocument = vi.fn<LibraryPort['createDocument']>();
  let store: InstanceType<typeof NewDocumentStore>;

  const keys = () => createDocument.mock.calls.map(([, , , key]) => key);
  const create = (folderId = 'characters', title = 'Aria') => store.create('brumes', folderId, title);

  function heldAnswer(): (outcome: CreateDocumentOutcome) => void {
    let answer: (outcome: CreateDocumentOutcome) => void = () => undefined;
    createDocument.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    return answer;
  }

  beforeEach(() => {
    createDocument.mockReset().mockResolvedValue(created);
    const port: Pick<LibraryPort, 'createDocument'> = { createDocument };
    TestBed.configureTestingModule({ providers: [NewDocumentStore, { provide: LIBRARY_PORT, useValue: port }] });
    store = TestBed.inject(NewDocumentStore);
  });

  it('sends the title and the folder to the port under a key, and returns the outcome', async () => {
    const outcome = await create();

    expect(outcome).toEqual(created);
    expect(createDocument).toHaveBeenCalledExactlyOnceWith(
      'brumes',
      'characters',
      'Aria',
      expect.stringMatching(/^[0-9a-f-]{36}$/),
    );
  });

  it('is sending until the port answers, and idle once the document is created', async () => {
    const answer = heldAnswer();

    const creating = create();

    expect(store.status()).toBe('sending');
    answer(created);
    await creating;
    expect(store.status()).toBe('idle');
  });

  it.each([limitReached, failed])('takes the status $status from the port, until the next send', async (refusal) => {
    createDocument.mockResolvedValueOnce(refusal);
    await create();
    expect(store.status()).toBe(refusal.status);
    const answer = heldAnswer();

    const creating = create();

    expect(store.status()).toBe('sending');
    answer(created);
    await creating;
  });

  it('sends nothing more while a send is under way', async () => {
    createDocument.mockReturnValue(new Promise(() => undefined));
    void create();

    const second = await create();

    expect(second).toBeUndefined();
    expect(createDocument).toHaveBeenCalledOnce();
  });

  it.each([limitReached, failed])('keeps the same key for the same title and folder after $status', async (refusal) => {
    createDocument.mockResolvedValueOnce(refusal);

    await create();
    await create();

    expect(keys()).toHaveLength(2);
    expect(keys()[1]).toBe(keys()[0]);
  });

  it.each([
    ['title', 'characters', 'Brom'],
    ['folder', 'notes', 'Aria'],
  ])('takes another key once the %s changed', async (_change, folderId, title) => {
    createDocument.mockResolvedValueOnce(failed);

    await create();
    await create(folderId, title);

    expect(keys()).toHaveLength(2);
    expect(keys()[1]).not.toBe(keys()[0]);
  });

  it('starts a new send at each opening: no message, and another key', async () => {
    createDocument.mockResolvedValueOnce(failed);
    await create();
    const before = store.opening();

    store.open();

    expect(store.opening()).not.toBe(before);
    expect(store.status()).toBe('idle');
    await create();
    expect(keys()).toHaveLength(2);
    expect(keys()[1]).not.toBe(keys()[0]);
  });

  it('holds the title of each opening, empty when none is given', () => {
    store.open('Aria');
    expect(store.initialTitle()).toBe('Aria');

    store.open();

    expect(store.initialTitle()).toBe('');
  });

  it('gives an answer of an earlier opening back without letting it touch the next one', async () => {
    const answerForFirst = heldAnswer();
    const answerForSecond = heldAnswer();
    const first = create();
    store.open();
    const second = create('characters', 'Brom');

    answerForFirst(failed);

    expect(await first).toEqual(failed);
    expect(store.status()).toBe('sending');
    answerForSecond(created);
    await second;
  });
});
