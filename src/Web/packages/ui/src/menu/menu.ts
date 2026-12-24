import {
  afterRenderEffect,
  ChangeDetectorRef,
  Component,
  contentChildren,
  effect,
  ElementRef,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { keepInWindow } from '../keep-in-window.ts';
import { MenuItem } from '../menu-item/menu-item.ts';

@Component({
  selector: 'ui-menu',
  template: `
    <ng-content select="[uiMenuTrigger]" />
    <div
      #list
      class="list"
      role="menu"
      tabindex="-1"
      [attr.aria-label]="label()"
      [hidden]="!isOpen()"
      (keydown)="handleKey($event)"
      (click)="closeAfterChoice($event)"
    >
      <ng-content />
    </div>
  `,
  styleUrl: './menu.css',
})
export class Menu {
  readonly label = input.required<string>();

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly changes = inject(ChangeDetectorRef);
  private readonly list = viewChild.required<ElementRef<HTMLElement>>('list');
  private readonly items = contentChildren(MenuItem);
  private readonly opened = signal(false);
  private trigger: HTMLElement | null = null;

  readonly isOpen = this.opened.asReadonly();

  constructor() {
    effect((onCleanup) => {
      if (!this.isOpen()) return;
      const listening = new AbortController();
      // Captured: what the press or the key lands on may keep it from going further.
      const options = { capture: true, signal: listening.signal };
      const page = this.host.ownerDocument;
      page.addEventListener('pointerdown', (event) => {
        // Scrolling to the trigger would move what is being pressed.
        if (!this.host.contains(event.target as Node)) this.close({ preventScroll: true });
      }, options);
      page.addEventListener('keydown', (event) => {
        if (!this.host.contains(event.target as Node)) this.closeOnKey(event);
      }, options);
      onCleanup(() => {
        listening.abort();
      });
    });
    afterRenderEffect(() => {
      if (this.isOpen()) keepInWindow(this.list().nativeElement);
    });
  }

  /** A click of the pointer moves no focus: an app keeps the selection of a text by cancelling mousedown. */
  toggle(trigger: HTMLElement): void {
    if (this.isOpen()) this.close();
    else this.open(trigger);
  }

  enter(trigger: HTMLElement): void {
    this.open(trigger);
    // Rendered at once: a hidden element takes no focus, and the next key may come before the next frame.
    this.changes.detectChanges();
    const items = this.items();
    (items.find((item) => item.isChecked()) ?? items[0])?.element.focus();
  }

  closeOnKey(event: KeyboardEvent): void {
    this.close();
    if (event.key !== 'Escape') return;
    event.preventDefault();
    event.stopPropagation();
  }

  protected handleKey(event: KeyboardEvent): void {
    if (event.ctrlKey || event.metaKey || event.altKey) return;
    const current = this.items().findIndex((item) => item.element === event.target);
    switch (event.key) {
      case 'ArrowDown':
        this.focusItem(current + 1);
        break;
      case 'ArrowUp':
        // -1 when the focus is on the list itself.
        this.focusItem(Math.max(current, 0) - 1);
        break;
      case 'Home':
        this.focusItem(0);
        break;
      case 'End':
        this.focusItem(-1);
        break;
      case 'Enter':
      case ' ':
        (event.target as HTMLElement).click();
        break;
      case 'Escape':
        this.close();
        break;
      case 'ArrowLeft':
      case 'ArrowRight':
        break;
      case 'Tab':
        // The focus stays for the browser to go on from, so close() would move it too early.
        this.opened.set(false);
        return;
      default:
        return;
    }
    event.preventDefault();
    event.stopPropagation();
  }

  /** The listeners of the choice have run first: a focus they moved stays where it is. */
  protected closeAfterChoice(event: Event): void {
    if ((event.target as Element).closest('[role="menuitemradio"]')) this.close();
  }

  private open(trigger: HTMLElement): void {
    this.trigger = trigger;
    this.opened.set(true);
  }

  private focusItem(index: number): void {
    const items = this.items();
    items.at(index % items.length)?.element.focus();
  }

  /** A focus left in the hidden list would fall to the body. */
  private close(focusOptions?: FocusOptions): void {
    const hadFocus = this.list().nativeElement.contains(this.host.ownerDocument.activeElement);
    this.opened.set(false);
    if (hadFocus) this.trigger?.focus(focusOptions);
  }
}
