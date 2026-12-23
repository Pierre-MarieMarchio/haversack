import { TestBed } from '@angular/core/testing';
import type { LibraryDocument } from '../models/document.model';
import { LIBRARY_PORT, type LibraryPort, type ReadDocumentOutcome } from '../ports/library.port';
import { OpenDocumentStore } from './open-document.store';

const aria: LibraryDocument = { id: 'aria', folderId: 'characters', title: 'Aria' };
const brom: LibraryDocument = { id: 'brom', folderId: 'characters', title: 'Brom' };

function found(document: LibraryDocument): ReadDocumentOutcome {
  return { status: 'found', document };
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
});
