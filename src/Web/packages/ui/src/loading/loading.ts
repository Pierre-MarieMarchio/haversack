import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Says in words that something is on its way: a spinner alone tells a screen reader nothing. */
@Component({
  selector: 'ui-loading',
  template: '<span class="spinner" aria-hidden="true"></span>{{ label() }}',
  styleUrl: './loading.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { role: 'status' },
})
export class Loading {
  readonly label = input.required<string>();
}
