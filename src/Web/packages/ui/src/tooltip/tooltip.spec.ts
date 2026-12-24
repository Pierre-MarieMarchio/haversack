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
    vi.useRealTimers();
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
    // No clock moves but the one a test moves: the rendering is asked for, not waited.
    const settle = async () => {
      await vi.advanceTimersByTimeAsync(0);
      fixture.detectChanges();
    };
    const happen = async (target: EventTarget, event: Event) => {
      target.dispatchEvent(event);
      await settle();
    };
    const rest = async (milliseconds: number) => {
      await vi.advanceTimersByTimeAsync(milliseconds);
      fixture.detectChanges();
    };
    const enter = () => happen(button, new Event('pointerenter'));
    const hover = async () => {
      await enter();
      await rest(500);
    };
    const press = (target: EventTarget) => happen(target, new Event('pointerdown', { bubbles: true, cancelable: true }));
    const leave = () => happen(button, new Event('pointerleave'));
    const pressKey = async (key: string) => {
      const event = new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true });
      await happen(field, event);
      return event;
    };
    // After the first rendering, which waits on real timers.
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
    return { fixture, button, field, tooltip, isShown, settle, happen, rest, enter, hover, press, leave, pressKey };
  }

  it('lays out a name and a shortcut inside the button, hidden from a screen reader', async () => {
    const { button, tooltip } = await render();

    expect(tooltip().parentElement).toBe(button);
    expect(tooltip().getAttribute('aria-hidden')).toBe('true');
    expect(find(tooltip(), '.shortcut').textContent).toBe('Ctrl+B');
  });

  it('is shown once the pointer has rested 500 ms on its button, and closes as it leaves', async () => {
    const { isShown, rest, enter, leave } = await render();

    await enter();
    await rest(499);
    expect(isShown()).toBe(false);
    await rest(1);
    expect(isShown()).toBe(true);

    await leave();
    expect(isShown()).toBe(false);
  });

  it('is not shown when the pointer leaves before it has rested', async () => {
    const { isShown, rest, enter, leave } = await render();

    await enter();
    await rest(300);
    await leave();
    await rest(1000);

    expect(isShown()).toBe(false);
  });

  it('waits from the last time a pointer came in, a second one before the first has left', async () => {
    const { isShown, rest, enter } = await render();

    await enter();
    await rest(300);
    await enter();
    await rest(300);
    expect(isShown()).toBe(false);

    await rest(200);
    expect(isShown()).toBe(true);
  });

  it.each(['button', 'tooltip'])('is closed by a press on its %s, until the pointer comes in again', async (target) => {
    const { button, tooltip, isShown, rest, hover, press, leave } = await render();
    await hover();

    await press(target === 'button' ? button : tooltip());
    expect(isShown()).toBe(false);
    await rest(1000);
    expect(isShown()).toBe(false);

    await leave();
    await hover();
    expect(isShown()).toBe(true);
  });

  it('is not shown after a press that comes before the pointer has rested, as a finger presses', async () => {
    const { button, isShown, rest, enter, press } = await render();

    await enter();
    await press(button);
    await rest(1000);

    expect(isShown()).toBe(false);
  });

  it('is closed by a press when the keyboard focus shows it', async () => {
    const { button, isShown, press, settle } = await render();
    button.focus();
    await settle();

    await press(button);

    expect(isShown()).toBe(false);
  });

  it('is shown at once while its button has the focus, pointer or not', async () => {
    const { button, field, isShown, hover, leave, settle } = await render();

    button.focus();
    await settle();
    expect(isShown()).toBe(true);
    await hover();
    await leave();
    expect(isShown()).toBe(true);

    field.focus();
    await settle();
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
    const { button, isShown, hover, settle } = await render();
    const open = async (expanded: boolean) => {
      button.setAttribute('aria-expanded', String(expanded));
      await settle();
    };

    if (moment === 'before') await open(true);
    await hover();
    if (moment === 'after') await open(true);
    expect(isShown()).toBe(false);

    await open(false);
    expect(isShown()).toBe(true);
  });

  it('is not shown when created while the menu of its button is open', async () => {
    const { fixture, button, isShown, hover, settle } = await render(false);
    button.setAttribute('aria-expanded', 'true');
    fixture.componentInstance.hasTooltip.set(true);
    await settle();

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

  it('leaves no timer behind once destroyed while the pointer rests', async () => {
    const { fixture, enter, settle } = await render();
    await enter();
    expect(vi.getTimerCount()).toBe(1);

    fixture.componentInstance.hasTooltip.set(false);
    await settle();

    expect(vi.getTimerCount()).toBe(0);
  });

  it('leaves no listener behind once destroyed', async () => {
    const { fixture, button, hover, settle } = await render(false);
    const onButton = vi.spyOn(button, 'addEventListener');
    const onDocument = vi.spyOn(document, 'addEventListener');
    const removed = vi.spyOn(document, 'removeEventListener');
    const disconnected = vi.spyOn(MutationObserver.prototype, 'disconnect');
    fixture.componentInstance.hasTooltip.set(true);
    await settle();
    await hover();

    fixture.componentInstance.hasTooltip.set(false);
    await settle();

    const aborted = onButton.mock.calls.map(([, , options]) => (options as AddEventListenerOptions).signal?.aborted);
    expect(aborted).toEqual([true, true, true, true, true]);
    const [, listener] = onDocument.mock.calls.find(([type]) => type === 'keydown') ?? [];
    expect(listener).toBeDefined();
    expect(removed).toHaveBeenCalledWith('keydown', listener, true);
    expect(disconnected).toHaveBeenCalled();
  });
});
