import { Component, computed, ElementRef, inject, input } from '@angular/core';

export type ButtonVariant = 'primary' | 'secondary' | 'danger' | 'quiet';

@Component({
  selector: 'button[uiButton], a[uiButton]',
  template: '<ng-content />',
  styleUrl: './button.css',
  host: {
    '[attr.type]': 'nativeType()',
    '[attr.data-variant]': 'variant()',
  },
})
export class Button {
  private readonly isLink = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement.tagName === 'A';

  readonly variant = input<ButtonVariant>('primary');

  /** HTML defaults to "submit", which sends a form from a button meant for something else. */
  readonly type = input<'button' | 'submit'>('button');

  protected readonly nativeType = computed(() => (this.isLink ? null : this.type()));
}
