import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SESSION_PORT, type RestoreOutcome, type SessionPort } from '../../core/session/ports/session.port';
import { SessionStore } from '../../core/session/stores/session.store';
import { Frame } from './frame';

@Component({ imports: [Frame], template: '<app-frame [isWide]="isWide()"><p>Inside</p></app-frame>' })
class Host {
  readonly isWide = signal(false);
}

async function render(outcome: RestoreOutcome) {
  const port: SessionPort = {
    restore: () => Promise.resolve(outcome),
    signIn: () => Promise.resolve('signedIn'),
    signOut: () => Promise.resolve(),
    onSignedOut: () => () => undefined,
  };
  TestBed.configureTestingModule({ providers: [{ provide: SESSION_PORT, useValue: port }, provideRouter([])] });
  await TestBed.inject(SessionStore).restore();

  const fixture = TestBed.createComponent(Host);
  await fixture.whenStable();
  return fixture;
}

async function show(outcome: RestoreOutcome) {
  return (await render(outcome)).nativeElement as HTMLElement;
}

describe('Frame', () => {
  it('holds the content of a screen in its main landmark', async () => {
    const page = await show('signedOut');

    expect(page.querySelector('main')?.textContent).toBe('Inside');
  });

  it('widens what it frames while asked to, and only then', async () => {
    const fixture = await render('signedIn');
    const frame = (fixture.nativeElement as HTMLElement).querySelector('app-frame');
    expect(frame?.classList.contains('wide')).toBe(false);

    fixture.componentInstance.isWide.set(true);
    await fixture.whenStable();
    expect(frame?.classList.contains('wide')).toBe(true);

    fixture.componentInstance.isWide.set(false);
    await fixture.whenStable();
    expect(frame?.classList.contains('wide')).toBe(false);
  });

  it('links a signed-in person to the profile, outside the content', async () => {
    const page = await show('signedIn');

    const links = page.querySelectorAll('a');
    expect(links).toHaveLength(1);
    expect(links[0].textContent).toBe('Profil');
    expect(links[0].getAttribute('href')).toBe('/profile');
    expect(page.querySelector('main')?.contains(links[0])).toBe(false);
  });

  it.each<RestoreOutcome>(['signedOut', 'unavailable'])('offers no link to the profile when the status is %s', async (outcome) => {
    const page = await show(outcome);

    expect(page.querySelectorAll('a')).toHaveLength(0);
  });
});
