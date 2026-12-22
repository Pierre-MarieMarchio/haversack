import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button } from '@haversack/ui';
import { SessionStore } from '../../core/session/stores/session.store';
import { Frame } from '../../shared/frame/frame';

@Component({
  imports: [Button, Frame, RouterLink],
  selector: 'app-profile',
  styleUrl: './profile.css',
  templateUrl: './profile.html',
})
export class Profile {
  private readonly session = inject(SessionStore);

  protected async signOut(): Promise<void> {
    await this.session.signOut();
  }
}
