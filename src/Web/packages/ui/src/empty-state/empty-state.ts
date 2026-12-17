import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Stands where a list would be: says that it is empty, why, and what to do next. */
@Component({
  selector: 'ui-empty-state',
  templateUrl: './empty-state.html',
  styleUrl: './empty-state.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EmptyState {
  readonly heading = input.required<string>();
}
