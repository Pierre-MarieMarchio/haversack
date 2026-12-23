import { TestBed } from '@angular/core/testing';
import type { DocumentSummary } from '../models/document.model';
import { LIBRARY_PORT, type LibraryPort, type ListDocumentsOutcome } from '../ports/library.port';
import { DocumentsStore } from './documents.store';

const aria: DocumentSummary = { id: 'aria', title: 'Aria' };
const brom: DocumentSummary = { id: 'brom', title: 'Brom' };

function found(document: DocumentSummary, page = 1, totalPages = 3, totalCount = 41): ListDocumentsOutcome {
  return { status: 'found', documents: [document], page, totalPages, totalCount };
}

describe('DocumentsStore', () => {
  const listDocuments = vi.fn<LibraryPort['listDocuments']>();
  let store: InstanceType<typeof DocumentsStore>;

  function heldAnswer(): (outcome: ListDocumentsOutcome) => void {
    let answer: (outcome: ListDocumentsOutcome) => void = () => undefined;
    listDocuments.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    return answer;
  }

  beforeEach(() => {
    listDocuments.mockReset().mockResolvedValue(found(aria));
    const library: Pick<LibraryPort, 'listDocuments'> = { listDocuments };
    TestBed.configureTestingModule({ providers: [DocumentsStore, { provide: LIBRARY_PORT, useValue: library }] });
    store = TestBed.inject(DocumentsStore);
  });

  it('is loading, with nothing of the previous page, until the port answers', async () => {
    await store.load('brumes', 'characters', 1);
    const answer = heldAnswer();

    const loading = store.load('brumes', 'notes', 2);

    expect(store.status()).toBe('loading');
    expect(store.entities()).toEqual([]);
    expect([store.folderId(), store.page()]).toEqual(['notes', 2]);
    answer(found(brom, 2));
    await loading;
  });

  it('holds the page the port finds, with the counts', async () => {
    listDocuments.mockResolvedValue(found(aria, 2, 3, 41));

    await store.load('brumes', 'characters', 2);

    expect(listDocuments).toHaveBeenCalledExactlyOnceWith('brumes', 'characters', 2);
    expect(store.status()).toBe('found');
    expect(store.entities()).toEqual([aria]);
    expect([store.totalPages(), store.totalCount()]).toEqual([3, 41]);
  });

  it.each([
    ['is found for the first page of an empty folder', 1, 0, 'found'],
    ['is found for the last page', 3, 3, 'found'],
    ['is beyond the last page past it', 4, 3, 'beyondLast'],
    ['is beyond the last page for a second page of an empty folder', 2, 0, 'beyondLast'],
  ])('%s', async (_, page, totalPages, status) => {
    listDocuments.mockResolvedValue({ status: 'found', documents: [], page, totalPages, totalCount: 0 });

    await store.load('brumes', 'characters', page);

    expect(store.status()).toBe(status);
    expect(store.totalPages()).toBe(totalPages);
  });

  it.each(['notFound', 'unavailable'] as const)('takes the status %s from the port, with no document', async (status) => {
    await store.load('brumes', 'characters', 1);
    listDocuments.mockResolvedValue({ status });

    await store.load('brumes', 'characters', 1);

    expect(store.status()).toBe(status);
    expect(store.entities()).toEqual([]);
  });

  it.each([
    ['folder', 'notes', 1],
    ['page', 'characters', 2],
  ])('keeps the %s asked for last, whichever answer comes last', async (_, folderId, page) => {
    const late = heldAnswer();
    listDocuments.mockResolvedValueOnce(found(brom, page));

    const first = store.load('brumes', 'characters', 1);
    await store.load('brumes', folderId, page);
    late(found(aria));
    await first;

    expect(store.status()).toBe('found');
    expect(store.entities()).toEqual([brom]);
  });
});
