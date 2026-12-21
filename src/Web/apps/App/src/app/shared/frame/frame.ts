import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SessionStore } from '../../core/session/session.store';

/** What every screen of the app sits in. */
@Component({
  imports: [RouterLink],
  selector: 'app-frame',
  styleUrl: './frame.css',
  templateUrl: './frame.html',
})
export class Frame {
  protected readonly session = inject(SessionStore);
}
