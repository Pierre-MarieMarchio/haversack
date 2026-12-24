import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Menu, MenuItem, MenuTrigger } from '../index.ts';

const styles = ['Texte', 'Titre 1', 'Titre 2'] as const;

@Component({
  imports: [Menu, MenuItem, MenuTrigger],
  template: `
    <input />
    <div role="toolbar" tabindex="-1" (keydown)="keysOfTheToolbar.push($event.key)">
      <ui-menu label="Style du texte">
        <button uiMenuTrigger type="button">Style</button>
        @for (style of styles; track style) {
          <button uiMenuItem [isChecked]="style === checked()" (click)="choose(style)">{{ style }}</button>
        }
      </ui-menu>
    </div>
  `,
})
class Host {
  readonly styles = styles;
  readonly checked = signal<string | null>('Titre 1');
  readonly chosen: string[] = [];
  readonly keysOfTheToolbar: string[] = [];
  afterChoice: (() => void) | null = null;

  choose(style: string): void {
    this.chosen.push(style);
    this.afterChoice?.();
  }
}

function find(root: ParentNode, selector: string): HTMLElement {
  const found = root.querySelector<HTMLElement>(selector);
  if (!found) throw new Error(`Nothing matches "${selector}".`);
  return found;
}

async function render() {
  const fixture = TestBed.createComponent(Host);
  const element = fixture.nativeElement as HTMLElement;
  document.body.append(element);
  await fixture.whenStable();

  const host = fixture.componentInstance;
  const field = find(element, 'input');
  const trigger = find(element, '[uiMenuTrigger]');
  const list = () => find(element, '[role="menu"]');
  const items = [...element.querySelectorAll<HTMLElement>('[uiMenuItem]')];
  const item = (name: string) => {
    const found = items.find((candidate) => candidate.textContent.trim() === name);
    if (!found) throw new Error(`No item "${name}".`);
    return found;
  };
  const isOpen = () => !list().hidden;
  const happen = async (target: EventTarget, event: Event) => {
    target.dispatchEvent(event);
    await fixture.whenStable();
    return event;
  };
  const pressKey = (target: EventTarget, key: string, modifiers: KeyboardEventInit = {}) =>
    happen(target, new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true, ...modifiers }));
  // `detail` is the count of clicks a mouse or a finger gives; `click()` gives none.
  const click = (target: HTMLElement) => happen(target, new MouseEvent('click', { bubbles: true, cancelable: true, detail: 1 }));
  const clickWithoutPointer = async (target: HTMLElement) => {
    target.click();
    await fixture.whenStable();
  };
  const pressPointer = (target: EventTarget) => happen(target, new Event('pointerdown', { bubbles: true, cancelable: true }));
  const openWithKeyboard = async () => {
    trigger.focus();
    await pressKey(trigger, 'Enter');
  };
  return { fixture, element, host, field, trigger, list, items, item, isOpen, pressKey, click, clickWithoutPointer, pressPointer, openWithKeyboard };
}

