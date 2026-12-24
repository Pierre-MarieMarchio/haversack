import { afterNextRender, afterRenderEffect, Component, computed, DestroyRef, effect, ElementRef, inject, signal } from '@angular/core';
import { keepInWindow } from '../keep-in-window.ts';

/** Long enough for a pointer on its way elsewhere to leave before the tooltip covers what it is going to press. */
const restMilliseconds = 500;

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
  private restTimer: ReturnType<typeof setTimeout> | undefined;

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
      if (this.isShown()) keepInWindow(this.host);
    });
  }

  /** A click bubbles to the button, and would press it or send its form. */
  protected keepFromButton(event: Event): void {
    event.preventDefault();
    event.stopPropagation();
  }

  private follow(button: HTMLElement, signal: AbortSignal): void {
    button.addEventListener('pointerenter', () => { this.awaitRest(); }, { signal });
    button.addEventListener('pointerleave', () => { this.endHover(); }, { signal });
    // The tooltip is inside the button: a press on it closes it too, and the next one reaches what it covered.
    button.addEventListener('pointerdown', () => { this.close(); }, { signal });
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
      clearTimeout(this.restTimer);
    });
  }

  private awaitRest(): void {
    clearTimeout(this.restTimer);
    this.restTimer = setTimeout(() => {
      this.isHovered.set(true);
    }, restMilliseconds);
  }

  private endHover(): void {
    clearTimeout(this.restTimer);
    this.isHovered.set(false);
  }

  private close(): void {
    this.endHover();
    this.isFocused.set(false);
  }

  private dismissOnEscape(event: KeyboardEvent): void {
    if (event.key === 'Escape') this.close();
  }
}
