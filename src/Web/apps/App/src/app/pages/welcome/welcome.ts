import { Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Button, Message } from '@haversack/ui';
import { SessionStore } from '../../core/session/stores/session.store';
import { Frame } from '../../shared/frame/frame';
import { unavailableMessage } from '../../shared/texts/unavailable-message';

@Component({
  imports: [Button, Frame, Message, RouterLink],
  selector: 'app-welcome',
  styleUrl: './welcome.css',
  templateUrl: './welcome.html',
})
export class Welcome {
  protected readonly session = inject(SessionStore);
  protected readonly unavailableMessage = unavailableMessage;
  private readonly router = inject(Router);

  protected async retry(): Promise<void> {
    await this.session.retry();

    if (this.session.status() === 'signedIn') {
      await this.router.navigateByUrl('/', { onSameUrlNavigation: 'reload' });
    }
  }
}
