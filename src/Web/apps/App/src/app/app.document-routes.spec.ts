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
import { LIBRARY_PORT, type LibraryPort, type SaveContentOutcome } from './features/library/ports/library.port';
import { SPACES_PORT, type SpacesPort } from './features/spaces/ports/spaces.port';

const folderAddress = '/spaces/brumes/folders/notes';
const ariaAddress = '/spaces/brumes/documents/aria';
const bromAddress = '/spaces/brumes/documents/brom';
const spaceAddress = '/spaces/brumes';

const texts: Readonly<Record<string, string>> = { aria: 'Elfe', brom: 'Nain' };
const textOf = (value: string) => textContent([{ type: 'paragraph', content: [{ type: 'text', text: value }] }]);

function reading(documentId: string, content = textOf(texts[documentId]), version = '"1"', title = documentId) {
  return {
    status: 'found' as const,
    document: { id: documentId, folderId: 'notes', title, content },
    version,
  };
}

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
  const library: LibraryPort = {
    listFolders: () =>
      Promise.resolve({ status: 'found', folders: [{ id: 'notes', name: 'Notes', isUnsorted: false, documentCount: 1 }] }),
    listDocuments,
    createDocument: () => Promise.resolve({ status: 'failed' }),
    readDocument,
    saveContent,
  };
  TestBed.configureTestingModule({
    deferBlockBehavior: DeferBlockBehavior.Playthrough,
    // The app's own providers, for the router as it is set up, with the server faked.
    providers: [
      appConfig.providers,
      { provide: SESSION_PORT, useValue: session },
      { provide: SPACES_PORT, useValue: spaces },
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
  const click = async (name: string) => {
    found(
      [...screen.querySelectorAll<HTMLElement>('a, button')].find((candidate) => candidate.textContent.trim() === name),
      `« ${name} »`,
    ).click();
    await pass();
  };
  const dialog = () => found(screen.querySelector<HTMLDialogElement>('app-leave-dialog dialog'), 'window');

  return {
    screen,
    saveContent,
    readDocument,
    listDocuments,
    pass,
    click,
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
    signOutElsewhere: async () => {
      for (const listener of signedOutElsewhere) {
        listener();
      }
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

      expect(page.saveContent).toHaveBeenCalledExactlyOnceWith('brumes', 'aria', textOf('aElfe'), '"1"');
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

      expect(page.saveContent).toHaveBeenCalledExactlyOnceWith('brumes', 'aria', textOf('aElfe'), '"1"');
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
      expect(page.question()).toBe("Votre texte n'est pas enregistré.");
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
    expect(page.saveContent).toHaveBeenLastCalledWith('brumes', 'aria', textOf('abElfe'), '"2"');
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

  describe('with a server that leaves a send unanswered', () => {
    const documentPath = '/api/v1/spaces/brumes/documents/aria';
    const contentPath = `${documentPath}/content`;
    const never = () => new Promise<Response>(() => undefined);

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

    async function leaveAfterTyping(server: FakeApi) {
      const page = await open(server);
      fakeTheTimeLimit();
      await page.type('a');
      await page.click('Retour au dossier');

      return {
        ...page,
        state: () => page.screen.querySelector('.writing-state [role="status"]')?.textContent.trim(),
      };
    }

    it('asks after 30 seconds, then finds that the send sent again had been kept', async () => {
      const kept = { version: '"1"', value: 'Elfe' };
      const server = serverOf(kept);
      server.answer(contentPath, () => {
        Object.assign(kept, { version: '"2"', value: 'aElfe' });
        server.answer(contentPath, () => new Response(null, { status: 412 }));
        return never();
      });
      const page = await leaveAfterTyping(server);

      await page.pass(29_000);
      expect(page.isAsking()).toBe(false);
      await page.pass(1_000);
      expect(page.isAsking()).toBe(true);
      expect(page.state()).toBe('Non enregistré');
      await page.click('Rester');
      await page.click('Réessayer');

      expect(page.state()).toBe('Enregistré');
      expect(page.screen.querySelector('ui-message')).toBeNull();
      expect(server.to(contentPath).map((request) => request.headers.get('If-Match'))).toEqual(['"1"', '"1"']);
    });

    it('asks after 30 seconds of a token renewal that does not answer, and sends nothing late once it does', async () => {
      let renew: (answer: Response) => void = () => undefined;
      const server = serverOf()
        .answer(contentPath, () => new Response(null, { status: 401 }))
        .answer('/api/v1/auth/refresh', () => new Promise<Response>((resolve) => (renew = resolve)));
      const page = await leaveAfterTyping(server);

      await page.pass(29_000);
      expect(page.isAsking()).toBe(false);
      await page.pass(1_000);
      expect(page.isAsking()).toBe(true);
      await page.click('Rester');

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
