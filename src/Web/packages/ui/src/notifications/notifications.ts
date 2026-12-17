import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Button } from '../button/button.ts';

export interface Notification {
  readonly id: string;
  readonly text: string;
}

/** Shows the result of actions above the page, without taking the focus. Whoever holds the list decides how long each stays. */
@Component({
  selector: 'ui-notifications',
  imports: [Button],
  templateUrl: './notifications.html',
  styleUrl: './notifications.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  // The region is in the page before its first message, or a screen reader would miss it.
  host: { role: 'status' },
})
export class Notifications {
  readonly notifications = input.required<readonly Notification[]>();
  readonly dismissLabel = input.required<string>();
  readonly dismissed = output<string>();
}
