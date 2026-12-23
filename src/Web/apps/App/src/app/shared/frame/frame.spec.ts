import { Component, type Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SESSION_PORT, type RestoreOutcome, type SessionPort } from '../../core/session/ports/session.port';
import { SessionStore } from '../../core/session/stores/session.store';
import { Frame } from './frame';

@Component({ imports: [Frame], template: '<app-frame><p>Inside</p></app-frame>' })
class Host {}

@Component({ imports: [Frame], template: '<app-frame isWide />' })
class WideHost {}

async function show(outcome: RestoreOutcome, host: Type<unknown> = Host) {
  const port: SessionPort = {
    restore: () => Promise.resolve(outcome),
    signIn: () => Promise.resolve('signedIn'),
    signOut: () => Promise.resolve(),
    onSignedOut: () => () => undefined,
  };
  TestBed.configureTestingModule({ providers: [{ provide: SESSION_PORT, useValue: port }, provideRouter([])] });
  await TestBed.inject(SessionStore).restore();

  const fixture = TestBed.createComponent(host);
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

describe('Frame', () => {
  it('holds the content of a screen in its main landmark', async () => {
    const page = await show('signedOut');

    expect(page.querySelector('main')?.textContent).toBe('Inside');
  });

  it.each([
    ['for a screen that asks', WideHost, true],
    ['for no other', Host, false],
  ])('is wide %s', async (_, host, isWide) => {
    const page = await show('signedIn', host);

    expect(page.querySelector('app-frame')?.classList.contains('wide')).toBe(isWide);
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
