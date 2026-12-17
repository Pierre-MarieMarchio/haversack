import { Component, input } from '@angular/core';

export type BadgeTone = 'neutral' | 'accent' | 'danger';

/** A short state beside a title. Its text says everything: the colour only repeats it. */
@Component({
  selector: 'ui-badge',
  template: '<ng-content />',
  styleUrl: './badge.css',
  host: { '[attr.data-tone]': 'tone()' },
})
export class Badge {
  readonly tone = input<BadgeTone>('neutral');
}
