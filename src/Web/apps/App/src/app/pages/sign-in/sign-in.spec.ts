import { ApplicationRef, Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SESSION_PORT, type SessionPort, type SignInOutcome } from '../../core/session/session-port';
import { SignIn } from './sign-in';

@Component({ template: '' })
class Main {}

function present<T>(value: T | null | undefined, what: string): T {
  if (value === null || value === undefined) {
    throw new Error(`No ${what}`);
  }
  return value;
}

async function open(outcome: SignInOutcome) {
  const signIn = vi.fn<SessionPort['signIn']>(() => Promise.resolve(outcome));
  const port: SessionPort = {
    restore: () => Promise.resolve('signedOut'),
    signIn,
    signOut: () => Promise.resolve(),
    onSignedOutElsewhere: () => () => undefined,
  };
  TestBed.configureTestingModule({
    providers: [
      { provide: SESSION_PORT, useValue: port },
      provideRouter([
        { path: '', pathMatch: 'full', component: Main },
        { path: 'sign-in', component: SignIn },
      ]),
    ],
  });

  const harness = await RouterTestingHarness.create('/sign-in');
  const page = present(harness.routeNativeElement, 'page');

  const input = (label: string) => {
    const field = present(
      [...page.querySelectorAll('ui-field')].find((candidate) => candidate.querySelector('label')?.textContent === label),
      `field labelled ${label}`,
    );
    return {
      element: present(field.querySelector('input'), 'input'),
      error: () => field.querySelector('.error')?.textContent,
    };
  };

  return {
    signIn,
    page,
    address: input('Adresse de messagerie'),
    password: input('Mot de passe'),
    message: () => page.querySelector('[role="alert"]')?.textContent.trim(),
    type: (field: { element: HTMLInputElement }, text: string) => {
      field.element.value = text;
      field.element.dispatchEvent(new Event('input'));
    },
    submit: async () => {
      page.querySelector<HTMLButtonElement>('button[type="submit"]')?.click();
      await harness.fixture.whenStable();
    },
    url: () => TestBed.inject(Router).url,
  };
}

async function openAndFill(outcome: SignInOutcome) {
  const screen = await open(outcome);
  screen.type(screen.address, 'ada@example.org');
  screen.type(screen.password, 'secret');
  return screen;
}

describe('SignIn', () => {
  it('asks for an address and a password, and offers nothing else', async () => {
    const { page, address, password } = await open('signedIn');

    expect(page.querySelector('h1')?.textContent).toBe('Se connecter');
    expect(page.textContent).toContain('Retrouvez vos espaces');
    expect(address.element.type).toBe('email');
    expect(password.element.type).toBe('password');
    expect(address.element.getAttribute('autocomplete')).toBe('username');
    expect(password.element.getAttribute('autocomplete')).toBe('current-password');
    expect(page.querySelector('button[type="submit"]')?.textContent).toBe('Se connecter');
    expect(page.querySelectorAll('a')).toHaveLength(0);
    expect(page.querySelectorAll('button')).toHaveLength(1);
  });

  it('says nothing before the first attempt', async () => {
    const { message } = await open('refused');

    expect(message()).toBeUndefined();
  });

  describe('an outcome', () => {
    it.each<[SignInOutcome, string]>([
      ['refused', 'Adresse ou mot de passe incorrect.'],
      ['tooManyRequests', "Trop d'essais. Réessayez plus tard."],
      ['unavailable', "Haversack ne répond pas pour l'instant. Réessayez dans un instant."],
      [
        'twoFactorRequired',
        'Ce compte demande une double authentification, que Haversack ne propose pas encore.',
      ],
    ])('%s has its own message', async (outcome, text) => {
      const { submit, message } = await openAndFill(outcome);

      await submit();

      expect(message()).toBe(text);
    });
  });

  describe('a refusal', () => {
    it('empties the password and keeps the address', async () => {
      const { address, password, submit } = await openAndFill('refused');

      await submit();

      expect(password.element.value).toBe('');
      expect(address.element.value).toBe('ada@example.org');
    });

    it('does not ask for the emptied password again', async () => {
      const { password, submit } = await openAndFill('refused');

      await submit();

      expect(password.error()).toBe('');
    });
  });

  it.each<SignInOutcome>(['tooManyRequests', 'unavailable', 'twoFactorRequired'])(
    'empties the password and keeps the address after %s',
    async (outcome) => {
      const { address, password, submit } = await openAndFill(outcome);

      await submit();

      expect(address.element.value).toBe('ada@example.org');
      expect(password.element.value).toBe('');
    },
  );

  it('sends the address and the password', async () => {
    const { signIn, submit } = await openAndFill('refused');

    await submit();

    expect(signIn).toHaveBeenCalledExactlyOnceWith('ada@example.org', 'secret');
  });

  describe('an empty field', () => {
    it('is asked for only once its field is left', async () => {
      const { address } = await open('signedIn');
      expect(address.error()).toBe('');

      address.element.dispatchEvent(new Event('blur'));
      await TestBed.inject(ApplicationRef).whenStable();

      expect(address.error()).toBe('Saisissez votre adresse.');
    });

    it('is not sent, and is asked for under each field, focus on the first', async () => {
      const { signIn, address, password, submit } = await open('signedIn');

      await submit();

      expect(signIn).not.toHaveBeenCalled();
      expect(address.error()).toBe('Saisissez votre adresse.');
      expect(password.error()).toBe('Saisissez votre mot de passe.');
      expect(document.activeElement).toBe(address.element);
    });

    it('puts the focus on the password when only it is empty', async () => {
      const { signIn, address, password, type, submit } = await open('signedIn');
      type(address, 'ada@example.org');

      await submit();

      expect(signIn).not.toHaveBeenCalled();
      expect(address.error()).toBe('');
      expect(password.error()).toBe('Saisissez votre mot de passe.');
      expect(document.activeElement).toBe(password.element);
    });
  });

  it('goes to the main page once signed in', async () => {
    const { submit, url } = await openAndFill('signedIn');

    await submit();

    expect(url()).toBe('/');
  });
});
