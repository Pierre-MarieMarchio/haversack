import { afterNextRender, afterRenderEffect, Component, computed, DestroyRef, effect, ElementRef, inject, signal } from '@angular/core';

/** Placed inside a button, whose name it repeats to the eye: the button already says it to a screen reader. */
@Component({
  selector: 'ui-tooltip',
  template: `
    <span class="bubble">
      <ng-content />
      <span class="shortcut"><ng-content select="[uiShortcut]" /></span>
    </span>
  `,
  styleUrl: './tooltip.css',
  host: {
    'aria-hidden': 'true',
    '[class.shown]': 'isShown()',
    '(click)': 'keepFromButton($event)',
  },
})
export class Tooltip {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly isHovered = signal(false);
  private readonly isFocused = signal(false);
  private readonly isExpanded = signal(false);

  protected readonly isShown = computed(() => (this.isHovered() || this.isFocused()) && !this.isExpanded());

  constructor() {
    const destroyed = new AbortController();
    inject(DestroyRef).onDestroy(() => {
      destroyed.abort();
    });
    // The button projects its content: the tooltip has no parent before the first render.
    afterNextRender(() => {
      const button = this.host.parentElement;
      if (button) this.follow(button, destroyed.signal);
    });
    effect((onCleanup) => {
      if (!this.isShown()) return;
      const page = this.host.ownerDocument;
      const dismiss = (event: KeyboardEvent) => {
        this.dismissOnEscape(event);
      };
      // Captured: a text field or a toolbar may keep the key from going further.
      page.addEventListener('keydown', dismiss, true);
      onCleanup(() => {
        page.removeEventListener('keydown', dismiss, true);
      });
    });
    afterRenderEffect(() => {
      if (this.isShown()) this.keepInWindow();
    });
  }

  /** A click bubbles to the button, and would press it or send its form. */
  protected keepFromButton(event: Event): void {
    event.preventDefault();
    event.stopPropagation();
  }

  private follow(button: HTMLElement, signal: AbortSignal): void {
    button.addEventListener('pointerenter', () => { this.isHovered.set(true); }, { signal });
    button.addEventListener('pointerleave', () => { this.isHovered.set(false); }, { signal });
    // A click focuses a button too, and would leave the tooltip behind the pointer.
    button.addEventListener('focus', () => { this.isFocused.set(button.matches(':focus-visible')); }, { signal });
    button.addEventListener('blur', () => { this.isFocused.set(false); }, { signal });

    const readExpanded = () => {
      this.isExpanded.set(button.getAttribute('aria-expanded') === 'true');
    };
    readExpanded();
    const menu = new MutationObserver(readExpanded);
    menu.observe(button, { attributeFilter: ['aria-expanded'] });
    signal.addEventListener('abort', () => {
      menu.disconnect();
    });
  }

  private dismissOnEscape(event: KeyboardEvent): void {
    if (event.key !== 'Escape') return;
    this.isHovered.set(false);
    this.isFocused.set(false);
  }

  /** CSS centres it under its button, which may sit at an edge of the window. */
  private keepInWindow(): void {
    this.host.style.removeProperty('--_shift');
    const { left, right } = this.host.getBoundingClientRect();
    const pastRight = Math.max(right - this.host.ownerDocument.documentElement.clientWidth, 0);
    // Whole pixels, outwards: a box snapped to a fraction past the edge would still scroll the page.
    this.host.style.setProperty('--_shift', `${String(Math.ceil(Math.max(-left, 0)) - Math.ceil(pastRight))}px`);
  }
}
