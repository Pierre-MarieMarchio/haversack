import { Component, computed, inject, signal } from '@angular/core';
import { form, FormField, FormRoot, required, type FieldTree } from '@angular/forms/signals';
import { Router } from '@angular/router';
import { Button, Field, FieldControl, Message } from '@haversack/ui';
import type { SignInOutcome } from '../../core/session/session-port';
import { SessionStore } from '../../core/session/session.store';
import { Frame } from '../../shared/frame/frame';

type Failure = Exclude<SignInOutcome, 'signedIn'>;

const failureMessages: Record<Failure, string> = {
  refused: $localize`Adresse ou mot de passe incorrect.`,
  tooManyRequests: $localize`Trop d'essais. Réessayez plus tard.`,
  unavailable: $localize`Haversack ne répond pas pour l'instant. Réessayez dans un instant.`,
  twoFactorRequired: $localize`Ce compte demande une double authentification, que Haversack ne propose pas encore.`,
};

@Component({
  imports: [Button, Field, FieldControl, FormField, FormRoot, Frame, Message],
  selector: 'app-sign-in',
  styleUrl: './sign-in.css',
  templateUrl: './sign-in.html',
})
export class SignIn {
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);

  private readonly credentials = signal({ email: '', password: '' });
  protected readonly signInForm = form(
    this.credentials,
    (path) => {
      required(path.email, { message: $localize`Saisissez votre adresse.` });
      required(path.password, { message: $localize`Saisissez votre mot de passe.` });
    },
    {
      submission: {
        action: () => this.signIn(),
        onInvalid: (root) => {
          root().errorSummary()[0]?.fieldTree().focusBoundControl();
        },
      },
    },
  );

  private readonly failure = signal<Failure | null>(null);
  protected readonly failureMessage = computed(() => {
    const failure = this.failure();
    return failure === null ? null : failureMessages[failure];
  });

  protected errorOf(field: FieldTree<string>): string | undefined {
    return field().touched() ? field().errors()[0]?.message : undefined;
  }

  private async signIn(): Promise<void> {
    const { email, password } = this.credentials();
    await this.session.signIn(email, password);

    const outcome = this.session.signInOutcome();
    if (outcome === 'signedIn') {
      await this.router.navigateByUrl('/');
      return;
    }

    this.failure.set(outcome);
    this.signInForm.password().reset('');
  }
}
