import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** A message that stays in the page, such as a loading failure with its "retry" button. */
@Component({
  selector: 'ui-message',
  template: '<ng-content />',
  styleUrl: './message.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[attr.role]': 'role()', '[attr.data-tone]': 'tone()' },
})
export class Message {
  readonly tone = input<'info' | 'danger'>('info');

  protected readonly role = computed(() => (this.tone() === 'danger' ? 'alert' : 'status'));
}
