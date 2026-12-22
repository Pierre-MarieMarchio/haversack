import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SESSION_PORT, type SessionPort } from '../../core/session/ports/session.port';
import { SessionStore } from '../../core/session/stores/session.store';
import { Home } from './home';

describe('Home', () => {
  it('shows its title to a screen reader, a way to the profile and « Nouvelle campagne », and nothing else', async () => {
    const port: SessionPort = {
      restore: () => Promise.resolve('signedIn'),
      signIn: () => Promise.resolve('signedIn'),
      signOut: () => Promise.resolve(),
      onSignedOut: () => () => undefined,
    };
    TestBed.configureTestingModule({ providers: [{ provide: SESSION_PORT, useValue: port }, provideRouter([])] });
    await TestBed.inject(SessionStore).restore();

    const fixture = TestBed.createComponent(Home);
    await fixture.whenStable();

    const page = fixture.nativeElement as HTMLElement;
    expect(page.querySelector('main h1')?.textContent).toBe('Haversack');
    expect(page.querySelector('main h1')?.classList.contains('hidden-from-sight')).toBe(true);
    expect([...(page.querySelector('main')?.children ?? [])].map((child) => child.textContent)).toEqual([
      'Haversack',
      'Nouvelle campagne',
    ]);
    expect([...page.querySelectorAll('a')].map((link) => link.getAttribute('href'))).toEqual(['/profile', '/spaces/new']);
  });
});
