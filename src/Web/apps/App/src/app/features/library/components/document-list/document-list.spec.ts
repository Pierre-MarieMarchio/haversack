import { TestBed } from '@angular/core/testing';
import { Component } from '@angular/core';
import { provideRouter, Router } from '@angular/router';
import type { Folder } from '../../models/folder.model';
import { LIBRARY_PORT, type LibraryPort, type ListDocumentsOutcome } from '../../ports/library.port';
import { DocumentsStore } from '../../stores/documents.store';
import { DocumentList } from './document-list';

const characters: Folder = { id: 'characters', name: 'Personnages', isUnsorted: false, documentCount: 2 };
const notes: Folder = { id: 'notes', name: 'Notes', isUnsorted: false, documentCount: 1 };

const aria = { id: 'aria', title: 'Aria' };
const brom = { id: 'brom', title: 'Brom' };

function found(page = 1, totalPages = 1, totalCount = 2): ListDocumentsOutcome {
  return { status: 'found', documents: [aria, brom], page, totalPages, totalCount };
}

const emptyFolder: ListDocumentsOutcome = { status: 'found', documents: [], page: 1, totalPages: 0, totalCount: 0 };
const unanswered = new Promise<ListDocumentsOutcome>(() => undefined);

const waiting = 'Chargement des documents…';
const notFound = "Ce dossier est introuvable. Il n'existe pas, ou vous n'y avez pas accès.";
const failure = "Haversack ne répond pas pour l'instant. Réessayez dans un instant.";

@Component({ template: '' })
class Elsewhere {}

interface Shown {
  readonly folder?: Folder | null;
  readonly page?: number;
}

async function show({ folder = characters, page = 1 }: Shown, ...answers: (ListDocumentsOutcome | Promise<ListDocumentsOutcome>)[]) {
  const listDocuments = vi.fn<LibraryPort['listDocuments']>(() => unanswered);
  for (const answer of answers) {
    listDocuments.mockReturnValueOnce(Promise.resolve(answer));
  }
  const library: Pick<LibraryPort, 'listDocuments'> = { listDocuments };
  TestBed.configureTestingModule({ providers: [DocumentsStore, { provide: LIBRARY_PORT, useValue: library }, provideRouter([{ path: '**', component: Elsewhere }])] });
  const fixture = TestBed.createComponent(DocumentList);
  fixture.componentRef.setInput('spaceId', 'brumes');
  fixture.componentRef.setInput('folder', folder);
  fixture.componentRef.setInput('page', page);
  fixture.componentRef.setInput('documentLink', (spaceId: string, documentId: string) => ['/documents', spaceId, documentId]);
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;

  return {
    listDocuments,
    element,
    title: () => element.querySelector('h2'),
    titles: () => [...element.querySelectorAll('ul[role="list"]:not(nav ul) > li')].map((item) => item.textContent.trim()),
    announcement: () => element.querySelector('div[role="status"]'),
    loading: () => element.querySelector('ui-loading')?.textContent,
    giveInputs: async (inputs: Record<string, unknown>) => {
      for (const [name, value] of Object.entries(inputs)) {
        fixture.componentRef.setInput(name, value);
      }
      await fixture.whenStable();
    },
    press: async () => {
      element.querySelector('button')?.click();
      await fixture.whenStable();
    },
  };
}

