import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { App } from './app';
import { SESSION_PORT, type RestoreOutcome, type SessionPort } from './core/session/ports/session.port';
import { SessionStore } from './core/session/stores/session.store';
import { LIBRARY_PORT, type LibraryPort } from './features/library/ports/library.port';
import { SEARCH_PORT, type SearchPort } from './features/search/ports/search.port';
import { SPACES_PORT, type SpacesPort } from './features/spaces/ports/spaces.port';
import { DocumentView } from './pages/document/document';
import { Home } from './pages/home/home';
import { NewSpace } from './pages/new-space/new-space';
import { SignIn } from './pages/sign-in/sign-in';
import { SpaceView } from './pages/space/space';
import { FolderView } from './pages/folder/folder';
import { Profile } from './pages/profile/profile';
import { Welcome } from './pages/welcome/welcome';

async function open(url: string, ...restores: RestoreOutcome[]) {
  const restore = vi.fn<SessionPort['restore']>();
  const signOut = vi.fn<SessionPort['signOut']>(() => Promise.resolve());
  for (const outcome of restores) {
    restore.mockResolvedValueOnce(outcome);
  }
  const signedOutElsewhere = new Set<() => void>();
  const port: SessionPort = {
    restore,
    signIn: () => Promise.resolve('signedIn'),
    signOut,
    onSignedOut: (listener) => {
      signedOutElsewhere.add(listener);
      return () => {
        signedOutElsewhere.delete(listener);
      };
    },
  };
  const spaces: Pick<SpacesPort, 'read' | 'list' | 'readLimit'> = {
    read: () => Promise.resolve({ status: 'notFound' }),
    list: () => Promise.resolve({ status: 'listed', spaces: [] }),
    readLimit: () => Promise.resolve({ status: 'unavailable' }),
  };
  const library: LibraryPort = {
    listFolders: () => Promise.resolve({ status: 'unavailable' }),
    listDocuments: () => Promise.resolve({ status: 'unavailable' }),
    createDocument: () => Promise.resolve({ status: 'failed' }),
    readDocument: () => Promise.resolve({ status: 'unavailable' }),
    saveContent: () => Promise.resolve({ status: 'failed' }),
    saveTitle: () => Promise.resolve({ status: 'failed' }),
  };
  const search: SearchPort = { searchTitles: () => Promise.resolve({ status: 'failed' }) };
  TestBed.configureTestingModule({
    providers: [
      { provide: SESSION_PORT, useValue: port },
      { provide: SPACES_PORT, useValue: spaces },
      { provide: LIBRARY_PORT, useValue: library },
      { provide: SEARCH_PORT, useValue: search },
      provideRouter(routes),
    ],
  });

  return {
    signOut,
    harness: await RouterTestingHarness.create(url),
    anotherTabSignsOut: () => {
      for (const listener of signedOutElsewhere) {
        listener();
      }
    },
  };
}

describe('the routes of the app', () => {
  it('open on the main page for a person who is signed in', async () => {
    const { harness } = await open('/', 'signedIn');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(Home);
  });

  it('open on the welcome page for a person who is not', async () => {
    const { harness } = await open('/', 'signedOut');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(Welcome);
  });

  it('open the sign-in page at /sign-in', async () => {
    const { harness } = await open('/sign-in', 'signedOut');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(SignIn);
  });

  it('open the main page once a retry finds the person signed in', async () => {
    const { harness } = await open('/', 'unavailable', 'signedIn');

    harness.routeNativeElement?.querySelector('button')?.click();
    await harness.fixture.whenStable();

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(Home);
  });

  it('open the sign-in page for a person who asks for the profile without being signed in', async () => {
    const { harness } = await open('/profile', 'signedOut');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(SignIn);
  });

  it('open the profile for a person who is signed in', async () => {
    const { harness } = await open('/profile', 'signedIn');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(Profile);
  });

  it('open the sign-in page for a person who asks for the creation form without being signed in', async () => {
    const { harness } = await open('/spaces/new', 'signedOut');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(SignIn);
  });

  it('open the creation form for a person who is signed in', async () => {
    const { harness } = await open('/spaces/new', 'signedIn');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(NewSpace);
  });

  it('open the sign-in page for a person who asks for a space without being signed in', async () => {
    const { harness } = await open('/spaces/a-space', 'signedOut');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(SignIn);
  });

  it('open the space named by the address for a person who is signed in', async () => {
    const { harness } = await open('/spaces/a-space', 'signedIn');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(SpaceView);
  });

  it('open a folder inside the view of its space', async () => {
    const { harness } = await open('/spaces/a-space/folders/a-folder', 'signedIn');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(SpaceView);
    expect(harness.fixture.debugElement.query(By.directive(FolderView))).not.toBeNull();
  });

  it('open the sign-in page for a person who asks for a folder without being signed in', async () => {
    const { harness } = await open('/spaces/a-space/folders/a-folder', 'signedOut');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(SignIn);
  });

  it('open the document named by the address for a person who is signed in', async () => {
    const { harness } = await open('/spaces/a-space/documents/a-document', 'signedIn');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(DocumentView);
  });

  it('open the sign-in page for a person who asks for a document without being signed in', async () => {
    const { harness } = await open('/spaces/a-space/documents/a-document', 'signedOut');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(SignIn);
  });

  it('lands on the welcome page when a person signs out from the profile', async () => {
    const { signOut } = await open('/sign-in', 'signedIn');
    const root = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/profile');
    await root.whenStable();
    const screen = root.nativeElement as HTMLElement;

    screen.querySelector<HTMLButtonElement>('main button')?.click();
    await root.whenStable();

    expect(signOut).toHaveBeenCalledOnce();
    expect(TestBed.inject(SessionStore).status()).toBe('signedOut');
    expect(TestBed.inject(Router).url).toBe('/');
    expect(screen.querySelector('a[href="/sign-in"]')?.textContent).toBe('Se connecter');
  });

  describe('when another tab signs out', () => {
    async function show(url: string, restore: RestoreOutcome) {
      const { anotherTabSignsOut } = await open('/sign-in', restore);
      const root = TestBed.createComponent(App);
      await TestBed.inject(Router).navigateByUrl(url);
      await root.whenStable();
      return { anotherTabSignsOut, root, screen: root.nativeElement as HTMLElement };
    }

    it.each(['/', '/profile'])('lands on the welcome page from %s, with nothing of the account on screen', async (url) => {
      const { anotherTabSignsOut, root, screen } = await show(url, 'signedIn');

      anotherTabSignsOut();
      await root.whenStable();

      expect(TestBed.inject(Router).url).toBe('/');
      expect(screen.querySelector('a[href="/sign-in"]')?.textContent).toBe('Se connecter');
      expect(screen.textContent).not.toContain('Profil');
    });

    it('leaves a person who was never signed in on the sign-in page they were sent to', async () => {
      const { screen } = await show('/profile', 'signedOut');

      expect(TestBed.inject(Router).url).toBe('/sign-in');
      expect(screen.querySelector('h1')?.textContent).toBe('Se connecter');
    });
  });
});
