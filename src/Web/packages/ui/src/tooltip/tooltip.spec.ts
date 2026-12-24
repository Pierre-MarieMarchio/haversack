import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Button, Tooltip } from '../index.ts';

@Component({
  imports: [Button, Tooltip],
  template: `
    <input />
    <form>
      <button uiButton type="submit" (click)="presses = presses + 1">
        B
        @if (hasTooltip()) {
          <ui-tooltip>Gras <span uiShortcut>Ctrl+B</span></ui-tooltip>
        }
      </button>
    </form>
  `,
})
class Host {
  readonly hasTooltip = signal(true);
  presses = 0;
}

function find(root: ParentNode, selector: string): HTMLElement {
  const found = root.querySelector<HTMLElement>(selector);
  if (!found) throw new Error(`Nothing matches "${selector}".`);
  return found;
}

describe('Tooltip', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  async function render(hasTooltip = true) {
    const fixture = TestBed.createComponent(Host);
    fixture.componentInstance.hasTooltip.set(hasTooltip);
    const element = fixture.nativeElement as HTMLElement;
    document.body.append(element);
    await fixture.whenStable();

    const button = find(element, 'button');
    const field = find(element, 'input');
    const tooltip = () => find(element, 'ui-tooltip');
    const isShown = () => tooltip().classList.contains('shown');
    const happen = async (target: EventTarget, event: Event) => {
      target.dispatchEvent(event);
      await fixture.whenStable();
    };
    const hover = () => happen(button, new Event('pointerenter'));
    const leave = () => happen(button, new Event('pointerleave'));
    const pressKey = async (key: string) => {
      const event = new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true });
      await happen(field, event);
      return event;
    };
    return { fixture, button, field, tooltip, isShown, happen, hover, leave, pressKey };
  }

  it('lays out a name and a shortcut inside the button, hidden from a screen reader', async () => {
    const { button, tooltip } = await render();

    expect(tooltip().parentElement).toBe(button);
    expect(tooltip().getAttribute('aria-hidden')).toBe('true');
    expect(find(tooltip(), '.shortcut').textContent).toBe('Ctrl+B');
  });

  it('is shown while the pointer is over its button', async () => {
    const { isShown, hover, leave } = await render();
    expect(isShown()).toBe(false);

    await hover();
    expect(isShown()).toBe(true);

    await leave();
    expect(isShown()).toBe(false);
  });

  it('is shown while its button has the focus, pointer or not', async () => {
    const { fixture, button, field, isShown, hover, leave } = await render();

    button.focus();
    await fixture.whenStable();
    await hover();
    await leave();
    expect(isShown()).toBe(true);

    field.focus();
    await fixture.whenStable();
    expect(isShown()).toBe(false);
  });

  it('closes on Escape typed elsewhere, without cancelling the key, and shows again at the next hover', async () => {
    const { field, isShown, hover, pressKey } = await render();
    field.addEventListener('keydown', (event) => {
      event.stopPropagation();
    });
    field.focus();
    await hover();

    await pressKey('Enter');
    expect(isShown()).toBe(true);
    const escape = await pressKey('Escape');

    expect(isShown()).toBe(false);
    expect(escape.defaultPrevented).toBe(false);
    await hover();
    expect(isShown()).toBe(true);
  });

  it('does not press its button when clicked', async () => {
    const { fixture, tooltip, happen, hover } = await render();
    let sent = 0;
    find(fixture.nativeElement as HTMLElement, 'form').addEventListener('submit', (event) => {
      event.preventDefault();
      sent += 1;
    });
    await hover();

    await happen(find(tooltip(), '[uiShortcut]'), new MouseEvent('click', { bubbles: true, cancelable: true }));

    expect(fixture.componentInstance.presses).toBe(0);
    expect(sent).toBe(0);
  });

  it.each(['before', 'after'])('is not shown while its button has a menu open, opened %s it showed', async (moment) => {
    const { fixture, button, isShown, hover } = await render();
    const open = async (expanded: boolean) => {
      button.setAttribute('aria-expanded', String(expanded));
      await new Promise((resolve) => setTimeout(resolve));
      await fixture.whenStable();
    };

    if (moment === 'before') await open(true);
    await hover();
    if (moment === 'after') await open(true);
    expect(isShown()).toBe(false);

    await open(false);
    expect(isShown()).toBe(true);
  });

  it('is not shown when created while the menu of its button is open', async () => {
    const { fixture, button, isShown, hover } = await render(false);
    button.setAttribute('aria-expanded', 'true');
    fixture.componentInstance.hasTooltip.set(true);
    await fixture.whenStable();

    await hover();

    expect(isShown()).toBe(false);
  });

  it('listens for Escape only while it is shown', async () => {
    const added = vi.spyOn(document, 'addEventListener');
    const removed = vi.spyOn(document, 'removeEventListener');
    const { hover, leave } = await render();
    const keyListeners = () => added.mock.calls.filter(([type]) => type === 'keydown').map(([, listener]) => listener);
    expect(keyListeners()).toHaveLength(0);

    await hover();
    expect(keyListeners()).toHaveLength(1);
    await leave();

    expect(removed).toHaveBeenCalledWith('keydown', keyListeners()[0], true);
  });

  it('leaves no listener behind once destroyed', async () => {
    const { fixture, button, hover } = await render(false);
    const onButton = vi.spyOn(button, 'addEventListener');
    const onDocument = vi.spyOn(document, 'addEventListener');
    const removed = vi.spyOn(document, 'removeEventListener');
    const disconnected = vi.spyOn(MutationObserver.prototype, 'disconnect');
    fixture.componentInstance.hasTooltip.set(true);
    await fixture.whenStable();
    await hover();

    fixture.componentInstance.hasTooltip.set(false);
    await fixture.whenStable();

    const aborted = onButton.mock.calls.map(([, , options]) => (options as AddEventListenerOptions).signal?.aborted);
    expect(aborted).toEqual([true, true, true, true]);
    const [, listener] = onDocument.mock.calls.find(([type]) => type === 'keydown') ?? [];
    expect(listener).toBeDefined();
    expect(removed).toHaveBeenCalledWith('keydown', listener, true);
    expect(disconnected).toHaveBeenCalled();
  });
});
