import { TestBed } from '@angular/core/testing';
import type { LibraryDocument } from '../models/document.model';
import { LIBRARY_PORT, type LibraryPort, type ReadDocumentOutcome } from '../ports/library.port';
import { OpenDocumentStore } from './open-document.store';

const content = { format: 1, blocks: [] };
const aria: LibraryDocument = { id: 'aria', folderId: 'characters', title: 'Aria', content };
const brom: LibraryDocument = { id: 'brom', folderId: 'characters', title: 'Brom', content };

function found(document: LibraryDocument, version = '"1"'): ReadDocumentOutcome {
  return { status: 'found', document, version };
}

describe('OpenDocumentStore', () => {
  const readDocument = vi.fn<LibraryPort['readDocument']>();
  let store: InstanceType<typeof OpenDocumentStore>;

  function heldAnswer(): (outcome: ReadDocumentOutcome) => void {
    let answer: (outcome: ReadDocumentOutcome) => void = () => undefined;
    readDocument.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    return answer;
  }

  beforeEach(() => {
    readDocument.mockReset().mockResolvedValue(found(aria));
    const port: Pick<LibraryPort, 'readDocument'> = { readDocument };
    TestBed.configureTestingModule({ providers: [OpenDocumentStore, { provide: LIBRARY_PORT, useValue: port }] });
    store = TestBed.inject(OpenDocumentStore);
  });

  it('holds the document the port finds', async () => {
    await store.open('brumes', 'aria');

    expect(readDocument).toHaveBeenCalledExactlyOnceWith('brumes', 'aria');
    expect(store.status()).toBe('found');
    expect(store.document()).toEqual(aria);
  });

  it('is loading, with nothing of the previous document, until the port answers', async () => {
    await store.open('brumes', 'aria');
    const answer = heldAnswer();

    const opening = store.open('brumes', 'brom');

    expect(store.status()).toBe('loading');
    expect(store.document()).toBeNull();
    answer(found(brom));
    await opening;
  });

  it.each(['notFound', 'unavailable'] as const)('takes the status %s from the port, with no document', async (status) => {
    readDocument.mockResolvedValue({ status });

    await store.open('brumes', 'aria');

    expect(store.status()).toBe(status);
    expect(store.document()).toBeNull();
  });

  it('keeps the document asked for last, whichever answer comes last', async () => {
    const answerForAria = heldAnswer();
    readDocument.mockResolvedValueOnce(found(brom));

    const openingAria = store.open('brumes', 'aria');
    await store.open('brumes', 'brom');
    answerForAria(found(aria));
    await openingAria;

    expect(store.document()).toEqual(brom);
  });

  it('keeps the space and the version of the document beside it', async () => {
    await store.open('brumes', 'aria');

    expect(store.spaceId()).toBe('brumes');
    expect(store.version()).toBe('"1"');
    expect(store.versionOf('aria')).toBe('"1"');
    expect(store.versionOf('brom')).toBeUndefined();
  });

  it('has no version while another document is being read, nor once it is not found', async () => {
    await store.open('brumes', 'aria');
    const answer = heldAnswer();

    const opening = store.open('brumes', 'brom');

    expect(store.version()).toBeNull();
    answer({ status: 'notFound' });
    await opening;
    expect(store.version()).toBeNull();
  });

  it('keeps a newer version, the document itself untouched', async () => {
    await store.open('brumes', 'aria');
    const held = store.document();

    store.keepVersion('aria', '"2"');

    expect(store.version()).toBe('"2"');
    expect(store.document()).toBe(held);
  });

  it('keeps the title read with a newer version', async () => {
    await store.open('brumes', 'aria');

    store.keepVersion('aria', '"2"', 'Aria l’ancienne');

    expect(store.version()).toBe('"2"');
    expect(store.document()).toEqual({ ...aria, title: 'Aria l’ancienne' });
  });

  it('leaves the document untouched when the title read is the one it holds', async () => {
    await store.open('brumes', 'aria');
    const held = store.document();

    store.keepVersion('aria', '"2"', 'Aria');

    expect(store.document()).toBe(held);
  });

  it('takes nothing of a document that another one, opened meanwhile, replaced', async () => {
    await store.open('brumes', 'aria');
    readDocument.mockResolvedValueOnce(found(brom, '"9"'));
    await store.open('brumes', 'brom');

    store.keepVersion('aria', '"2"', 'Aria l’ancienne');

    expect(store.document()).toEqual(brom);
    expect(store.version()).toBe('"9"');
  });

  it.each([
    [found(brom, '"2"'), true],
    [{ status: 'notFound' } as const, true],
    [{ status: 'unavailable' } as const, false],
  ])('says whether the server answers, from %o, and leaves what is open as it is', async (answer, isAnswering) => {
    await store.open('brumes', 'aria');
    readDocument.mockClear().mockResolvedValue(answer);

    await expect(store.isServerAnswering()).resolves.toBe(isAnswering);
    expect(readDocument).toHaveBeenCalledExactlyOnceWith('brumes', 'aria');
    expect([store.status(), store.document(), store.version()]).toEqual(['found', aria, '"1"']);
  });
});
