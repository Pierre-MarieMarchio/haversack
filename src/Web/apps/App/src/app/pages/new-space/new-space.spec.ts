import { Location } from '@angular/common';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SESSION_PORT, type SessionPort } from '../../core/session/ports/session.port';
import { SessionStore } from '../../core/session/stores/session.store';
import { SPACES_PORT, type CreateSpaceOutcome, type SpacesPort } from '../../features/spaces/ports/spaces.port';
import { NewSpace } from './new-space';

@Component({ template: '' })
class Main {}

@Component({ template: '' })
class Opened {}

const created: CreateSpaceOutcome = { status: 'created', spaceId: 'a-space' };
const failure = "La création n'a pas abouti. Vos informations sont conservées — vous pouvez réessayer.";

function present<T>(value: T | null | undefined, what: string): T {
  if (value === null || value === undefined) {
    throw new Error(`No ${what}`);
  }
  return value;
}

function screenOf(harness: RouterTestingHarness) {
  const page = present(harness.routeNativeElement, 'page');
  const name = present(page.querySelector('input'), 'name input');
  const submit = async () => {
    page.querySelector<HTMLButtonElement>('button[type="submit"]')?.click();
    await harness.fixture.whenStable();
  };

  return {
    page,
    name,
    message: () => page.querySelector('[role="alert"]')?.textContent.trim(),
    submit,
    send: async (text: string) => {
      name.value = text;
      name.dispatchEvent(new Event('input'));
      await submit();
    },
  };
}

async function open(...outcomes: CreateSpaceOutcome[]) {
  const create = vi.fn<SpacesPort['create']>();
  for (const outcome of outcomes) {
    create.mockResolvedValueOnce(outcome);
  }
  const session: SessionPort = {
    restore: () => Promise.resolve('signedIn'),
    signIn: () => Promise.resolve('signedIn'),
    signOut: () => Promise.resolve(),
    onSignedOut: () => () => undefined,
  };
  const spaces: Pick<SpacesPort, 'create'> = { create };
  TestBed.configureTestingModule({
    providers: [
      { provide: SESSION_PORT, useValue: session },
      { provide: SPACES_PORT, useValue: spaces },
      provideRouter([
        { path: '', pathMatch: 'full', component: Main },
        { path: 'spaces/new', component: NewSpace },
        { path: 'spaces/:spaceId', component: Opened },
      ]),
    ],
  });
  await TestBed.inject(SessionStore).restore();

  const harness = await RouterTestingHarness.create('/');
  await harness.navigateByUrl('/spaces/new');

  return {
    create,
    harness,
    ...screenOf(harness),
    url: () => TestBed.inject(Router).url,
  };
}

describe('NewSpace', () => {
  it('shows its title, what a space is for, and no message', async () => {
    const { page, message } = await open();

    expect(page.querySelector('main h1')?.textContent).toBe('Créer une campagne');
    expect(page.querySelector('main p:not(.error)')?.textContent).toBe(
      'Un espace partagé pour préparer et mener votre table.',
    );
    expect(message()).toBeUndefined();
  });

  it('offers the profile and a way back to the dashboard', async () => {
    const { page } = await open();

    const links = [...page.querySelectorAll('a')].map((link) => [link.textContent, link.getAttribute('href')]);
    expect(links).toEqual([
      ['Profil', '/profile'],
      ['Retour au tableau de bord', '/'],
    ]);
  });

  it('says that the creation failed, keeps the input, and creates on the next try', async () => {
    const { create, name, message, send, submit, url } = await open({ status: 'unavailable' }, created);

    await send('Les Brumes');

    expect(message()).toBe(failure);
    expect(name.value).toBe('Les Brumes');
    expect(url()).toBe('/spaces/new');

    await submit();

    expect(create).toHaveBeenCalledTimes(2);
    expect(create.mock.calls[1]).toEqual(create.mock.calls[0]);
    expect(url()).toBe('/spaces/a-space');
  });

  it('has forgotten the failure and its key once left and opened again', async () => {
    const { create, harness, send } = await open({ status: 'unavailable' }, created);
    await send('Les Brumes');

    await harness.navigateByUrl('/');
    await harness.navigateByUrl('/spaces/new');
    const reopened = screenOf(harness);

    expect(reopened.message()).toBeUndefined();

    await reopened.send('Les Brumes');

    const [[firstDraft, firstKey], [secondDraft, secondKey]] = create.mock.calls;
    expect(secondDraft).toEqual(firstDraft);
    expect(secondKey).not.toBe(firstKey);
  });

  it('does not open the space when the screen was left before the answer', async () => {
    const { create, harness, send, url } = await open();
    let answer: (outcome: CreateSpaceOutcome) => void = () => undefined;
    create.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    await send('Les Brumes');

    await harness.navigateByUrl('/');
    answer(created);
    await new Promise((resolve) => setTimeout(resolve));
    await harness.fixture.whenStable();

    expect(url()).toBe('/');
  });

  it('opens the space once created, in place of the form in the history', async () => {
    const { send, url } = await open(created);
    TestBed.inject(Router).setUpLocationChangeListener();

    await send('Les Brumes');

    expect(url()).toBe('/spaces/a-space');

    TestBed.inject(Location).back();

    await vi.waitFor(() => {
      expect(url()).toBe('/');
    });
  });
});
