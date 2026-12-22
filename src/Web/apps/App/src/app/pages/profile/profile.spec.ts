import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SESSION_PORT, type SessionPort } from '../../core/session/ports/session.port';
import { SessionStore } from '../../core/session/stores/session.store';
import { Profile } from './profile';

function present<T>(value: T | null | undefined, what: string): T {
  if (value === null || value === undefined) {
    throw new Error(`No ${what}`);
  }
  return value;
}

async function open() {
  const signOut = vi.fn<SessionPort['signOut']>(() => Promise.resolve());
  const port: SessionPort = {
    restore: () => Promise.resolve('signedIn'),
    signIn: () => Promise.resolve('signedIn'),
    signOut,
    onSignedOut: () => () => undefined,
  };
  TestBed.configureTestingModule({
    providers: [{ provide: SESSION_PORT, useValue: port }, provideRouter([{ path: 'profile', component: Profile }])],
  });
  const store = TestBed.inject(SessionStore);
  await store.restore();

  const harness = await RouterTestingHarness.create('/profile');
  return { harness, page: present(harness.routeNativeElement, 'page'), signOut, store };
}

describe('Profile', () => {
  it('shows its title, a way back to the main page and a way to sign out, and nothing else', async () => {
    const { page } = await open();

    expect(page.querySelector('h1')?.textContent).toBe('Profil');
    const links = [...page.querySelectorAll('main a')];
    expect(links.map((link) => link.textContent)).toEqual(['‹ Mes espaces']);
    expect(links[0].getAttribute('href')).toBe('/');
    const buttons = page.querySelectorAll('button');
    expect(buttons).toHaveLength(1);
    expect(buttons[0].textContent).toBe('Se déconnecter');
  });

  it('empties the session through the store when the person signs out', async () => {
    const { harness, page, signOut, store } = await open();

    page.querySelector('button')?.click();
    await harness.fixture.whenStable();

    expect(signOut).toHaveBeenCalledOnce();
    expect(store.status()).toBe('signedOut');
  });
});
