import { Component, computed, input } from '@angular/core';

export type MessageTone = 'info' | 'danger';

/** A message that stays in the page, such as a loading failure with its "retry" button. */
@Component({
  selector: 'ui-message',
  template: '<ng-content />',
  styleUrl: './message.css',
  host: { '[attr.role]': 'role()', '[attr.data-tone]': 'tone()' },
})
export class Message {
  readonly tone = input<MessageTone>('info');

  protected readonly role = computed(() => (this.tone() === 'danger' ? 'alert' : 'status'));
}
