import { Component, ElementRef, inject, input } from '@angular/core';
import { Icon } from '../icon/icon.ts';
import { checkIcon } from '../icon/icons.ts';

@Component({
  selector: 'button[uiMenuItem]',
  imports: [Icon],
  template: '<ui-icon class="check" [icon]="checkIcon" /><ng-content />',
  styleUrl: './menu-item.css',
  host: {
    type: 'button',
    role: 'menuitemradio',
    tabindex: '-1',
    '[attr.aria-checked]': 'isChecked()',
  },
})
export class MenuItem {
  readonly isChecked = input.required<boolean>();

  readonly element = inject<ElementRef<HTMLButtonElement>>(ElementRef).nativeElement;

  protected readonly checkIcon = checkIcon;
}