describe('Menu', () => {
  afterEach(() => {
    vi.restoreAllMocks();
    document.body.replaceChildren();
  });

  it('is a closed list named by its label, which its trigger announces', async () => {
    const { trigger, list, items, isOpen } = await render();

    expect(list().getAttribute('aria-label')).toBe('Style du texte');
    expect(items.every((item) => list().contains(item))).toBe(true);
    expect(list().contains(trigger)).toBe(false);
    expect(isOpen()).toBe(false);
    expect(trigger.getAttribute('aria-haspopup')).toBe('menu');
    expect(trigger.getAttribute('aria-expanded')).toBe('false');
  });

  it.each(['Enter', ' ', 'ArrowDown'])('opens on "%s" with the focus on the current choice', async (key) => {
    const { host, trigger, item, isOpen, pressKey } = await render();
    trigger.focus();

    const event = await pressKey(trigger, key);

    expect(isOpen()).toBe(true);
    expect(trigger.getAttribute('aria-expanded')).toBe('true');
    expect(document.activeElement).toBe(item('Titre 1'));
    expect(event.defaultPrevented).toBe(true);
    expect(host.keysOfTheToolbar).toEqual([]);
  });

  it('has the focus on a choice as soon as the key is handled, so that the next key finds it there', async () => {
    const { trigger, list, item } = await render();
    trigger.focus();

    trigger.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true }));

    expect(list().hidden).toBe(false);
    expect(document.activeElement).toBe(item('Titre 1'));
  });

  it('opens with the focus on the first choice when none is current', async () => {
    const { fixture, host, item, openWithKeyboard } = await render();
    host.checked.set(null);
    await fixture.whenStable();

    await openWithKeyboard();

    expect(document.activeElement).toBe(item('Texte'));
  });

  it('leaves to the toolbar around it the keys of a closed trigger', async () => {
    const { host, trigger, isOpen, pressKey } = await render();

    const arrow = await pressKey(trigger, 'ArrowRight');
    const escape = await pressKey(trigger, 'Escape');

    expect(isOpen()).toBe(false);
    expect([arrow, escape].map((event) => event.defaultPrevented)).toEqual([false, false]);
    expect(host.keysOfTheToolbar).toEqual(['ArrowRight', 'Escape']);
  });

  it.each([
    ['Enter', 'ctrlKey'],
    ['ArrowDown', 'metaKey'],
    ['ArrowDown', 'altKey'],
  ])('does not open on "%s" held with %s, which the toolbar around it gets', async (key, modifier) => {
    const { host, trigger, isOpen, pressKey } = await render();

    const event = await pressKey(trigger, key, { [modifier]: true });

    expect(isOpen()).toBe(false);
    expect(event.defaultPrevented).toBe(false);
    expect(host.keysOfTheToolbar).toEqual([key]);
  });

  it('opens and closes with the mouse without moving the focus', async () => {
    const { field, trigger, isOpen, click } = await render();
    field.focus();

    await click(trigger);
    expect(isOpen()).toBe(true);
    expect(trigger.getAttribute('aria-expanded')).toBe('true');
    expect(document.activeElement).toBe(field);

    await click(trigger);
    expect(isOpen()).toBe(false);
    expect(document.activeElement).toBe(field);
  });

  it('opens on a click no pointer gave with the focus on the current choice, and closes on the next', async () => {
    const { field, trigger, item, isOpen, clickWithoutPointer } = await render();
    field.focus();

    await clickWithoutPointer(trigger);
    expect(isOpen()).toBe(true);
    expect(document.activeElement).toBe(item('Titre 1'));

    await clickWithoutPointer(trigger);
    expect(isOpen()).toBe(false);
    expect(document.activeElement).toBe(trigger);
  });

  it('closes a menu the mouse had opened on a click no pointer gave', async () => {
    const { field, trigger, isOpen, click, clickWithoutPointer } = await render();
    field.focus();
    await click(trigger);

    await clickWithoutPointer(trigger);

    expect(isOpen()).toBe(false);
    expect(document.activeElement).toBe(field);
  });

  it('takes the focus into a menu the mouse had opened', async () => {
    const { trigger, item, click, pressKey } = await render();
    await click(trigger);

    trigger.focus();
    await pressKey(trigger, 'ArrowDown');

    expect(document.activeElement).toBe(item('Titre 1'));
  });

  it.each([
    ['ArrowDown', 'Titre 1', 'Titre 2'],
    ['ArrowDown', 'Titre 2', 'Texte'],
    ['ArrowUp', 'Titre 1', 'Texte'],
    ['ArrowUp', 'Texte', 'Titre 2'],
    ['Home', 'Titre 2', 'Texte'],
    ['End', 'Texte', 'Titre 2'],
  ])('moves on "%s" from "%s" to "%s"', async (key, from, to) => {
    const { host, item, openWithKeyboard, pressKey } = await render();
    await openWithKeyboard();
    item(from).focus();

    const event = await pressKey(item(from), key);

    expect(document.activeElement).toBe(item(to));
    expect(event.defaultPrevented).toBe(true);
    expect(host.keysOfTheToolbar).toEqual([]);
  });

  it.each([
    ['ArrowDown', 'Texte'],
    ['ArrowUp', 'Titre 2'],
  ])('moves on "%s" to "%s" from its list, where a click beside the choices leaves the focus', async (key, to) => {
    const { list, item, openWithKeyboard, pressKey } = await render();
    await openWithKeyboard();
    list().focus();

    await pressKey(list(), key);

    expect(document.activeElement).toBe(item(to));
  });

  it.each(['ArrowLeft', 'ArrowRight'])('does nothing on "%s", and keeps it from the toolbar around it', async (key) => {
    const { host, item, isOpen, openWithKeyboard, pressKey } = await render();
    await openWithKeyboard();

    const event = await pressKey(item('Titre 1'), key);

    expect(isOpen()).toBe(true);
    expect(document.activeElement).toBe(item('Titre 1'));
    expect(event.defaultPrevented).toBe(true);
    expect(host.keysOfTheToolbar).toEqual([]);
  });

  it.each(['Enter', ' '])('chooses on "%s", closes, and gives the focus back to its trigger when nothing else takes it', async (key) => {
    const { host, trigger, item, isOpen, openWithKeyboard, pressKey } = await render();
    await openWithKeyboard();
    item('Titre 2').focus();

    const event = await pressKey(item('Titre 2'), key);

    expect(host.chosen).toEqual(['Titre 2']);
    expect(isOpen()).toBe(false);
    expect(document.activeElement).toBe(trigger);
    expect(event.defaultPrevented).toBe(true);
    expect(host.keysOfTheToolbar).toEqual([]);
  });

  it('leaves the focus where a choice sends it', async () => {
    const { host, field, item, isOpen, openWithKeyboard, click } = await render();
    host.afterChoice = () => {
      field.focus();
    };
    await openWithKeyboard();

    await click(item('Texte'));

    expect(isOpen()).toBe(false);
    expect(document.activeElement).toBe(field);
  });

  it('stays open when its list is clicked beside the choices', async () => {
    const { list, isOpen, openWithKeyboard, click, pressPointer } = await render();
    await openWithKeyboard();

    await pressPointer(list());
    await click(list());

    expect(isOpen()).toBe(true);
  });

  it('closes on Escape and gives the focus back to its trigger', async () => {
    const { host, trigger, item, isOpen, openWithKeyboard, pressKey } = await render();
    await openWithKeyboard();

    const event = await pressKey(item('Titre 1'), 'Escape');

    expect(isOpen()).toBe(false);
    expect(document.activeElement).toBe(trigger);
    expect(event.defaultPrevented).toBe(true);
    expect(host.keysOfTheToolbar).toEqual([]);
  });

  it('closes on Tab and lets the browser go on from the choice it was on', async () => {
    const { item, isOpen, openWithKeyboard, pressKey } = await render();
    await openWithKeyboard();

    const pressed = pressKey(item('Titre 1'), 'Tab');
    // Read before the page renders: a browser has moved the focus on by then, while jsdom, which moves none on Tab, drops
    // it from the hidden list at its next frame.
    expect(document.activeElement).toBe(item('Titre 1'));
    const event = await pressed;

    expect(isOpen()).toBe(false);
    expect(event.defaultPrevented).toBe(false);
  });

  it.each(['altKey', 'ctrlKey', 'metaKey'])('leaves to the browser an arrow held with %s on a choice', async (modifier) => {
    const { item, isOpen, openWithKeyboard, pressKey } = await render();
    await openWithKeyboard();

    const event = await pressKey(item('Titre 1'), 'ArrowLeft', { [modifier]: true });

    expect(isOpen()).toBe(true);
    expect(event.defaultPrevented).toBe(false);
  });

  it('closes on a press of the pointer outside it', async () => {
    const { field, isOpen, click, trigger, pressPointer } = await render();
    field.addEventListener('pointerdown', (event) => {
      event.stopPropagation();
    });
    await click(trigger);
    expect(isOpen()).toBe(true);

    await pressPointer(field);

    expect(isOpen()).toBe(false);
  });

  it('does not lose the focus it held when a press outside cannot take it', async () => {
    const { field, trigger, item, openWithKeyboard, pressPointer } = await render();
    await openWithKeyboard();
    expect(document.activeElement).toBe(item('Titre 1'));

    await pressPointer(field);

    expect(document.activeElement).toBe(trigger);
  });

  it('does not scroll to its trigger on a press outside, which would move what is pressed', async () => {
    const { field, trigger, openWithKeyboard, pressPointer } = await render();
    await openWithKeyboard();
    const focused = vi.spyOn(trigger, 'focus');

    await pressPointer(field);

    expect(focused).toHaveBeenCalledWith({ preventScroll: true });
  });

  it('closes on a key typed outside it, and lets the key do its work', async () => {
    const { field, trigger, isOpen, click, pressKey } = await render();
    field.focus();
    await click(trigger);
    expect(isOpen()).toBe(true);

    const event = await pressKey(field, 'a');

    expect(isOpen()).toBe(false);
    expect(event.defaultPrevented).toBe(false);
    expect(document.activeElement).toBe(field);
  });

  it('closes on Escape typed outside it, and that Escape does nothing else', async () => {
    const { field, trigger, isOpen, click, pressKey } = await render();
    let reached = 0;
    field.addEventListener('keydown', () => {
      reached += 1;
    });
    field.focus();
    await click(trigger);

    const event = await pressKey(field, 'Escape');

    expect(isOpen()).toBe(false);
    expect(event.defaultPrevented).toBe(true);
    expect(reached).toBe(0);
    expect(document.activeElement).toBe(field);
  });

  it('closes on Escape typed on its trigger, and that Escape does nothing else', async () => {
    const { host, trigger, isOpen, click, pressKey } = await render();
    await click(trigger);

    const event = await pressKey(trigger, 'Escape');

    expect(isOpen()).toBe(false);
    expect(event.defaultPrevented).toBe(true);
    expect(host.keysOfTheToolbar).toEqual([]);
  });

  it('closes on another key typed on its trigger, which the toolbar around it still gets', async () => {
    const { host, trigger, isOpen, click, pressKey } = await render();
    await click(trigger);
    expect(isOpen()).toBe(true);

    const event = await pressKey(trigger, 'ArrowRight');

    expect(isOpen()).toBe(false);
    expect(event.defaultPrevented).toBe(false);
    expect(host.keysOfTheToolbar).toEqual(['ArrowRight']);
  });

  it.each(['closed', 'destroyed'])('listens to the page only while it is open: none left once %s', async (end) => {
    const added = vi.spyOn(document, 'addEventListener');
    const { fixture, trigger, click } = await render();
    const listening = () =>
      added.mock.calls.filter(([type]) => type === 'keydown' || type === 'pointerdown').map(([, , options]) => options);
    expect(listening()).toHaveLength(0);

    await click(trigger);
    expect(listening()).toHaveLength(2);
    if (end === 'closed') await click(trigger);
    else fixture.destroy();

    const aborted = listening().map((options) => (options as AddEventListenerOptions).signal?.aborted);
    expect(aborted).toEqual([true, true]);
  });
});
