import { booleanAttribute, Component, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SessionStore } from '../../core/session/stores/session.store';

@Component({
  imports: [RouterLink],
  selector: 'app-frame',
  styleUrl: './frame.css',
  templateUrl: './frame.html',
  host: { '[class.wide]': 'isWide()' },
})
export class Frame {
  readonly isWide = input(false, { transform: booleanAttribute });
  protected readonly session = inject(SessionStore);
}
