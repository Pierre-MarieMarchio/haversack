import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { SESSION_PORT, type RestoreOutcome, type SessionPort } from './core/session/session-port';
import { Home } from './pages/home/home';
import { SignIn } from './pages/sign-in/sign-in';
import { Welcome } from './pages/welcome/welcome';

function open(url: string, ...restores: RestoreOutcome[]) {
  const restore = vi.fn<SessionPort['restore']>();
  for (const outcome of restores) {
    restore.mockResolvedValueOnce(outcome);
  }
  const port: SessionPort = {
    restore,
    signIn: () => Promise.resolve('signedIn'),
    signOut: () => Promise.resolve(),
    onSignedOutElsewhere: () => () => undefined,
  };
  TestBed.configureTestingModule({ providers: [{ provide: SESSION_PORT, useValue: port }, provideRouter(routes)] });

  return RouterTestingHarness.create(url);
}

describe('the routes of the app', () => {
  it('open on the main page for a person who is signed in', async () => {
    const harness = await open('/', 'signedIn');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(Home);
  });

  it('open on the welcome page for a person who is not', async () => {
    const harness = await open('/', 'signedOut');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(Welcome);
  });

  it('open the sign-in page at /sign-in', async () => {
    const harness = await open('/sign-in', 'signedOut');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(SignIn);
  });

  it('open the main page once a retry finds the person signed in', async () => {
    const harness = await open('/', 'unavailable', 'signedIn');

    harness.routeNativeElement?.querySelector('button')?.click();
    await harness.fixture.whenStable();

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(Home);
  });
});
