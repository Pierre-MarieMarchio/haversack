import { Location } from '@angular/common';
import { DeferBlockBehavior, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { addModalMethods } from '../testing/dialog';
import { FakeApi, json, tokens } from '../testing/fake-api';
import { fakeTheDelay, fakeTheTimeLimit } from '../testing/fake-delay';
import { editorIn, found, textContent, typeInto } from '../testing/written-page';
import { App } from './app';
import { appConfig } from './app.config';
import { OnlineSession } from './core/session/online/online-session';
import { SESSION_PORT, type SessionPort } from './core/session/ports/session.port';
import {
  type CreateDocumentOutcome,
  LIBRARY_PORT,
  type LibraryPort,
  type SaveContentOutcome,
} from './features/library/ports/library.port';
import { SEARCH_PORT, type SearchOutcome, type SearchPort } from './features/search/ports/search.port';
import { SPACES_PORT, type SpacesPort } from './features/spaces/ports/spaces.port';

const folderAddress = '/spaces/brumes/folders/notes';
const ariaAddress = '/spaces/brumes/documents/aria';
const bromAddress = '/spaces/brumes/documents/brom';
const drakonAddress = '/spaces/brumes/documents/drakon';
const spaceAddress = '/spaces/brumes';

const texts: Readonly<Record<string, string>> = { aria: 'Elfe', brom: 'Nain', drakon: 'Feu' };
const textOf = (value: string) => textContent([{ type: 'paragraph', content: [{ type: 'text', text: value }] }]);

function reading(documentId: string, content = textOf(texts[documentId]), version = '"1"', title = documentId) {
  return {
    status: 'found' as const,
    document: { id: documentId, folderId: 'notes', title, content },
    version,
  };
}

const resultsOf = (...titles: string[]): SearchOutcome => ({
  status: 'found',
  results: titles.map((title) => ({ id: title, title, lastChangedAt: '2026-12-22T10:00:00Z' })),
  totalCount: titles.length,
});

/** With `server`, the library is the one the app configures, asking it. */
async function open(server?: FakeApi) {
  const signedOutElsewhere = new Set<() => void>();
  const session: SessionPort = {
    restore: () => Promise.resolve('signedIn'),
    signIn: () => Promise.resolve('signedIn'),
    signOut: () => Promise.resolve(),
    onSignedOut: (listener) => {
      signedOutElsewhere.add(listener);
      return () => {
        signedOutElsewhere.delete(listener);
      };
    },
  };
  const spaces: Pick<SpacesPort, 'read' | 'list' | 'readLimit'> = {
    read: (spaceId) => Promise.resolve({ status: 'found', space: { id: spaceId, name: spaceId } }),
    list: () => Promise.resolve({ status: 'listed', spaces: [] }),
    readLimit: () => Promise.resolve({ status: 'unavailable' }),
  };
  const listDocuments = vi.fn<LibraryPort['listDocuments']>(() =>
    Promise.resolve({ status: 'found', documents: [{ id: 'aria', title: 'aria' }], page: 1, totalPages: 1, totalCount: 1 }),
  );
  const readDocument = vi.fn<LibraryPort['readDocument']>((_, documentId) => Promise.resolve(reading(documentId)));
  const saveContent = vi.fn<LibraryPort['saveContent']>(() => Promise.resolve({ status: 'saved', version: '"2"' }));
  const createDocument = vi.fn<LibraryPort['createDocument']>(() =>
    Promise.resolve({ status: 'created', documentId: 'drakon' }),
  );
  const saveTitle = vi.fn<LibraryPort['saveTitle']>(() => Promise.resolve({ status: 'saved', version: '"2"' }));
  const library: LibraryPort = {
    listFolders: () =>
      Promise.resolve({ status: 'found', folders: [{ id: 'notes', name: 'Notes', isUnsorted: false, documentCount: 1 }] }),
    listDocuments,
    createDocument,
    readDocument,
    saveContent,
    saveTitle,
  };
  const searchTitles = vi.fn<SearchPort['searchTitles']>(() => Promise.resolve(resultsOf('brom')));
  TestBed.configureTestingModule({
    deferBlockBehavior: DeferBlockBehavior.Playthrough,
    // The app's own providers, for the router as it is set up, with the server faked.
    providers: [
      appConfig.providers,
      { provide: SESSION_PORT, useValue: session },
      { provide: SPACES_PORT, useValue: spaces },
      { provide: SEARCH_PORT, useValue: { searchTitles } },
      server === undefined
        ? { provide: LIBRARY_PORT, useValue: library }
        : { provide: OnlineSession, useValue: new OnlineSession({ baseUrl: 'http://site.test', fetch: server.fetch }) },
    ],
  });
  const root = TestBed.createComponent(App);
  const router = TestBed.inject(Router);
  router.setUpLocationChangeListener();
  for (const address of [folderAddress, ariaAddress]) {
    await router.navigateByUrl(address);
    await root.whenStable();
  }
  const screen = root.nativeElement as HTMLElement;
  // The server's answer is read on real time, which the App does not wait for to be stable.
  await vi.waitFor(() => editorIn(screen));
  fakeTheDelay();

  // Not whenStable: a departure that waits keeps the App unstable.
  const pass = async (milliseconds = 10) => {
    await vi.advanceTimersByTimeAsync(milliseconds);
    // The rendering an answer schedules at the very end of this time.
    await vi.advanceTimersByTimeAsync(10);
  };
  const control = (name: string) =>
    found(
      [...screen.querySelectorAll<HTMLElement>('a, button')].find((candidate) => candidate.textContent.trim() === name),
      `« ${name} »`,
    );
  const click = async (name: string) => {
    control(name).click();
    await pass();
  };
  const dialog = () => found(screen.querySelector<HTMLDialogElement>('app-leave-dialog dialog'), 'window');

  const endSession = () => {
    for (const listener of signedOutElsewhere) {
      listener();
    }
  };

  return {
    screen,
    saveContent,
    saveTitle,
    readDocument,
    listDocuments,
    createDocument,
    searchTitles,
    pass,
    click,
    // A browser gives the focus to what is pressed, which `click` alone does not.
    press: async (name: string) => {
      control(name).focus();
      await click(name);
    },
    search: async (text: string) => {
      const bar = found(screen.querySelector<HTMLInputElement>('input[type="search"]'), 'search bar');
      bar.value = text;
      bar.dispatchEvent(new Event('input'));
      bar.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
      await pass();
    },
    chooseResult: async () => {
      const result = found(screen.querySelector<HTMLAnchorElement>('section li a'), 'result');
      result.focus();
      result.click();
      await pass();
    },
    zone: () => screen.querySelector('section'),
    isCreating: () => screen.querySelector<HTMLDialogElement>('app-new-document dialog')?.open ?? false,
    button: control,
    state: () => screen.querySelector('.writing-state [role="status"]')?.textContent.trim(),
    results: () => [...screen.querySelectorAll('section li a')].map((link) => link.textContent),
    focused: () => document.activeElement,
    heading: () => screen.querySelector('main h1'),
    address: () => router.url,
    shownAddress: () => TestBed.inject(Location).path(),
    go: async (address: string) => {
      void router.navigateByUrl(address);
      await pass();
    },
    browserBack: async () => {
      TestBed.inject(Location).back();
      await pass();
    },
    type: async (value: string) => {
      typeInto(editorIn(screen).editor, value);
      await pass(0);
    },
    typeTitle: async (value: string) => {
      const field = found(screen.querySelector<HTMLTextAreaElement>('main h1 textarea'), 'title field');
      field.focus();
      field.value = value;
      field.dispatchEvent(new Event('input'));
      await pass(0);
    },
    editor: () => editorIn(screen).editor,
    editorElement: () => screen.querySelector('app-document-editor'),
    text: () => editorIn(screen).page.textContent,
    title: () => screen.querySelector('main h1')?.textContent,
    isAsking: () => screen.querySelector<HTMLDialogElement>('app-leave-dialog dialog')?.open ?? false,
    windows: () => screen.querySelectorAll('dialog[open]').length,
    question: () => dialog().querySelector('h2')?.textContent,
    choices: () => [...dialog().querySelectorAll('button')].map((button) => button.textContent.trim()),
    /** What the browser does to a modal window on Escape. */
    escape: async () => {
      dialog().close();
      await pass();
    },
    heldAnswer: () => {
      let answer: (outcome: SaveContentOutcome) => void = () => undefined;
      saveContent.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
      return async (outcome: SaveContentOutcome) => {
        answer(outcome);
        await pass();
      };
    },
    endSession,
    signOutElsewhere: async () => {
      endSession();
      await pass();
    },
  };
}

type Screen = Awaited<ReturnType<typeof open>>;

const causes = [
  [
    'the send got no answer',
    ({ saveContent }: Screen) => {
      saveContent.mockResolvedValue({ status: 'failed' });
    },
  ],
  [
    'the document is too large',
    ({ saveContent }: Screen) => {
      saveContent.mockResolvedValue({ status: 'tooLarge' });
    },
  ],
  [
    'the document changed elsewhere',
    ({ saveContent, readDocument }: Screen) => {
      saveContent.mockResolvedValue({ status: 'conflict' });
      readDocument.mockResolvedValueOnce(reading('aria', textOf('Ailleurs'), '"5"'));
    },
  ],
] as const;

async function leaveUnsaved() {
  const page = await open();
  page.saveContent.mockResolvedValue({ status: 'failed' });
  await page.type('a');
  await page.click('Retour au dossier');

  return page;
}

describe('leaving a document', () => {
  beforeAll(addModalMethods);

  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  describe('with all of it sent in time', () => {
    it('sends what was typed at once, and reads the list of the folder once it is answered', async () => {
      const page = await open();
      const answer = page.heldAnswer();
      const lists = page.listDocuments.mock.calls.length;
      await page.type('a');

      await page.click('Retour au dossier');

      expect(page.saveContent).toHaveBeenCalledExactlyOnceWith('brumes', 'aria', textOf('aElfe'), '"1"', expect.any(AbortSignal));
      expect(page.address()).toBe(ariaAddress);
      expect(page.listDocuments).toHaveBeenCalledTimes(lists);

      await answer({ status: 'saved', version: '"2"' });

      expect(page.address()).toBe(folderAddress);
      expect(page.listDocuments).toHaveBeenCalledTimes(lists + 1);
    });

    it('goes at once with nothing to send', async () => {
      const page = await open();

      await page.click('Retour au dossier');

      expect(page.address()).toBe(folderAddress);
      expect(page.saveContent).not.toHaveBeenCalled();
      expect(page.windows()).toBe(0);
    });

    it('waits for the send already under way, and sends it once', async () => {
      const page = await open();
      const answer = page.heldAnswer();
      await page.type('a');
      await page.pass(2000);

      await page.click('Retour au dossier');
      expect(page.address()).toBe(ariaAddress);
      await answer({ status: 'saved', version: '"2"' });

      expect(page.address()).toBe(folderAddress);
      expect(page.saveContent).toHaveBeenCalledOnce();
    });

    it('sends to the first document what was written there, then opens the second', async () => {
      const page = await open();
      const answer = page.heldAnswer();
      await page.type('a');

      await page.go(bromAddress);

      expect(page.saveContent).toHaveBeenCalledExactlyOnceWith('brumes', 'aria', textOf('aElfe'), '"1"', expect.any(AbortSignal));
      expect(page.readDocument).toHaveBeenLastCalledWith('brumes', 'aria');
      await answer({ status: 'saved', version: '"2"' });
      expect(page.address()).toBe(bromAddress);
      expect(page.title()).toBe('brom');
      expect(page.text()).toBe('Nain');
    });
  });

  describe.each(causes)('when %s', (_cause, arrange) => {
    async function ask() {
      const page = await open();
      arrange(page);
      await page.type('a');
      await page.click('Retour au dossier');

      return page;
    }

    it('asks, on the same screen', async () => {
      const page = await ask();

      expect(page.isAsking()).toBe(true);
      expect(page.question()).toBe("Votre saisie n'est pas enregistrée.");
      expect(page.choices()).toEqual(['Rester', 'Partir et perdre la saisie']);
      expect(page.address()).toBe(ariaAddress);
    });

    it.each([
      ['the button', (page: Screen) => page.click('Rester')],
      ['Escape', (page: Screen) => page.escape()],
    ])('stays with %s, the editor, its text and its undo untouched', async (_way, stay) => {
      const page = await ask();
      const [element, editor] = [page.editorElement(), page.editor()];

      await stay(page);

      expect(page.isAsking()).toBe(false);
      expect(page.address()).toBe(ariaAddress);
      expect(page.editorElement()).toBe(element);
      expect(page.editor()).toBe(editor);
      expect(page.text()).toBe('aElfe');
      editor.commands.undo();
      expect(page.text()).toBe('Elfe');
    });

    it('asks again at the next departure after staying', async () => {
      const page = await ask();
      await page.click('Rester');

      await page.click('Retour au dossier');

      expect(page.isAsking()).toBe(true);
    });

    it('leaves when the writer chooses to lose what was typed', async () => {
      const page = await ask();

      await page.click('Partir et perdre la saisie');

      expect(page.address()).toBe(folderAddress);
      expect(page.windows()).toBe(0);
    });
  });

  describe('with a title being corrected', () => {
    it('sends it at once, and leaves once it is answered', async () => {
      const page = await open();
      await page.typeTitle('Aria la Grise');

      await page.click('Retour au dossier');

      expect(page.saveTitle).toHaveBeenCalledExactlyOnceWith('brumes', 'aria', 'Aria la Grise', '"1"', expect.any(AbortSignal));
      expect(page.address()).toBe(folderAddress);
    });

    it('asks when it is refused, and leaves without it', async () => {
      const page = await open();
      await page.typeTitle('  ');

      await page.click('Retour au dossier');

      expect(page.isAsking()).toBe(true);
      expect(page.question()).toBe("Votre saisie n'est pas enregistrée.");
      await page.click('Partir et perdre la saisie');
      expect(page.address()).toBe(folderAddress);
      expect(page.saveTitle).not.toHaveBeenCalled();
    });
  });

  describe('a second time before the first is settled', () => {
    it('asks once when both waited for the send, and leaves for the second', async () => {
      const page = await open();
      const answer = page.heldAnswer();
      await page.type('a');
      await page.click('Retour au dossier');

      await page.go(spaceAddress);
      await answer({ status: 'failed' });

      expect(page.windows()).toBe(1);
      await page.click('Partir et perdre la saisie');
      expect(page.address()).toBe(folderAddress);
      expect(page.windows()).toBe(0);
    });

    it('counts its 30 seconds from the first departure, asks once, and leaves for the second', async () => {
      const page = await open();
      page.heldAnswer();
      await page.type('a');
      await page.click('Retour au dossier');
      await page.pass(10_000);
      await page.go(bromAddress);

      await page.pass(20_000);
      expect(page.windows()).toBe(1);
      await page.click('Partir et perdre la saisie');

      expect(page.address()).toBe(bromAddress);
      await page.pass(10_000);
      expect(page.windows()).toBe(0);
    });

    it('keeps the window open, sends nothing more, and leaves for the second', async () => {
      const page = await leaveUnsaved();

      await page.go(bromAddress);

      expect(page.windows()).toBe(1);
      expect(page.saveContent).toHaveBeenCalledOnce();
      expect(page.address()).toBe(ariaAddress);
      await page.click('Partir et perdre la saisie');
      expect(page.address()).toBe(bromAddress);
      expect(page.windows()).toBe(0);
      expect(page.text()).toBe('Nain');
    });
  });

  it('goes on to the last departure asked, once all is saved while the window asks', async () => {
    const page = await open();
    const answerFirst = page.heldAnswer();
    await page.type('a');
    await page.click('Retour au dossier');
    await page.type('b');
    await answerFirst({ status: 'failed' });
    expect(page.isAsking()).toBe(true);
    await page.go(bromAddress);
    const answerAgain = page.heldAnswer();
    const answerLast = page.heldAnswer();

    await page.pass(2000);
    await answerAgain({ status: 'saved', version: '"2"' });
    expect(page.isAsking()).toBe(true);
    await answerLast({ status: 'saved', version: '"3"' });

    expect(page.windows()).toBe(0);
    expect(page.address()).toBe(bromAddress);
    expect(page.saveContent).toHaveBeenLastCalledWith('brumes', 'aria', textOf('abElfe'), '"2"', expect.any(AbortSignal));
  });

  describe.each([
    ['another document on the same screen', bromAddress],
    ['its folder', folderAddress],
  ])('back to a document left unsaved by way of %s', (_way, away) => {
    it('writes from the version read again, whatever the send it gave up answers then', async () => {
      const page = await open();
      const answerGivenUp = page.heldAnswer();
      await page.type('a');
      await page.go(away);
      await page.pass(30_000);
      await page.click('Partir et perdre la saisie');
      expect(page.saveContent.mock.calls[0][4].aborted).toBe(true);
      await page.go(ariaAddress);

      await answerGivenUp({ status: 'saved', version: '"2"' });
      await page.type('c');
      await page.pass(2000);

      expect(page.saveContent).toHaveBeenLastCalledWith('brumes', 'aria', textOf('cElfe'), '"1"', expect.any(AbortSignal));
      expect(page.saveContent).toHaveBeenCalledTimes(2);
      expect(page.screen.querySelector('ui-message')).toBeNull();
    });
  });

  describe('by the Back button of the browser', () => {
    it('stays on the document, at its address, and Back still asks to leave for the folder', async () => {
      const page = await open();
      page.saveContent.mockResolvedValue({ status: 'failed' });
      await page.type('a');

      await page.browserBack();
      expect(page.isAsking()).toBe(true);
      await page.click('Rester');

      expect(page.address()).toBe(ariaAddress);
      expect(page.shownAddress()).toBe(ariaAddress);
      expect(page.text()).toBe('aElfe');
      await page.browserBack();
      await page.click('Partir et perdre la saisie');
      expect(page.address()).toBe(folderAddress);
      expect(page.shownAddress()).toBe(folderAddress);
    });
  });

  describe('because the session ended', () => {
    function expectTheWelcomePage(page: Screen) {
      expect(page.address()).toBe('/');
      expect(page.windows()).toBe(0);
      expect(page.screen.querySelector('a[href="/sign-in"]')).not.toBeNull();
      expect(page.screen.textContent).not.toContain('Elfe');
    }

    it('leaves a document with nothing typed', async () => {
      const page = await open();

      await page.signOutElsewhere();

      expectTheWelcomePage(page);
    });

    it('leaves a document with a text not sent yet, without sending it', async () => {
      const page = await open();
      await page.type('a');

      await page.signOutElsewhere();
      await page.pass(2000);

      expectTheWelcomePage(page);
      expect(page.saveContent).not.toHaveBeenCalled();
    });

    it('sends no title from the field the browser leaves as it removes it', async () => {
      const page = await open();
      await page.typeTitle('Aria la Grise');

      page.endSession();
      found(page.screen.querySelector<HTMLTextAreaElement>('main h1 textarea'), 'title field').blur();
      await page.pass();

      expect(page.saveTitle).not.toHaveBeenCalled();
    });

    it('does not wait for the send a departure was waiting for', async () => {
      const page = await open();
      page.heldAnswer();
      await page.type('a');
      await page.click('Retour au dossier');

      await page.signOutElsewhere();

      expectTheWelcomePage(page);
    });

    it('closes the window that asked, and leaves', async () => {
      const page = await leaveUnsaved();

      await page.signOutElsewhere();

      expectTheWelcomePage(page);
    });

    it('asks nothing when the send ends the session and fails', async () => {
      const page = await open();
      page.saveContent.mockImplementationOnce(async () => {
        await page.signOutElsewhere();
        return { status: 'refused' };
      });
      await page.type('a');

      await page.click('Retour au dossier');
      await page.pass();

      expectTheWelcomePage(page);
    });
  });

  describe('with a server slow to answer a send', () => {
    const documentPath = '/api/v1/spaces/brumes/documents/aria';
    const contentPath = `${documentPath}/content`;
    const never = () => new Promise<Response>(() => undefined);
    const answeredAfter = (milliseconds: number, answer: Response) => () =>
      new Promise<Response>((resolve) => setTimeout(resolve, milliseconds, answer));
    const kept = () => new Response(null, { status: 204, headers: { ETag: '"2"' } });

    function serverOf(kept = { version: '"1"', value: 'Elfe' }) {
      return new FakeApi().answer(documentPath, () => {
        const answer = json(200, {
          id: 'aria',
          folderId: 'notes',
          title: 'aria',
          contentFormat: 1,
          blocks: textOf(kept.value).blocks,
        });
        answer.headers.set('ETag', kept.version);
        return answer;
      });
    }

    async function typeThere(server: FakeApi) {
      const page = await open(server);
      fakeTheTimeLimit();
      await page.type('a');

      return {
        ...page,
        state: () => page.screen.querySelector('.writing-state [role="status"]')?.textContent.trim(),
      };
    }

    async function leaveAfterTyping(server: FakeApi) {
      const page = await typeThere(server);
      await page.click('Retour au dossier');

      return page;
    }

    it('keeps a send answered after 60 seconds, without sending it again', async () => {
      const server = serverOf().answer(contentPath, answeredAfter(60_000, kept()));
      const page = await typeThere(server);

      await page.pass(2000);
      await page.pass(60_000);

      expect(page.state()).toBe('Enregistré');
      expect(page.screen.querySelector('ui-message')).toBeNull();
      expect(server.to(contentPath)).toHaveLength(1);
    });

    it('asks a departure after 30 seconds of that send, then goes on by itself once it is answered', async () => {
      const server = serverOf().answer(contentPath, answeredAfter(60_000, kept()));
      const page = await leaveAfterTyping(server);

      await page.pass(29_000);
      expect(page.isAsking()).toBe(false);
      await page.pass(1_000);
      expect(page.isAsking()).toBe(true);
      expect(server.to(contentPath)[0].signal.aborted).toBe(false);
      await page.pass(30_000);

      expect(page.windows()).toBe(0);
      expect(page.address()).toBe(folderAddress);
      expect(server.to(contentPath)).toHaveLength(1);
    });

    it('gives a departure 30 seconds in all, the reading after a conflict included', async () => {
      const server = serverOf().answer(contentPath, answeredAfter(29_000, new Response(null, { status: 412 })));
      const page = await leaveAfterTyping(server);
      server.answer(documentPath, never);

      await page.pass(29_000);
      expect(server.to(documentPath)).toHaveLength(2);
      expect(page.isAsking()).toBe(false);
      await page.pass(1_000);

      expect(page.isAsking()).toBe(true);
    });

    it.each([
      ['the send', never, 1],
      ['the reading after a conflict', () => new Response(null, { status: 412 }), 2],
    ])('cuts %s when the writer chooses to lose what was typed, and sends nothing more', async (_call, answer, readings) => {
      const server = serverOf().answer(contentPath, answer);
      const page = await typeThere(server);
      if (readings > 1) {
        server.answer(documentPath, never);
      }
      await page.click('Retour au dossier');
      await page.type('b');
      await page.pass(30_000);
      const onItsWay = server.seen.at(-1);
      expect(onItsWay?.signal.aborted).toBe(false);

      await page.click('Partir et perdre la saisie');

      expect(page.address()).toBe(folderAddress);
      expect(onItsWay?.signal.aborted).toBe(true);
      await page.pass(200_000);
      expect(server.to(contentPath)).toHaveLength(1);
      expect(server.to(documentPath)).toHaveLength(readings);
    });

    it('does not cut the send when the writer stays', async () => {
      const server = serverOf().answer(contentPath, answeredAfter(60_000, kept()));
      const page = await leaveAfterTyping(server);
      await page.pass(30_000);

      await page.click('Rester');

      expect(server.to(contentPath)[0].signal.aborted).toBe(false);
      await page.pass(30_000);
      expect(page.state()).toBe('Enregistré');
      expect(server.to(contentPath)).toHaveLength(1);
    });

    it('does not cut the send when the session ends', async () => {
      const server = serverOf().answer(contentPath, never);
      const page = await leaveAfterTyping(server);

      await page.signOutElsewhere();

      expect(page.address()).toBe('/');
      expect(server.to(contentPath)[0].signal.aborted).toBe(false);
    });

    it.each([
      ['another document on the same screen', bromAddress],
      ['its folder', folderAddress],
    ])('overwrites nothing of a given up send the server writes after all, back by way of %s', async (_way, away) => {
      const held = { version: '"1"', value: 'Elfe' };
      const server = serverOf(held).answer(contentPath, never);
      const page = await typeThere(server);
      await page.go(away);
      await page.pass(30_000);
      await page.click('Partir et perdre la saisie');
      await page.go(ariaAddress);
      // The server had the whole send, and writes it after this reading.
      Object.assign(held, { version: '"2"', value: 'aElfe' });
      server.answer(contentPath, () => new Response(null, { status: 412 }));

      await page.type('c');
      await page.pass(2000);

      expect(page.screen.textContent).toContain('Ce document a changé ailleurs.');
      expect(page.text()).toBe('cElfe');
      expect(server.to(contentPath).map((request) => request.headers.get('If-Match'))).toEqual(['"1"', '"1"']);
    });

    it('cuts after 3 minutes a send never answered, then finds that the send sent again had been kept', async () => {
      const held = { version: '"1"', value: 'Elfe' };
      const server = serverOf(held);
      server.answer(contentPath, () => {
        Object.assign(held, { version: '"2"', value: 'aElfe' });
        server.answer(contentPath, () => new Response(null, { status: 412 }));
        return never();
      });
      const page = await leaveAfterTyping(server);

      await page.pass(30_000);
      await page.click('Rester');
      await page.pass(150_000);
      expect(page.state()).toBe('Non enregistré');
      await page.click('Réessayer');

      expect(page.state()).toBe('Enregistré');
      expect(page.screen.querySelector('ui-message')).toBeNull();
      expect(server.to(contentPath).map((request) => request.headers.get('If-Match'))).toEqual(['"1"', '"1"']);
    });

    it('cuts after 3 minutes a send waiting for a token renewal, and sends nothing late once it answers', async () => {
      let renew: (answer: Response) => void = () => undefined;
      const server = serverOf()
        .answer(contentPath, () => new Response(null, { status: 401 }))
        .answer('/api/v1/auth/refresh', () => new Promise<Response>((resolve) => (renew = resolve)));
      const page = await leaveAfterTyping(server);

      await page.pass(30_000);
      await page.click('Rester');
      await page.pass(150_000);
      expect(page.state()).toBe('Non enregistré');

      server.answer(contentPath, () => new Response(null, { status: 204, headers: { ETag: '"2"' } }));
      renew(json(200, tokens));
      await page.pass();
      expect(server.to(contentPath)).toHaveLength(1);
      await page.click('Réessayer');

      expect(page.state()).toBe('Enregistré');
      expect(server.to(contentPath)).toHaveLength(2);
    });
  });

  it('keeps the same editor, with its undo, through a save, a failure, a title read again and a choice to stay', async () => {
    const page = await open();
    const [element, editor] = [page.editorElement(), page.editor()];
    const expectTheSameEditor = () => {
      expect(page.editorElement()).toBe(element);
      expect(page.editor()).toBe(editor);
    };

    await page.type('a');
    await page.pass(2000);
    expect(page.saveContent).toHaveBeenCalledOnce();
    expectTheSameEditor();

    page.saveContent.mockResolvedValueOnce({ status: 'conflict' });
    page.readDocument.mockResolvedValueOnce(reading('aria', textOf('abElfe'), '"3"', 'Aria la Grise'));
    await page.type('b');
    await page.pass(2000);
    expect(page.title()).toBe('Aria la Grise');
    expectTheSameEditor();

    page.saveContent.mockResolvedValue({ status: 'failed' });
    await page.type('c');
    await page.pass(2000);
    expectTheSameEditor();

    await page.click('Retour au dossier');
    await page.click('Rester');
    expectTheSameEditor();
    expect(editor.can().undo()).toBe(true);
  });
});

async function chooseAResult(page: Screen) {
  await page.search('br');
  await page.chooseResult();
}

async function searchForNothing(page: Screen) {
  page.searchTitles.mockResolvedValueOnce(resultsOf());
  await page.search('drakon');
}

async function askToCreate(page: Screen) {
  await page.press('Créer « drakon »');
}

async function askForTheFolders(page: Screen) {
  page.searchTitles.mockResolvedValueOnce({ status: 'failed' });
  await page.search('br');
  await page.press('Ouvrir les dossiers');
}

describe('a search from a document being written', () => {
  beforeAll(addModalMethods);

  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  it('keeps the same editor, its text and its undo while the results open, come, fail and close', async () => {
    const page = await open();
    await page.type('a');
    const [element, editor] = [page.editorElement(), page.editor()];
    const expectTheSameEditor = () => {
      expect(page.editorElement()).toBe(element);
      expect(page.editor()).toBe(editor);
      expect(page.text()).toBe('aElfe');
    };
    let answer: (outcome: SearchOutcome) => void = () => undefined;
    page.searchTitles.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));

    await page.search('br');
    expect(page.zone()).not.toBeNull();
    expectTheSameEditor();

    answer(resultsOf('brom'));
    await page.pass();
    expect(page.results()).toEqual(['brom']);
    expectTheSameEditor();

    page.searchTitles.mockResolvedValueOnce({ status: 'failed' });
    await page.search('bro');
    expectTheSameEditor();

    await page.click('Fermer');
    expect(page.zone()).toBeNull();
    expectTheSameEditor();
    editor.commands.undo();
    expect(page.text()).toBe('Elfe');
  });

  it('neither leaves, asks nor makes the editor again when the result chosen is the document open', async () => {
    const page = await open();
    page.saveContent.mockResolvedValue({ status: 'failed' });
    page.searchTitles.mockResolvedValueOnce(resultsOf('aria'));
    await page.type('a');
    const [element, editor] = [page.editorElement(), page.editor()];

    await page.search('ar');
    await page.chooseResult();

    expect(page.saveContent).not.toHaveBeenCalled();
    expect(page.windows()).toBe(0);
    expect(page.editorElement()).toBe(element);
    expect(page.editor()).toBe(editor);
    expect(page.text()).toBe('aElfe');
    expect(page.focused()).toBe(page.heading());
  });

  describe.each([
    ['a result is chosen', chooseAResult, bromAddress],
    ['the folders are asked for after a failed search', askForTheFolders, folderAddress],
  ])('when %s with a text not sent yet', (_departure, depart, destination) => {
    it('sends it to this document before leaving, and Back comes to this document again', async () => {
      const page = await open();
      const answer = page.heldAnswer();
      await page.type('a');

      await depart(page);

      expect(page.saveContent).toHaveBeenCalledExactlyOnceWith('brumes', 'aria', textOf('aElfe'), '"1"', expect.any(AbortSignal));
      expect(page.address()).toBe(ariaAddress);
      expect(page.readDocument).toHaveBeenCalledOnce();
      await answer({ status: 'saved', version: '"2"' });
      expect(page.address()).toBe(destination);
      await page.browserBack();
      expect(page.address()).toBe(ariaAddress);
      expect(page.shownAddress()).toBe(ariaAddress);
    });

    it('asks when it cannot be sent, and « Rester » keeps the text, the focus on the title', async () => {
      const page = await open();
      page.saveContent.mockResolvedValue({ status: 'failed' });
      await page.type('a');
      const editor = page.editor();

      await depart(page);
      expect(page.isAsking()).toBe(true);
      expect(page.windows()).toBe(1);
      await page.click('Rester');

      expect(page.address()).toBe(ariaAddress);
      expect(page.editor()).toBe(editor);
      expect(page.text()).toBe('aElfe');
      expect(page.windows()).toBe(0);
      expect(page.focused()).toBe(page.heading());
      await page.browserBack();
      await page.click('Partir et perdre la saisie');
      expect(page.address()).toBe(folderAddress);
      expect(page.shownAddress()).toBe(folderAddress);
    });

    it('asks when it cannot be sent, and « Partir » goes where it was asked', async () => {
      const page = await open();
      page.saveContent.mockResolvedValue({ status: 'failed' });
      await page.type('a');

      await depart(page);
      await page.click('Partir et perdre la saisie');

      expect(page.address()).toBe(destination);
      expect(page.windows()).toBe(0);
    });
  });

  describe('when a creation is asked for', () => {
    async function writeAndSearch() {
      const page = await open();
      await searchForNothing(page);
      await page.type('a');

      return page;
    }

    async function askUnsaved() {
      const page = await writeAndSearch();
      page.saveContent.mockResolvedValue({ status: 'failed' });
      await askToCreate(page);

      return page;
    }

    it('saves the text first, then opens the window of the new document, which leads to it', async () => {
      const page = await writeAndSearch();
      const answer = page.heldAnswer();
      const showModal = vi.spyOn(HTMLDialogElement.prototype, 'showModal');

      await askToCreate(page);

      expect(page.saveContent).toHaveBeenCalledExactlyOnceWith('brumes', 'aria', textOf('aElfe'), '"1"', expect.any(AbortSignal));
      expect(page.windows()).toBe(0);
      await answer({ status: 'saved', version: '"2"' });
      expect(page.isCreating()).toBe(true);
      expect(showModal).toHaveBeenCalledOnce();
      expect(page.createDocument).not.toHaveBeenCalled();
      await page.click('Créer');
      expect(page.address()).toBe(drakonAddress);
      expect(page.windows()).toBe(0);
      expect(page.searchTitles).toHaveBeenCalledOnce();
      showModal.mockRestore();
      await page.browserBack();
      expect(page.address()).toBe(ariaAddress);
    });

    it('asks before anything is created once a send has waited 30 seconds', async () => {
      const page = await writeAndSearch();
      page.heldAnswer();

      await askToCreate(page);
      await page.pass(29_000);
      expect(page.windows()).toBe(0);
      await page.pass(1_000);

      expect(page.isAsking()).toBe(true);
      expect(page.isCreating()).toBe(false);
      expect(page.createDocument).not.toHaveBeenCalled();
    });

    it('asks before anything is created, and « Rester » creates nothing', async () => {
      const page = await askUnsaved();
      const editor = page.editor();
      expect(page.isAsking()).toBe(true);
      expect(page.isCreating()).toBe(false);

      await page.click('Rester');

      expect(page.windows()).toBe(0);
      expect(page.createDocument).not.toHaveBeenCalled();
      expect(page.address()).toBe(ariaAddress);
      expect(page.editor()).toBe(editor);
      expect(page.text()).toBe('aElfe');
      expect(page.focused()).toBe(page.button('Créer « drakon »'));
    });

    it.each([
      ['cancelled', () => Promise.resolve()],
      [
        'refused',
        async (page: Screen) => {
          page.createDocument.mockResolvedValueOnce({ status: 'failed' });
          await page.click('Créer');
        },
      ],
    ])('gives nothing up on « Partir » when the creation is %s: the text is written on and saved', async (_end, end) => {
      const page = await askUnsaved();
      expect(page.isAsking()).toBe(true);
      await page.click('Partir et perdre la saisie');
      expect(page.isCreating()).toBe(true);

      await end(page);
      await page.click('Annuler');
      page.saveContent.mockResolvedValue({ status: 'saved', version: '"2"' });
      await page.type('b');
      await page.pass(2000);

      expect(page.saveContent).toHaveBeenLastCalledWith('brumes', 'aria', textOf('abElfe'), '"2"', expect.any(AbortSignal));
      expect(page.state()).toBe('Enregistré');
    });

    it('asks again at a later departure after a creation given up', async () => {
      const page = await askUnsaved();
      expect(page.isAsking()).toBe(true);
      await page.click('Partir et perdre la saisie');
      await page.click('Annuler');

      await page.click('Retour au dossier');

      expect(page.isAsking()).toBe(true);
      expect(page.address()).toBe(ariaAddress);
    });

    it('goes to the document created without asking again, and only then cuts the send on its way', async () => {
      const page = await writeAndSearch();
      page.heldAnswer();
      await askToCreate(page);
      await page.pass(30_000);
      await page.click('Partir et perdre la saisie');
      const [, , , , signal] = page.saveContent.mock.calls[0];
      expect(signal.aborted).toBe(false);

      await page.click('Créer');

      expect(page.address()).toBe(drakonAddress);
      expect(page.windows()).toBe(0);
      expect(signal.aborted).toBe(true);
      expect(page.saveContent).toHaveBeenCalledOnce();
    });

    it('opens no window, not even for an instant, when the send finds the session ended', async () => {
      const page = await writeAndSearch();
      const showModal = vi.spyOn(HTMLDialogElement.prototype, 'showModal');
      page.saveContent.mockImplementationOnce(() => {
        page.endSession();
        return Promise.resolve({ status: 'failed' });
      });

      await askToCreate(page);

      expect(showModal).not.toHaveBeenCalled();
      expect(page.address()).toBe('/');
      expect(page.createDocument).not.toHaveBeenCalled();
      showModal.mockRestore();
    });

    it('leaves, nothing created, when the session ends while the window asks', async () => {
      const page = await askUnsaved();
      expect(page.isAsking()).toBe(true);

      await page.signOutElsewhere();

      expect(page.address()).toBe('/');
      expect(page.windows()).toBe(0);
      expect(page.createDocument).not.toHaveBeenCalled();
    });

    it('asks once when asked twice during the wait, and opens one window', async () => {
      const page = await writeAndSearch();
      const answer = page.heldAnswer();
      await askToCreate(page);
      await askToCreate(page);

      await answer({ status: 'failed' });
      expect(page.isAsking()).toBe(true);
      expect(page.windows()).toBe(1);
      await page.click('Partir et perdre la saisie');

      expect(page.windows()).toBe(1);
      expect(page.isCreating()).toBe(true);
    });

    describe.each([
      [
        'asked for during the wait',
        async (page: Screen) => {
          await askToCreate(page);
          await page.go(bromAddress);
        },
      ],
      [
        'already waiting',
        async (page: Screen) => {
          await page.go(bromAddress);
          await askToCreate(page);
        },
      ],
    ])('with another document %s', (_order, ask) => {
      it('goes there once the text is saved, without the window of a new document', async () => {
        const page = await writeAndSearch();
        const answer = page.heldAnswer();
        await ask(page);
        expect(page.windows()).toBe(0);

        await answer({ status: 'saved', version: '"2"' });

        expect(page.address()).toBe(bromAddress);
        expect(page.windows()).toBe(0);
        expect(page.createDocument).not.toHaveBeenCalled();
      });

      it('asks once for that departure when the text cannot be sent', async () => {
        const page = await writeAndSearch();
        const answer = page.heldAnswer();
        await ask(page);

        await answer({ status: 'failed' });
        expect(page.windows()).toBe(1);
        await page.click('Partir et perdre la saisie');

        expect(page.address()).toBe(bromAddress);
        expect(page.windows()).toBe(0);
        expect(page.createDocument).not.toHaveBeenCalled();
      });
    });

    it('gives the window to a departure asked while it asks', async () => {
      const page = await askUnsaved();

      await page.browserBack();
      expect(page.windows()).toBe(1);
      await page.click('Partir et perdre la saisie');

      expect(page.address()).toBe(folderAddress);
      expect(page.windows()).toBe(0);
      expect(page.createDocument).not.toHaveBeenCalled();
    });

    it('goes to the document created, without a window left, when it answers as another departure asks', async () => {
      const page = await askUnsaved();
      let answer: (outcome: CreateDocumentOutcome) => void = () => undefined;
      page.createDocument.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
      await page.click('Partir et perdre la saisie');
      await page.click('Créer');
      await page.browserBack();
      expect(page.isAsking()).toBe(true);

      answer({ status: 'created', documentId: 'drakon' });
      await page.pass(0);

      expect(page.address()).toBe(drakonAddress);
      expect(page.windows()).toBe(0);
      await page.type('c');
      await page.pass(2000);
      expect(page.saveContent).toHaveBeenLastCalledWith('brumes', 'drakon', textOf('cFeu'), '"1"', expect.any(AbortSignal));
    });

    it('opens the window of the new document by itself once all is saved while it asks', async () => {
      const page = await writeAndSearch();
      const answer = page.heldAnswer();
      await askToCreate(page);
      await page.type('b');
      await answer({ status: 'failed' });
      expect(page.isAsking()).toBe(true);

      await page.pass(2000);

      expect(page.isAsking()).toBe(false);
      expect(page.isCreating()).toBe(true);
      expect(page.saveContent).toHaveBeenLastCalledWith('brumes', 'aria', textOf('abElfe'), '"2"', expect.any(AbortSignal));
    });
  });

  it('keeps the history right when Back is refused on a document reached from a result', async () => {
    const page = await open();
    await chooseAResult(page);
    await vi.waitFor(() => editorIn(page.screen));
    page.saveContent.mockResolvedValue({ status: 'failed' });
    await page.type('b');

    await page.browserBack();
    await page.click('Rester');
    expect(page.address()).toBe(bromAddress);
    expect(page.shownAddress()).toBe(bromAddress);

    await page.browserBack();
    await page.click('Partir et perdre la saisie');
    expect(page.address()).toBe(ariaAddress);
    await vi.waitFor(() => editorIn(page.screen));
    await page.browserBack();
    expect(page.address()).toBe(folderAddress);
  });
});
