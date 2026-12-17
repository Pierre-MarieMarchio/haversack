import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'button[uiButton]',
  template: '<ng-content />',
  styleUrl: './button.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[type]': 'type()' },
})
export class Button {
  /** HTML defaults to "submit", which sends a form from a button meant for something else. */
  readonly type = input<'button' | 'submit'>('button');
}
