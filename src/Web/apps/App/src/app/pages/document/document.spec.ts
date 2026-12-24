import { Component } from '@angular/core';
import { DeferBlockBehavior, DeferBlockState, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { fakeTheDelay, rendered } from '../../../testing/fake-delay';
import { editorIn, textContent, typeInto } from '../../../testing/written-page';
import { SESSION_PORT, type SessionPort } from '../../core/session/ports/session.port';
import type { DocumentContent } from '../../features/library/models/document.model';
import {
  LIBRARY_PORT,
  type CreateDocumentOutcome,
  type LibraryPort,
  type ListFoldersOutcome,
  type ReadDocumentOutcome,
} from '../../features/library/ports/library.port';
import { OpenDocumentStore } from '../../features/library/stores/open-document.store';
import { SEARCH_PORT, type SearchOutcome, type SearchPort } from '../../features/search/ports/search.port';
import { DocumentView } from './document';
import { addModalMethods } from '../../../testing/dialog';

@Component({ template: '' })
class Elsewhere {}

const waiting = 'Chargement du document…';
const notFound = "Ce document est introuvable. Il n'existe pas, ou vous n'y avez pas accès.";
const failure = "Haversack ne répond pas pour l'instant. Réessayez dans un instant.";
const toSpace = ['Retour à la campagne', '/spaces/brumes'];
const toFolder = ['Retour au dossier', '/spaces/brumes/folders/characters'];

const empty: DocumentContent = { format: 1, blocks: [] };
const textOf = (value: string) => textContent([{ type: 'paragraph', content: [{ type: 'text', text: value }] }]);

function found(id: string, title: string, content = empty, version = '"1"'): ReadDocumentOutcome {
  return { status: 'found', document: { id, folderId: 'characters', title, content }, version };
}

const aria = found('aria', 'Aria');
const elf = found('aria', 'Aria', textOf('Elfe'));
const dwarf = found('brom', 'Brom', textOf('Nain'), '"7"');
const unanswered = new Promise<ReadDocumentOutcome>(() => undefined);
const characters = { id: 'characters', name: 'Personnages', isUnsorted: false, documentCount: 1 };
// Ahead of the folder of the document, so that the first folder read cannot pass for it.
const notes = { id: 'notes', name: 'Notes', isUnsorted: false, documentCount: 0 };
const nothingFound: SearchOutcome = { status: 'found', results: [], totalCount: 0 };

function resultOf(id: string, title: string): SearchOutcome {
  return { status: 'found', results: [{ id, title, lastChangedAt: '2026-12-22T10:00:00Z' }], totalCount: 1 };
}

function present<T>(value: T | null | undefined, what: string): T {
  if (value === null || value === undefined) {
    throw new Error(`No ${what}`);
  }
  return value;
}

async function open(...answers: (ReadDocumentOutcome | Promise<ReadDocumentOutcome>)[]) {
  return openFrom(undefined, ...answers);
}

async function openFrom(state: object | undefined, ...answers: (ReadDocumentOutcome | Promise<ReadDocumentOutcome>)[]) {
  return openWith({ state }, ...answers);
}

async function openWith(
  { state, deferBlockBehavior = DeferBlockBehavior.Playthrough }: { state?: object; deferBlockBehavior?: DeferBlockBehavior },
  ...answers: (ReadDocumentOutcome | Promise<ReadDocumentOutcome>)[]
) {
  const saveContent = vi.fn<LibraryPort['saveContent']>(() => Promise.resolve({ status: 'saved', version: '"2"' }));
  const saveTitle = vi.fn<LibraryPort['saveTitle']>(() => Promise.resolve({ status: 'saved', version: '"2"' }));
  const readDocument = vi.fn<LibraryPort['readDocument']>(() => unanswered);
  for (const answer of answers) {
    readDocument.mockReturnValueOnce(Promise.resolve(answer));
  }
  const listFolders = vi.fn<LibraryPort['listFolders']>(() =>
    Promise.resolve({ status: 'found', folders: [notes, characters] }),
  );
  const createDocument = vi.fn<LibraryPort['createDocument']>(() => Promise.resolve({ status: 'created', documentId: 'drakon' }));
  const library: Pick<LibraryPort, 'readDocument' | 'saveContent' | 'saveTitle' | 'listFolders' | 'createDocument'> = {
    readDocument,
    saveContent,
    saveTitle,
    listFolders,
    createDocument,
  };
  const searchTitles = vi.fn<SearchPort['searchTitles']>(() => Promise.resolve(resultOf('brom', 'Brom')));
  const session: Pick<SessionPort, 'onSignedOut'> = { onSignedOut: () => () => undefined };
  TestBed.configureTestingModule({
    deferBlockBehavior,
    providers: [
      { provide: SESSION_PORT, useValue: session },
      { provide: LIBRARY_PORT, useValue: library },
      { provide: SEARCH_PORT, useValue: { searchTitles } },
      provideRouter([
        { path: 'spaces/:spaceId/documents/:documentId', component: DocumentView },
        { path: '**', component: Elsewhere },
      ]),
    ],
  });
  const harness = await RouterTestingHarness.create();
  const settle = () => rendered(harness.fixture);
  const router = TestBed.inject(Router);
  await router.navigateByUrl('/spaces/brumes/documents/aria', { state: { ...state } });
  await settle();
  const page = () => present(harness.routeNativeElement, 'page');
  const title = () => present(page().querySelector<HTMLElement>('main h1'), 'title');
  const bar = () => page().querySelector<HTMLInputElement>('input[type="search"]');
  const titleField = () => page().querySelector<HTMLTextAreaElement>('main h1 textarea');
  const button = (text: string) =>
    present(
      [...page().querySelectorAll('button')].find((button) => button.textContent.trim() === text),
      `button « ${text} »`,
    );

  const elapse = async (milliseconds: number) => {
    await vi.advanceTimersByTimeAsync(milliseconds);
    await settle();
  };

  return {
    harness,
    readDocument,
    saveContent,
    saveTitle,
    listFolders,
    createDocument,
    searchTitles,
    settle,
    titleField,
    titleError: () => page().querySelector('app-document-title [aria-live="polite"]')?.textContent,
    bar,
    button,
    zone: () => page().querySelector('section'),
    isWide: () => page().querySelector('app-frame')?.classList.contains('wide'),
    address: () => router.url,
    navigationState: () => router.lastSuccessfulNavigation()?.extras.state,
    search: async (text: string) => {
      const input = present(bar(), 'bar');
      input.value = text;
      input.dispatchEvent(new Event('input'));
      input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
      await settle();
    },
    press: async (text: string) => {
      button(text).click();
      await settle();
    },
    chooseResult: async (init: MouseEventInit = {}) => {
      const link = present(page().querySelector<HTMLElement>('section li a'), 'result');
      link.focus();
      link.dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true, ...init }));
      await settle();
    },
    page,
    title,
    text: () => editorIn(page()).page,
    type: async (value: string) => {
      typeInto(editorIn(page()).editor, value);
      await elapse(0);
    },
    elapse,
    typeTitle: async (value: string) => {
      const field = present(titleField(), 'title field');
      field.focus();
      field.value = value;
      field.dispatchEvent(new Event('input'));
      await elapse(0);
    },
    pressEnterInTitle: async () => {
      const lineBreak = new InputEvent('beforeinput', { inputType: 'insertLineBreak', cancelable: true });
      present(titleField(), 'title field').dispatchEvent(lineBreak);
      await elapse(0);
    },
    leaveTitle: async () => {
      present(titleField(), 'title field').blur();
      await elapse(0);
    },
    status: () => page().querySelector('.writing-state [role="status"]')?.textContent.trim(),
    goTo: async (documentId: string) => {
      await harness.navigateByUrl(`/spaces/brumes/documents/${documentId}`);
      await settle();
    },
    // Asked of the store outside a rendering, the next document is there before its loading state is ever shown.
    arrive: async (documentId: string) => {
      const view = present(harness.routeDebugElement, 'view');
      await view.injector.get(OpenDocumentStore).open('brumes', documentId);
      await settle();
    },
    titles: () =>
      [...page().querySelectorAll('h1')].map((heading) => [
        heading.textContent,
        heading.classList.contains('hidden-from-sight'),
      ]),
    back: () => [...page().querySelectorAll('main a')].map((link) => [link.textContent, link.getAttribute('href')]),
    content: () => [...page().querySelectorAll('app-title-search .content > *')].map((child) => child.textContent.trim()),
    retry: async () => {
      const button = present(page().querySelector<HTMLButtonElement>('main button'), 'button « Réessayer »');
      button.focus();
      button.click();
      await settle();
    },
  };
}

