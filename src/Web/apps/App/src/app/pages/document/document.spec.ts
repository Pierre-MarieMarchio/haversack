import { Component } from '@angular/core';
import { DeferBlockBehavior, DeferBlockState, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { fakeTheDelay, rendered } from '../../../testing/fake-delay';
import { editorIn, textContent, typeInto } from '../../../testing/written-page';
import { SESSION_PORT, type SessionPort } from '../../core/session/ports/session.port';
import type { DocumentContent } from '../../features/library/models/document.model';
import { LIBRARY_PORT, type LibraryPort, type ReadDocumentOutcome } from '../../features/library/ports/library.port';
import { OpenDocumentStore } from '../../features/library/stores/open-document.store';
import { DocumentView } from './document';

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
  const readDocument = vi.fn<LibraryPort['readDocument']>(() => unanswered);
  for (const answer of answers) {
    readDocument.mockReturnValueOnce(Promise.resolve(answer));
  }
  const library: Pick<LibraryPort, 'readDocument' | 'saveContent'> = { readDocument, saveContent };
  const session: Pick<SessionPort, 'onSignedOut'> = { onSignedOut: () => () => undefined };
  TestBed.configureTestingModule({
    deferBlockBehavior,
    providers: [
      { provide: SESSION_PORT, useValue: session },
      { provide: LIBRARY_PORT, useValue: library },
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

  const elapse = async (milliseconds: number) => {
    await vi.advanceTimersByTimeAsync(milliseconds);
    await settle();
  };

  return {
    harness,
    readDocument,
    saveContent,
    settle,
    page,
    title,
    text: () => editorIn(page()).page,
    type: async (value: string) => {
      typeInto(editorIn(page()).editor, value);
      await elapse(0);
    },
    elapse,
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
    content: () => [...page().querySelectorAll('main > h1 ~ *')].map((child) => child.textContent.trim()),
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
