import { Directive, ElementRef, inject } from '@angular/core';
import { Menu } from './menu.ts';

const openingKeys = new Set(['Enter', ' ', 'ArrowDown']);

@Directive({
  selector: '[uiMenuTrigger]',
  host: {
    'aria-haspopup': 'menu',
    '[attr.aria-expanded]': 'menu.isOpen()',
    '(click)': 'menu.toggle(element)',
    '(keydown)': 'handleKey($event)',
  },
})
export class MenuTrigger {
  protected readonly menu = inject(Menu);
  protected readonly element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected handleKey(event: KeyboardEvent): void {
    if (openingKeys.has(event.key) && !event.ctrlKey && !event.metaKey && !event.altKey) {
      // Prevented, so that Enter and Space do not click the button too, which would close the menu.
      event.preventDefault();
      event.stopPropagation();
      this.menu.enter(this.element);
    } else if (this.menu.isOpen()) {
      this.menu.closeOnKey(event);
    }
  }
}
