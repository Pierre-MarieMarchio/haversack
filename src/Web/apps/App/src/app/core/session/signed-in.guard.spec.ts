import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SESSION_PORT, type RestoreOutcome, type SessionPort } from './session-port';
import { signedInGuard, signedInMatch } from './signed-in.guard';

@Component({ template: '' })
class Main {}

@Component({ template: '' })
class Welcome {}

@Component({ template: '' })
class Profile {}

@Component({ template: '' })
class SignIn {}

function portRestoring(outcome: RestoreOutcome): SessionPort {
  return {
    restore: () => Promise.resolve(outcome),
    signIn: () => Promise.resolve('signedIn'),
    signOut: () => Promise.resolve(),
    onSignedOutElsewhere: () => () => undefined,
  };
}

async function open(url: string, outcome: RestoreOutcome): Promise<RouterTestingHarness> {
  TestBed.configureTestingModule({
    providers: [
      { provide: SESSION_PORT, useValue: portRestoring(outcome) },
      provideRouter([
        { path: '', pathMatch: 'full', canMatch: [signedInMatch], component: Main },
        { path: '', pathMatch: 'full', component: Welcome },
        { path: 'profile', canActivate: [signedInGuard], component: Profile },
        { path: 'sign-in', component: SignIn },
      ]),
    ],
  });

  const harness = await RouterTestingHarness.create();
  await harness.navigateByUrl(url);
  return harness;
}

describe('signedInGuard', () => {
  it('lets a signed-in person into the profile', async () => {
    const harness = await open('/profile', 'signedIn');

    expect(TestBed.inject(Router).url).toBe('/profile');
    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(Profile);
  });

  it('asks a signed-out person to sign in', async () => {
    const harness = await open('/profile', 'signedOut');

    expect(TestBed.inject(Router).url).toBe('/sign-in');
    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(SignIn);
  });

  it('sends the person to the welcome page, which says the server does not answer, when it is unavailable', async () => {
    const harness = await open('/profile', 'unavailable');

    expect(TestBed.inject(Router).url).toBe('/');
    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(Welcome);
  });
});

describe('signedInMatch', () => {
  it('shows the main page at the root to a signed-in person', async () => {
    const harness = await open('/', 'signedIn');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(Main);
  });

  it.each<RestoreOutcome>(['signedOut', 'unavailable'])('shows the welcome page at the root when the status is %s', async (outcome) => {
    const harness = await open('/', outcome);

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(Welcome);
  });
});
