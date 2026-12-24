import { Component, input } from '@angular/core';
import type { Icon as Paths } from './icons.ts';

/** Always hidden from a screen reader: the name belongs to the button or to the text beside it. */
@Component({
  selector: 'ui-icon',
  template: `
    <svg viewBox="0 0 24 24">
      @for (path of icon(); track path) {
        <path [attr.d]="path" />
      }
    </svg>
  `,
  styleUrl: './icon.css',
  host: { 'aria-hidden': 'true' },
})
export class Icon {
  readonly icon = input.required<Paths>();
}