describe('DocumentView', () => {
  it('says that the document is loading, under a title of its own, with a way back to the space', async () => {
    const { readDocument, titles, content, back } = await open(unanswered);

    expect(readDocument).toHaveBeenCalledExactlyOnceWith('brumes', 'aria');
    expect(titles()).toEqual([['Haversack', true]]);
    expect(content()).toEqual([waiting]);
    expect(back()).toEqual([toSpace]);
  });

  it('shows the title of a document that has text, takes the focus there and opens the text', async () => {
    const { titles, title, text, back } = await open(elf);

    expect(titles()).toEqual([['Aria', false]]);
    expect(document.activeElement).toBe(title());
    expect(text().textContent).toBe('Elfe');
    expect(back()).toEqual([toFolder]);
  });

  it.each([
    [{ page: 3 }, '/spaces/brumes/folders/characters?page=3'],
    [{ page: 1 }, '/spaces/brumes/folders/characters'],
  ])('goes back to the folder at the page left, here %o', async (state, address) => {
    const { back } = await openFrom(state, aria);

    expect(back()).toEqual([['Retour au dossier', address]]);
  });

  it('says that the document is not found, with nothing to try again', async () => {
    const { page, titles, content, back } = await open({ status: 'notFound' });

    expect(titles()).toEqual([['Haversack', true]]);
    expect(content()).toEqual([notFound]);
    expect(back()).toEqual([toSpace]);
    expect(page().querySelector('main button')).toBeNull();
  });

  it('says that the reading failed, and reads the same document on the next try, the focus on the title', async () => {
    const { readDocument, page, title, retry, back, titles } = await open({ status: 'unavailable' }, elf);
    expect(page().querySelector('[role="alert"] span')?.textContent).toBe(failure);
    expect(page().querySelector('[role="alert"] button')?.textContent).toBe('Réessayer');
    expect(back()).toEqual([toSpace]);
    expect(document.activeElement).not.toBe(title());

    await retry();

    expect(readDocument.mock.calls).toEqual([
      ['brumes', 'aria'],
      ['brumes', 'aria'],
    ]);
    expect(titles()).toEqual([['Aria', false]]);
    expect(document.activeElement).toBe(title());
  });

  it('leaves the focus on the title while the next try is under way, the button gone', async () => {
    const { title, retry } = await open({ status: 'unavailable' }, unanswered);

    await retry();

    expect(document.activeElement).toBe(title());
  });

  it('follows the address from one document to another, without being made again', async () => {
    const { harness, readDocument, title, titles, text, goTo } = await open(elf, dwarf);
    const first = harness.routeDebugElement?.componentInstance as unknown;
    title().blur();

    await goTo('brom');

    expect(harness.routeDebugElement?.componentInstance).toBe(first);
    expect(readDocument).toHaveBeenLastCalledWith('brumes', 'brom');
    expect(titles()).toEqual([['Brom', false]]);
    expect(document.activeElement).toBe(title());
    expect(text().textContent).toBe('Nain');
  });

  describe('the focus, once, as a document opens', () => {
    afterEach(() => {
      vi.useRealTimers();
    });

    it('puts the cursor in the text of an empty document once the editor is ready', async () => {
      const { title, text } = await open(aria);

      expect(title().textContent).toBe('Aria');
      expect(document.activeElement).toBe(text());
    });

    it('puts the cursor in the text of an empty document reached from another', async () => {
      const { goTo, text } = await open(elf, found('brom', 'Brom'));

      await goTo('brom');

      expect(document.activeElement).toBe(text());
    });

    it('puts the cursor in the text when the focus was left nowhere before the editor was ready', async () => {
      const { harness, title, text, settle } = await openWith({ deferBlockBehavior: DeferBlockBehavior.Manual }, aria);
      title().blur();
      expect(document.activeElement).toBe(document.body);

      const [block] = await harness.fixture.getDeferBlocks();
      await block.render(DeferBlockState.Complete);
      await settle();

      expect(document.activeElement).toBe(text());
    });

    it('leaves the focus where the person put it before the editor was ready', async () => {
      const { harness, page, title, text, settle } = await openWith({ deferBlockBehavior: DeferBlockBehavior.Manual }, aria);
      expect(document.activeElement).toBe(title());
      const link = present(page().querySelector<HTMLElement>('main a'), 'way back');
      link.focus();

      const [block] = await harness.fixture.getDeferBlocks();
      await block.render(DeferBlockState.Complete);
      await settle();

      expect(text().textContent).toBe('');
      expect(document.activeElement).toBe(link);
    });

    it('leaves the focus on the title of an empty document whose editor cannot load', async () => {
      const { harness, title, settle } = await openWith({ deferBlockBehavior: DeferBlockBehavior.Manual }, aria);

      const [block] = await harness.fixture.getDeferBlocks();
      await block.render(DeferBlockState.Error);
      await settle();

      expect(document.activeElement).toBe(title());
    });

    it('moves the focus neither on a save nor on a title read again', async () => {
      const { readDocument, saveContent, titles, text, type, elapse } = await open(elf);
      text().focus();
      fakeTheDelay();

      await type('a');
      await elapse(2000);
      expect(saveContent).toHaveBeenCalledOnce();
      expect(document.activeElement).toBe(text());

      saveContent.mockResolvedValueOnce({ status: 'conflict' });
      readDocument.mockResolvedValueOnce(found('aria', 'Aria la Grise', textOf('abElfe'), '"3"'));
      await type('b');
      await elapse(2000);

      expect(titles()).toEqual([['Aria la Grise', false]]);
      expect(document.activeElement).toBe(text());
    });
  });

  describe('the title, corrected in place', () => {
    afterEach(() => {
      vi.useRealTimers();
      vi.restoreAllMocks();
    });

    it('is a field once the editor is there, the focus staying on the title', async () => {
      const { harness, title, titleField, settle } = await openWith({ deferBlockBehavior: DeferBlockBehavior.Manual }, elf);
      const heading = title();
      expect(titleField()).toBeNull();
      expect(document.activeElement).toBe(heading);

      const [block] = await harness.fixture.getDeferBlocks();
      await block.render(DeferBlockState.Complete);
      await settle();

      expect(titleField()?.value).toBe('Aria');
      expect(title()).toBe(heading);
      expect(document.activeElement).toBe(heading);
    });

    it('is not a field while the text can only be read, its content newer than the App', async () => {
      const { titles, titleField } = await open(found('aria', 'Aria', { format: 2, blocks: [] }));

      expect(titles()).toEqual([['Aria', false]]);
      expect(titleField()).toBeNull();
    });

    it('is not a field when the editor cannot load', async () => {
      const { harness, titles, titleField, settle } = await openWith({ deferBlockBehavior: DeferBlockBehavior.Manual }, elf);

      const [block] = await harness.fixture.getDeferBlocks();
      await block.render(DeferBlockState.Error);
      await settle();

      expect(titles()).toEqual([['Aria', false]]);
      expect(titleField()).toBeNull();
    });

    it('is sent two seconds after the last keystroke, and names the screen once saved', async () => {
      const { saveTitle, title, typeTitle, elapse } = await open(elf);
      fakeTheDelay();

      await typeTitle('Aria la Grise ');
      expect(title().getAttribute('aria-label')).toBe('Aria');
      await elapse(2000);

      expect(saveTitle).toHaveBeenCalledExactlyOnceWith('brumes', 'aria', 'Aria la Grise', '"1"', expect.any(AbortSignal));
      expect(title().getAttribute('aria-label')).toBe('Aria la Grise');
    });

    it('is sent at once on leaving the field, which then shows it without its outer spaces', async () => {
      const { saveTitle, titleField, typeTitle, leaveTitle } = await open(elf);
      fakeTheDelay();
      await typeTitle(' Aria la Grise ');

      await leaveTitle();

      expect(saveTitle).toHaveBeenCalledOnce();
      expect(titleField()?.value).toBe('Aria la Grise');
    });

    it('is sent at once as the tab is hidden', async () => {
      const { saveTitle, typeTitle, elapse } = await open(elf);
      fakeTheDelay();
      await typeTitle('Aria la Grise');
      vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('hidden');

      document.dispatchEvent(new Event('visibilitychange'));
      await elapse(0);

      expect(saveTitle).toHaveBeenCalledOnce();
    });

    it('is sent on Enter, which puts the focus in the text', async () => {
      const { saveTitle, text, typeTitle, pressEnterInTitle } = await open(elf);
      fakeTheDelay();
      await typeTitle('Aria la Grise');

      await pressEnterInTitle();

      expect(document.activeElement).toBe(text());
      expect(saveTitle).toHaveBeenCalledOnce();
    });

    it('says under the field why it is not sent', async () => {
      const { saveTitle, titleError, typeTitle, leaveTitle } = await open(elf);
      fakeTheDelay();
      await typeTitle('');

      await leaveTitle();

      expect(titleError()).toBe('Donnez un titre à votre document pour continuer.');
      expect(saveTitle).not.toHaveBeenCalled();
    });

    it('leaves the focus on a title read again where it was', async () => {
      const { readDocument, saveContent, titleField, text, type, elapse } = await open(elf);
      text().focus();
      fakeTheDelay();
      saveContent.mockResolvedValueOnce({ status: 'conflict' });
      readDocument.mockResolvedValueOnce(found('aria', 'Aria la Grise', textOf('Elfe'), '"3"'));

      await type('a');
      await elapse(2000);

      expect(titleField()?.value).toBe('Aria la Grise');
      expect(document.activeElement).toBe(text());
    });

    it('asks for the search shown again, once, when the saved title changes', async () => {
      const { searchTitles, search, typeTitle, leaveTitle, elapse } = await open(elf);
      await search('br');
      fakeTheDelay();
      await typeTitle('Aria la Grise');
      expect(searchTitles).toHaveBeenCalledOnce();

      await leaveTitle();
      await elapse(2000);

      expect(searchTitles.mock.calls).toEqual([
        ['brumes', 'br'],
        ['brumes', 'br'],
      ]);
    });

    it('asks no search again for a save which leaves the title as it was', async () => {
      const { searchTitles, saveContent, search, type, elapse } = await open(elf);
      await search('br');
      fakeTheDelay();

      await type('a');
      await elapse(2000);

      expect(saveContent).toHaveBeenCalledOnce();
      expect(searchTitles).toHaveBeenCalledOnce();
    });
  });

  describe.each([
    ['reached by its address', 'goTo'],
    ['that arrives with no loading state rendered', 'arrive'],
  ] as const)('from one document to another %s', (_name, pass) => {
    afterEach(() => {
      vi.useRealTimers();
    });

    it('sends what is written in the second to it, and nothing of the first', async () => {
      const page = await open(elf, dwarf);
      fakeTheDelay();
      await page.type('a');

      await page[pass]('brom');
      await page.type('b');
      await page.elapse(2000);

      expect(page.saveContent).toHaveBeenCalledExactlyOnceWith('brumes', 'brom', textOf('bNain'), '"7"', expect.any(AbortSignal));
    });

    it('carries nothing of the title of the first to the second', async () => {
      const page = await open(elf, dwarf);
      fakeTheDelay();
      await page.typeTitle('');
      await page.leaveTitle();
      const field = page.titleField();

      await page[pass]('brom');

      expect(page.titleField()?.value).toBe('Brom');
      expect(page.titleField()).not.toBe(field);
      expect(page.titleError()).toBe('');
      await page.typeTitle('Brom le Vieux');
      await page.elapse(2000);
      expect(page.saveTitle).toHaveBeenCalledExactlyOnceWith('brumes', 'brom', 'Brom le Vieux', '"7"', expect.any(AbortSignal));
    });

    it('asks for no search, from a document to another', async () => {
      const page = await open(elf, dwarf);
      await page.search('br');

      await page[pass]('brom');

      expect(page.searchTitles).toHaveBeenCalledOnce();
    });

    it('brings nothing of the first back when undoing in the second', async () => {
      const page = await open(elf, dwarf);
      fakeTheDelay();
      await page.type('a');

      await page[pass]('brom');
      const { editor } = editorIn(page.page());

      expect(editor.can().undo()).toBe(false);
      editor.commands.undo();
      expect(page.text().textContent).toBe('Nain');
    });

    it('saves the second after the first changed elsewhere', async () => {
      const page = await open(elf);
      page.readDocument.mockResolvedValueOnce(found('aria', 'Aria', textOf('Ailleurs'), '"5"')).mockResolvedValueOnce(dwarf);
      page.saveContent.mockResolvedValueOnce({ status: 'conflict' });
      fakeTheDelay();
      await page.type('a');
      await page.elapse(2000);
      expect(page.status()).toBe('Non enregistré');

      await page[pass]('brom');
      expect(page.status()).toBe('Enregistré');
      await page.type('b');
      await page.elapse(2000);

      expect(page.saveContent).toHaveBeenLastCalledWith('brumes', 'brom', textOf('bNain'), '"7"', expect.any(AbortSignal));
    });
  });
});

