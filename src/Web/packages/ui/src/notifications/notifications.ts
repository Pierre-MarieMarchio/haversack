import { Component, ElementRef, inject, input, output, viewChildren } from '@angular/core';
import { Button } from '../button/button.ts';

export interface NotificationItem {
  readonly id: string;
  readonly text: string;
}

/**
 * Shows the result of actions above the page, without taking the focus. Whoever holds the list decides how long each stays.
 * An open dialog makes the rest of the page inert, this region included: inside it, say the result with `ui-message`.
 */
@Component({
  selector: 'ui-notifications',
  imports: [Button],
  templateUrl: './notifications.html',
  styleUrl: './notifications.css',
  // The region is in the page before its first message, or a screen reader would miss it.
  host: { role: 'status', '(focusin)': 'rememberOrigin($event)' },
})
export class Notifications {
  readonly notifications = input.required<readonly NotificationItem[]>();
  readonly dismissLabel = input.required<string>();
  readonly dismissed = output<string>();

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly buttons = viewChildren<Button, ElementRef<HTMLElement>>(Button, { read: ElementRef });
  private origin: HTMLElement | null = null;

  protected rememberOrigin({ relatedTarget }: FocusEvent): void {
    if (relatedTarget instanceof HTMLElement && !this.host.contains(relatedTarget)) this.origin = relatedTarget;
  }

  /** The button leaves the page with its message, so the focus moves first: a keyboard would restart from the top. */
  protected dismiss(index: number, id: string): void {
    const buttons = this.buttons();
    const neighbour = buttons[index + 1] ?? buttons[index - 1];
    (neighbour?.nativeElement ?? this.origin)?.focus();
    this.dismissed.emit(id);
  }
}