describe('DocumentList', () => {
  it('says that the documents are loading, under the name of the folder, until the answer comes', async () => {
    const { listDocuments, title, loading, titles } = await show({ page: 2 }, unanswered);

    expect(listDocuments).toHaveBeenCalledExactlyOnceWith('brumes', 'characters', 2);
    expect(title()?.textContent).toBe('Personnages');
    expect(loading()).toBe(waiting);
    expect(titles()).toEqual([]);
  });

  it('shows the titles in the order received, each a link to its document', async () => {
    const { element, titles, loading } = await show({}, found());

    expect(titles()).toEqual(['Aria', 'Brom']);
    expect([...element.querySelectorAll('li > a')].map((link) => [link.textContent, link.getAttribute('href')])).toEqual([
      ['Aria', '/documents/brumes/aria'],
      ['Brom', '/documents/brumes/brom'],
    ]);
    expect(element.querySelectorAll('button')).toHaveLength(0);
    expect(loading()).toBeUndefined();
  });

  it('gives the page left to the screen a title opens', async () => {
    const { element } = await show({ page: 2 }, found(2, 2, 22));
    const router = TestBed.inject(Router);

    element.querySelector<HTMLAnchorElement>('li > a')?.click();
    await new Promise((resolve) => setTimeout(resolve));

    expect(router.url).toBe('/documents/brumes/aria');
    expect(router.lastSuccessfulNavigation()?.extras.state).toEqual({ page: 2 });
  });

  it('says that the folder is empty', async () => {
    const { element, titles } = await show({}, emptyFolder);

    expect(element.querySelector('ui-empty-state .heading')?.textContent).toBe('Ce dossier est vide.');
    expect(element.querySelector('ui-empty-state .explanation')?.textContent).toBe(
      'Un titre seul suffit pour créer un premier document.',
    );
    expect(titles()).toEqual([]);
  });

  it('keeps waiting, without calling the folder empty, on a page beyond the last', async () => {
    const { element, loading } = await show({ page: 4 }, { status: 'found', documents: [], page: 4, totalPages: 3, totalCount: 41 });

    expect(loading()).toBe(waiting);
    expect(element.querySelector('ui-empty-state, nav')).toBeNull();
    expect(element.querySelector('div[role="status"]')?.textContent).toBe('');
  });

  it('says that a folder the space does not have is not found, without asking for its documents', async () => {
    const { listDocuments, element, title } = await show({ folder: null });

    expect(listDocuments).not.toHaveBeenCalled();
    expect(element.querySelector('ui-message')?.textContent).toBe(notFound);
    expect(title()).toBeNull();
    expect(element.querySelector('button, ui-loading')).toBeNull();
  });

  it('says that the folder is not found when the API does not know it', async () => {
    const { element, title } = await show({}, { status: 'notFound' });

    expect(element.querySelector('ui-message')?.textContent).toBe(notFound);
    expect(title()?.textContent).toBe('Personnages');
    expect(element.querySelector('button')).toBeNull();
  });

  it('says that the reading failed, and reads the same page again on « Réessayer », the focus on the name of the folder', async () => {
    const { listDocuments, element, title, titles, press } = await show({ page: 2 }, { status: 'unavailable' }, found(2, 2));

    expect(element.querySelector('[role="alert"] span')?.textContent).toBe(failure);
    expect(element.querySelector('[role="alert"] button')?.textContent).toBe('Réessayer');

    await press();

    expect(listDocuments.mock.calls).toEqual([
      ['brumes', 'characters', 2],
      ['brumes', 'characters', 2],
    ]);
    expect(titles()).toEqual(['Aria', 'Brom']);
    expect(document.activeElement).toBe(title());
  });

  it('follows the space, the folder and the page it is given', async () => {
    const { listDocuments, title, giveInputs } = await show({}, found(1, 3, 41), found(2, 3, 41), found(), found());

    await giveInputs({ page: 2 });
    await giveInputs({ folder: notes, page: 1 });
    await giveInputs({ spaceId: 'cendres' });

    expect(listDocuments.mock.calls).toEqual([
      ['brumes', 'characters', 1],
      ['brumes', 'characters', 2],
      ['brumes', 'notes', 1],
      ['cendres', 'notes', 1],
    ]);
    expect(title()?.textContent).toBe('Notes');
  });

  it('does not ask again for the list when the folders are read again with the same folder', async () => {
    const { listDocuments, giveInputs } = await show({}, found());

    await giveInputs({ folder: { ...characters, documentCount: 3 } });

    expect(listDocuments).toHaveBeenCalledOnce();
  });

  it.each([
    ['the second page', 2, 1],
    ['the first page again', 1, 2],
  ])('puts the focus on the name of the folder on the way to %s', async (_, page, from) => {
    const { title, giveInputs } = await show({ page: from }, found(from, 3, 41), found(page, 3, 41));
    expect(document.activeElement).not.toBe(title());

    await giveInputs({ page });

    expect(document.activeElement).toBe(title());
  });

  it('leaves the focus where it is on the way to another folder, even from a later page', async () => {
    const { title, giveInputs } = await show({ page: 2 }, found(2, 3, 41), found());

    await giveInputs({ folder: notes, page: 1 });

    expect(document.activeElement).not.toBe(title());
  });

  it.each([
    ['the page and the number of pages', 2, found(2, 7, 130), 'Page 2 sur 7'],
    ['the number of documents, with one page', 1, found(1, 1, 12), 'Documents chargés : 12'],
    ['zero, in an empty folder', 1, emptyFolder, 'Documents chargés : 0'],
    ['nothing, when the reading failed', 1, { status: 'unavailable' } as const, ''],
  ])('announces %s, in an element hidden from sight and there from the start', async (_, page, outcome, text) => {
    let answer: (outcome: ListDocumentsOutcome) => void = () => undefined;
    const held = new Promise<ListDocumentsOutcome>((resolve) => (answer = resolve));
    const { element, announcement, giveInputs } = await show({ page }, held);
    const region = announcement();

    expect(region?.textContent).toBe('');
    expect(region?.classList.contains('hidden-from-sight')).toBe(true);

    answer(outcome);
    await held;
    await giveInputs({});

    expect(element.querySelector('ui-loading')).toBeNull();
    expect(announcement()).toBe(region);
    expect(region?.textContent).toBe(text);
  });

  it('offers the other pages of a list that has several', async () => {
    const { element } = await show({ page: 2 }, found(2, 3, 41));

    expect(element.querySelector('nav a[aria-current="page"]')?.textContent.trim()).toBe('2');
  });
});