describe('a search from a document', () => {
  beforeAll(addModalMethods);

  it('offers the search once the document is read, and searches the space the address names', async () => {
    let answer: (outcome: ReadDocumentOutcome) => void = () => undefined;
    const held = new Promise<ReadDocumentOutcome>((resolve) => (answer = resolve));
    const { bar, search, searchTitles, settle } = await open(held);
    expect(bar()).toBeNull();

    answer(aria);
    await held;
    await settle();
    await search('br');

    expect(searchTitles).toHaveBeenCalledExactlyOnceWith('brumes', 'br');
  });

  it('puts the bar and the zone after the title and before the text of the document', async () => {
    const { page, search } = await open(aria);

    await search('br');

    const order = [...page().querySelectorAll('h1, input[type="search"], section, app-document-writing')];
    expect(order.map((element) => element.tagName)).toEqual(['H1', 'INPUT', 'SECTION', 'APP-DOCUMENT-WRITING']);
  });

  it('keeps its frame wide, with the zone closed or open, so that opening it moves nothing', async () => {
    const { isWide, search, press } = await open(aria);
    expect(isWide()).toBe(true);

    await search('br');
    expect(isWide()).toBe(true);
    await press('Fermer');

    expect(isWide()).toBe(true);
  });

  it('keeps its frame wide before its document is read', async () => {
    const { isWide } = await open(unanswered);

    expect(isWide()).toBe(true);
  });

  it('closes the zone and opens the document of the result chosen, whose title takes the focus', async () => {
    const { address, title, titles, zone, search, chooseResult } = await open(aria, dwarf);
    await search('br');

    await chooseResult();

    expect(address()).toBe('/spaces/brumes/documents/brom');
    expect(zone()).toBeNull();
    expect(titles()).toEqual([['Brom', false]]);
    expect(document.activeElement).toBe(title());
  });

  it('leaves the title without the focus until the other document chosen is read, so that its title is read out', async () => {
    const { title, search, chooseResult } = await open(aria, unanswered);
    await search('br');

    await chooseResult();

    expect(document.activeElement).not.toBe(title());
  });

  it('closes the zone and puts the focus on the title when the result chosen is the document open', async () => {
    const { title, zone, search, searchTitles, chooseResult, readDocument } = await open(aria);
    searchTitles.mockResolvedValueOnce(resultOf('aria', 'Aria'));
    await search('ar');

    await chooseResult();

    expect(zone()).toBeNull();
    expect(document.activeElement).toBe(title());
    expect(readDocument).toHaveBeenCalledOnce();
  });

  it('keeps the focus where it is when the document open is asked aside', async () => {
    const { page, zone, search, searchTitles, chooseResult } = await open(aria);
    searchTitles.mockResolvedValueOnce(resultOf('aria', 'Aria'));
    await search('ar');

    await chooseResult({ ctrlKey: true });

    expect(zone()).not.toBeNull();
    expect(document.activeElement).toBe(page().querySelector('section li a'));
  });

  it('reads the folders at the first search, and not again at the next one', async () => {
    const { listFolders, search } = await open(aria);
    expect(listFolders).not.toHaveBeenCalled();

    await search('br');
    await search('bro');

    expect(listFolders).toHaveBeenCalledExactlyOnceWith('brumes');
  });

  it.each(['unavailable', 'notReady'] as const)(
    'reads the folders again at the next text searched after a reading %s, and offers the creation',
    async (status) => {
      const { page, search, searchTitles, listFolders } = await open(aria);
      listFolders.mockResolvedValueOnce({ status });
      searchTitles.mockResolvedValue(nothingFound);
      await search('dra');
      expect(listFolders).toHaveBeenCalledOnce();

      await search('drakon');

      expect(listFolders.mock.calls).toEqual([['brumes'], ['brumes']]);
      expect(page().querySelector('ui-empty-state button')?.textContent.trim()).toBe('Créer « drakon »');
    },
  );

  it.each(['Réessayer', 'Entrée'])(
    'reads the folders again when %s sends the failed search once more, and then offers the creation',
    async (way) => {
      const { page, search, searchTitles, listFolders, press } = await open(aria);
      listFolders.mockResolvedValueOnce({ status: 'unavailable' });
      searchTitles.mockResolvedValueOnce({ status: 'failed' }).mockResolvedValue(nothingFound);
      await search('drakon');

      await (way === 'Entrée' ? search('drakon') : press(way));

      expect(listFolders.mock.calls).toEqual([['brumes'], ['brumes']]);
      expect(page().querySelector('ui-empty-state button')?.textContent.trim()).toBe('Créer « drakon »');
    },
  );

  it('reads nothing once the bar is emptied after a failed reading, and reads again for the same text searched anew', async () => {
    const { search, listFolders, press } = await open(aria);
    listFolders.mockResolvedValueOnce({ status: 'unavailable' });
    await search('br');

    await press('Effacer la recherche');
    expect(listFolders).toHaveBeenCalledOnce();
    await search('br');

    expect(listFolders).toHaveBeenCalledTimes(2);
  });

  it('asks for no other reading of the folders while one is under way', async () => {
    const { listFolders, search } = await open(aria);
    listFolders.mockReturnValueOnce(new Promise(() => undefined));

    await search('br');
    await search('bro');

    expect(listFolders).toHaveBeenCalledExactlyOnceWith('brumes');
  });

  it('searches, and reads the folders of, the space of the document the address passes to', async () => {
    const { harness, listFolders, search, searchTitles, settle } = await open(aria, found('cora', 'Cora'));
    await search('br');

    await harness.navigateByUrl('/spaces/cendres/documents/cora');
    await settle();
    await search('br');

    expect(searchTitles).toHaveBeenLastCalledWith('cendres', 'br');
    expect(listFolders.mock.calls).toEqual([['brumes'], ['cendres']]);
  });

  it.each([
    ['is still being read', new Promise<ListFoldersOutcome>(() => undefined)],
    ['could not be read', Promise.resolve<ListFoldersOutcome>({ status: 'unavailable' })],
    ['is not among those read', Promise.resolve<ListFoldersOutcome>({ status: 'found', folders: [] })],
  ])('offers no creation while the folder of the document %s', async (_, folders) => {
    const { page, search, searchTitles, listFolders } = await open(aria);
    listFolders.mockReturnValueOnce(folders);
    searchTitles.mockResolvedValueOnce(nothingFound);

    await search('drakon');

    expect(page().querySelector('ui-empty-state .explanation')?.textContent.trim()).toBe('Modifiez votre saisie.');
    expect(page().querySelector('ui-empty-state button')).toBeNull();
  });

  async function searchNothing(...answers: ReadDocumentOutcome[]) {
    const view = await open(aria, ...answers);
    view.searchTitles.mockResolvedValueOnce(nothingFound);
    await view.search('drakon');

    return {
      ...view,
      askToCreate: async () => {
        await view.press('Créer « drakon »');
        // The text is settled first, behind a promise that stability does not wait for.
        await new Promise((resolve) => setTimeout(resolve));
        await view.settle();
      },
    };
  }

  it('opens the window of a new document of the title searched, in the folder of the document', async () => {
    const { page, press, askToCreate, createDocument } = await searchNothing();

    await askToCreate();

    const dialog = present(page().querySelector('dialog'), 'window');
    expect(dialog.open).toBe(true);
    expect(dialog.querySelector('p')?.textContent).toBe('Dans le dossier Personnages.');
    expect(dialog.querySelector('input')?.value).toBe('drakon');
    await press('Créer');
    expect(createDocument).toHaveBeenCalledExactlyOnceWith('brumes', 'characters', 'drakon', expect.any(String));
  });

  it('closes the zone and opens the awaited document', async () => {
    const { press, askToCreate, address, text, titles, zone, bar } = await searchNothing(found('drakon', 'drakon'));
    await askToCreate();

    await press('Créer');

    expect(address()).toBe('/spaces/brumes/documents/drakon');
    expect(titles()).toEqual([['drakon', false]]);
    expect(document.activeElement).toBe(text());
    expect(zone()).toBeNull();
    expect(bar()?.value).toBe('');
  });

  it('stays on its document and asks again for the search shown once a document no longer awaited is created', async () => {
    const view = await searchNothing();
    let answer: (outcome: CreateDocumentOutcome) => void = () => undefined;
    view.createDocument.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    await view.askToCreate();
    await view.press('Créer');
    await view.press('Annuler');
    // The window of a browser gives the focus back to what opened it, which jsdom does not.
    view.button('Créer « drakon »').focus();
    view.searchTitles.mockResolvedValueOnce(resultOf('drakon', 'drakon'));

    answer({ status: 'created', documentId: 'drakon' });
    await new Promise((resolve) => setTimeout(resolve));
    await view.settle();

    expect(view.searchTitles.mock.calls).toEqual([
      ['brumes', 'drakon'],
      ['brumes', 'drakon'],
    ]);
    expect(view.page().querySelector('section li a')?.textContent).toBe('drakon');
    expect(document.activeElement).toBe(view.page().querySelector('section h2'));
    expect(view.address()).toBe('/spaces/brumes/documents/aria');
    expect(view.readDocument).toHaveBeenCalledOnce();
  });

  it('opens the folder of the document, asking for the focus on the folders, when the search fails', async () => {
    const { address, navigationState, search, searchTitles, press } = await open(aria);
    searchTitles.mockResolvedValueOnce({ status: 'failed' });
    await search('br');

    await press('Ouvrir les dossiers');

    expect(address()).toBe('/spaces/brumes/folders/characters');
    expect(navigationState()).toEqual({ focusFolders: true });
  });
});
