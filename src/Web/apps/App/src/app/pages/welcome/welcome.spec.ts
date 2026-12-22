import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SESSION_PORT, type RestoreOutcome, type SessionPort } from '../../core/session/ports/session.port';
import { SessionStore } from '../../core/session/stores/session.store';
import { Welcome } from './welcome';

const unavailableText = "Haversack ne répond pas pour l'instant. Réessayez dans un instant.";

function portRestoring(restore: () => Promise<RestoreOutcome>): SessionPort {
  return {
    restore,
    signIn: () => Promise.resolve('signedIn'),
    signOut: () => Promise.resolve(),
    onSignedOut: () => () => undefined,
  };
}

async function open(restore: () => Promise<RestoreOutcome>) {
  TestBed.configureTestingModule({
    providers: [{ provide: SESSION_PORT, useValue: portRestoring(restore) }, provideRouter([])],
  });
  await TestBed.inject(SessionStore).restore();

  const fixture = TestBed.createComponent(Welcome);
  await fixture.whenStable();
  return { fixture, page: fixture.nativeElement as HTMLElement };
}

describe('Welcome', () => {
  it('offers its title and a way to sign in, and nothing else', async () => {
    const { page } = await open(() => Promise.resolve('signedOut'));

    expect(page.querySelector('h1')?.textContent).toBe('Haversack');
    const links = page.querySelectorAll('a');
    expect(links).toHaveLength(1);
    expect(links[0].textContent).toBe('Se connecter');
    expect(links[0].getAttribute('href')).toBe('/sign-in');
    expect(page.querySelectorAll('button')).toHaveLength(0);
    expect(page.querySelector('[role="alert"]')).toBeNull();
  });

  describe('when Haversack does not answer', () => {
    it('says so, offers to retry, and still offers to sign in', async () => {
      const { page } = await open(() => Promise.resolve('unavailable'));

      expect(page.querySelector('[role="alert"]')?.textContent).toContain(unavailableText);
      expect(page.querySelector('button')?.textContent).toBe('Réessayer');
      expect(page.querySelector('a')?.textContent).toBe('Se connecter');
    });

    it('restores the session again when the person retries', async () => {
      const restore = vi.fn<SessionPort['restore']>(() => Promise.resolve('unavailable'));
      const { fixture, page } = await open(restore);

      page.querySelector('button')?.click();
      await fixture.whenStable();

      expect(restore).toHaveBeenCalledTimes(2);
    });
  });
});
