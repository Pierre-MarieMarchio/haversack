import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** A short state beside a title. Its text says everything: the colour only repeats it. */
@Component({
  selector: 'ui-badge',
  template: '<ng-content />',
  styleUrl: './badge.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[attr.data-tone]': 'tone()' },
})
export class Badge {
  readonly tone = input<'neutral' | 'accent' | 'danger'>('neutral');
}
