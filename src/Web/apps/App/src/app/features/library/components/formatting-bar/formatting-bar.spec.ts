import {
  boldIcon,
  chevronDownIcon,
  indentIcon,
  italicIcon,
  listIcon,
  numberedListIcon,
  outdentIcon,
  redoIcon,
  undoIcon,
  type IconPaths,
} from '@haversack/ui/icons';
import { undoDepth } from '@tiptap/pm/history';
import { found, openPage } from '../../../../../testing/written-page';
import type { ContentNode } from '../../models/document.model';

const text = (value: string) => [{ type: 'text', text: value }];
const paragraph: ContentNode = { type: 'paragraph', content: text('Aria') };
const item: ContentNode = { type: 'listItem', content: [paragraph] };
const title: ContentNode = { type: 'heading', attrs: { level: 1 }, content: text('Brom') };

const groups = [
  ['Annuler', 'Rétablir'],
  ['Style du texte : Texte'],
  ['Gras', 'Italique'],
  ['Liste à puces', 'Liste numérotée', 'Diminuer le retrait', 'Augmenter le retrait'],
];

const drawnPaths = (button: Element) =>
  [...button.querySelectorAll('ui-icon path')].map((path) => path.getAttribute('d'));

async function openBar(content: readonly ContentNode[] = [paragraph]) {
  const opened = await openPage([{ type: 'TEXT', content }]);
  const bar = () => found(opened.element.querySelector<HTMLElement>('[role="toolbar"]'), 'toolbar');
  // The choices of the menu are not buttons of the bar.
  const buttons = () => [...bar().querySelectorAll<HTMLButtonElement>('button:not([role^="menuitem"])')];
  const names = () => buttons().map((button) => opened.accessibleName(button));
  const trigger = () => found(bar().querySelector<HTMLButtonElement>('[aria-haspopup="menu"]'), 'style menu');
  const menu = () => found(bar().querySelector<HTMLElement>('[role="menu"]'), 'menu');
  const choices = () => [...menu().querySelectorAll<HTMLElement>('[role="menuitemradio"]')];
  const checked = () =>
    choices()
      .filter((choice) => choice.getAttribute('aria-checked') === 'true')
      .map((choice) => opened.accessibleName(choice));
  const settle = () => opened.fixture.whenStable();
  const pressed = (name: string) => opened.button(name).getAttribute('aria-pressed');
  const disabled = (name: string) => opened.button(name).getAttribute('aria-disabled');
  const stops = () => buttons().filter((button) => button.tabIndex === 0);
  const press = (target: EventTarget, type: string, init: KeyboardEventInit = {}) =>
    !target.dispatchEvent(
      type === 'mousedown'
        ? new MouseEvent(type, { bubbles: true, cancelable: true })
        : new KeyboardEvent('keydown', { key: type, ...init, bubbles: true, cancelable: true }),
    );
  const key = async (name: string, modifiers: KeyboardEventInit = {}) => {
    const kept = press(found(document.activeElement, 'focused element'), name, modifiers);
    await settle();

    return kept;
  };

  return {
    ...opened,
    bar,
    buttons,
    names,
    trigger,
    menu,
    choices,
    checked,
    settle,
    pressed,
    disabled,
    stops,
    key,
    isPressKept: (target: EventTarget) => press(target, 'mousedown'),
  };
}

describe('FormattingBar', () => {
  it('is a toolbar named « Mise en forme », above the text', async () => {
    const { bar, page } = await openBar();

    expect(bar().getAttribute('aria-label')).toBe('Mise en forme');
    expect(bar().compareDocumentPosition(page) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('holds its buttons in four groups, in their order', async () => {
    const { bar, accessibleName } = await openBar();

    const held = [...bar().children].map((group) =>
      [...group.querySelectorAll('button:not([role^="menuitem"])')].map(accessibleName),
    );

    expect(held).toEqual(groups);
  });

  it.each<[string, string, string, IconPaths]>([
    ['Annuler', 'Ctrl+Z', 'Control+Z', undoIcon],
    ['Rétablir', 'Ctrl+Y', 'Control+Y', redoIcon],
    ['Gras', 'Ctrl+B', 'Control+B', boldIcon],
    ['Italique', 'Ctrl+I', 'Control+I', italicIcon],
    ['Liste à puces', 'Ctrl+Maj+8', 'Control+Shift+8', listIcon],
    ['Liste numérotée', 'Ctrl+Maj+7', 'Control+Shift+7', numberedListIcon],
    ['Diminuer le retrait', 'Alt+Maj+←', 'Alt+Shift+ArrowLeft', outdentIcon],
    ['Augmenter le retrait', 'Alt+Maj+→', 'Alt+Shift+ArrowRight', indentIcon],
  ])('draws « %s » as its icon, with its name and shortcut %s to see and to hear', async (name, shown, aria, icon) => {
    const { button } = await openBar();
    const tooltip = found(button(name).querySelector('ui-tooltip'), 'tooltip');

    expect(button(name).getAttribute('aria-label')).toBe(name);
    expect(button(name).getAttribute('aria-keyshortcuts')).toBe(aria);
    expect(drawnPaths(button(name))).toEqual(icon);
    expect(found(tooltip.querySelector('[uiShortcut]'), 'shortcut').textContent).toBe(shown);
    expect(tooltip.textContent.replaceAll(/\s+/g, '')).toBe(`${name}${shown}`.replaceAll(/\s+/g, ''));
  });

  it('gives the style menu its arrow and its own tooltip', async () => {
    const { trigger } = await openBar();

    expect(drawnPaths(trigger())).toEqual(chevronDownIcon);
    expect(found(trigger().querySelector('ui-tooltip'), 'tooltip').textContent.trim()).toBe('Style du texte');
  });

  it('keeps the selection of the text on a press anywhere in it, menu included', async () => {
    const { bar, button, trigger, choices, isPressKept } = await openBar();
    const places = [bar(), bar().children[0], button('Gras'), button('Annuler'), trigger(), ...choices()];

    expect(places.map(isPressKept)).toEqual(places.map(() => true));
  });

  describe('style menu', () => {
    it.each<[string, ContentNode]>([
      ['Texte', paragraph],
      ['Titre 1', { type: 'heading', attrs: { level: 1 }, content: text('Aria') }],
      ['Titre 2', { type: 'heading', attrs: { level: 2 }, content: text('Aria') }],
    ])('is named by the style in force, « %s », which it checks', async (style, node) => {
      const { trigger, menu, checked } = await openBar([node]);

      expect(trigger().getAttribute('aria-label')).toBe(`Style du texte : ${style}`);
      expect(trigger().textContent.trim()).toContain(style);
      expect(menu().getAttribute('aria-label')).toBe('Style du texte');
      expect(checked()).toEqual([style]);
    });

    it('says « Plusieurs styles » of a selection that mixes them, and checks none', async () => {
      const { editor, trigger, checked, settle } = await openBar([paragraph, title]);

      editor.commands.selectAll();
      await settle();

      expect(trigger().getAttribute('aria-label')).toBe('Style du texte : Plusieurs styles');
      expect(checked()).toEqual([]);
    });

    it('gives each choice the class of its style, which draws it as the text does', async () => {
      const { choices } = await openBar();

      expect(choices().map((choice) => choice.querySelector('span')?.className)).toEqual(['text', 'title1', 'title2']);
    });

    it('shows the marks that type a title, and reads them to nobody', async () => {
      const { choices, accessibleName } = await openBar();
      const marks = choices().map((choice) => choice.querySelector('[aria-hidden="true"]:not(ui-icon)'));

      expect(choices().map(accessibleName)).toEqual(['Texte', 'Titre 1', 'Titre 2']);
      expect(marks.map((mark) => mark?.textContent)).toEqual([undefined, '#', '##']);
    });

    it('turns the line into the style chosen with the mouse, and gives the focus back to the text', async () => {
      const { chooseStyle, nodes, page, trigger } = await openBar();

      await chooseStyle('Titre 2');

      expect(nodes()).toEqual([{ type: 'heading', attrs: { level: 2 }, content: text('Aria') }]);
      expect(trigger().getAttribute('aria-label')).toBe('Style du texte : Titre 2');
      expect(trigger().getAttribute('aria-expanded')).toBe('false');
      expect(document.activeElement).toBe(page);
    });

    it('turns the line into the style chosen with the keyboard, and gives the focus back to the text', async () => {
      const { trigger, key, nodes, page } = await openBar();
      trigger().focus();

      await key('Enter');
      await key('ArrowDown');
      await key('Enter');

      expect(nodes()).toEqual([{ type: 'heading', attrs: { level: 1 }, content: text('Aria') }]);
      expect(document.activeElement).toBe(page);
    });

    it('changes nothing when the style in force is chosen again, and gives the focus back to the text', async () => {
      const { chooseStyle, nodes, written, page, editor } = await openBar([{ type: 'bulletList', content: [item] }]);

      await chooseStyle('Texte');

      expect(nodes()).toEqual([{ type: 'bulletList', content: [item] }]);
      expect(written).not.toHaveBeenCalled();
      expect(undoDepth(editor.state)).toBe(0);
      expect(document.activeElement).toBe(page);
    });
  });

  describe('keyboard', () => {
    it('is one stop of the Tab key, on the button last focused, the one of the menu too', async () => {
      const { button, trigger, stops, settle } = await openBar();

      expect(stops()).toEqual([button('Annuler')]);
      trigger().focus();
      await settle();
      expect(stops()).toEqual([trigger()]);
      button('Gras').focus();
      await settle();
      expect(stops()).toEqual([button('Gras')]);
    });

    it('moves with the arrows from a button to the next, the menu among them, around its ends', async () => {
      const { button, trigger, key } = await openBar();
      button('Rétablir').focus();

      expect(await key('ArrowRight')).toBe(true);
      expect(document.activeElement).toBe(trigger());
      await key('ArrowRight');
      expect(document.activeElement).toBe(button('Gras'));
      for (let steps = 0; steps < 4; steps++) {
        await key('ArrowLeft');
      }
      expect(document.activeElement).toBe(button('Augmenter le retrait'));
      await key('ArrowRight');
      expect(document.activeElement).toBe(button('Annuler'));
    });

    it.each(['altKey', 'ctrlKey', 'metaKey'])('leaves to the browser an arrow held with %s, and Tab', async (modifier) => {
      const { button, key } = await openBar();
      button('Gras').focus();

      expect(await key('ArrowRight', { [modifier]: true })).toBe(false);
      expect(await key('Tab')).toBe(false);
      expect(document.activeElement).toBe(button('Gras'));
    });

    it('gives the focus back to the text on Escape, the selection kept, and lets the key go no further', async () => {
      const { button, key, editor, page, element } = await openBar();
      editor.commands.setTextSelection({ from: 2, to: 4 });
      const heard = vi.fn();
      element.addEventListener('keydown', heard);
      button('Gras').focus();

      expect(await key('Escape')).toBe(true);

      expect(document.activeElement).toBe(page);
      expect([editor.state.selection.from, editor.state.selection.to]).toEqual([2, 4]);
      expect(heard).not.toHaveBeenCalled();
    });

    it('closes an open menu on Escape, and stays on its button', async () => {
      const { trigger, key } = await openBar();
      trigger().focus();
      await key('Enter');

      await key('Escape');

      expect(trigger().getAttribute('aria-expanded')).toBe('false');
      expect(document.activeElement).toBe(trigger());
    });
  });

  describe('undo and redo', () => {
    it('say they are without effect on a text nothing was written in, and do nothing', async () => {
      const { click, disabled, written, pressed } = await openBar();

      expect(disabled('Annuler')).toBe('true');
      expect(disabled('Rétablir')).toBe('true');
      expect(pressed('Annuler')).toBeNull();
      await click('Annuler');
      await click('Rétablir');

      expect(written).not.toHaveBeenCalled();
    });

    it('undo and redo what was written, and keep the focus when they stop being of use', async () => {
      const { button, click, disabled, type, nodes, settle } = await openBar();
      type('Brom ');
      await settle();
      button('Annuler').focus();
      expect(disabled('Annuler')).toBeNull();
      expect(disabled('Rétablir')).toBe('true');

      await click('Annuler');

      expect(nodes()).toEqual([paragraph]);
      expect(disabled('Annuler')).toBe('true');
      expect(disabled('Rétablir')).toBeNull();
      expect(document.activeElement).toBe(button('Annuler'));
      expect(button('Annuler').disabled).toBe(false);

      await click('Rétablir');

      expect(nodes()).toEqual([{ type: 'paragraph', content: text('Brom Aria') }]);
      expect(disabled('Rétablir')).toBe('true');
    });
  });

  describe('buttons', () => {
    it.each<[string, ContentNode]>([
      ['Liste à puces', { type: 'bulletList', content: [item] }],
      ['Liste numérotée', { type: 'orderedList', attrs: { start: 1 }, content: [item] }],
    ])('turn the line into « %s » and back, and say which is on', async (name, expected) => {
      const { buttons, click, pressed, nodes, accessibleName } = await openBar();
      const on = () => buttons().filter((button) => button.getAttribute('aria-pressed') === 'true');

      expect(pressed(name)).toBe('false');
      await click(name);
      expect(nodes()).toEqual([expected]);
      expect(on().map(accessibleName)).toEqual([name]);

      await click(name);
      expect(nodes()).toEqual([paragraph]);
      expect(pressed(name)).toBe('false');
    });

    it.each([
      ['Gras', 'bold'],
      ['Italique', 'italic'],
    ])('put « %s » on the selection, and say it is on', async (name, mark) => {
      const { click, pressed, editor, nodes } = await openBar();
      editor.commands.selectAll();

      await click(name);

      expect(nodes()[0].content?.[0].marks).toEqual([{ type: mark }]);
      expect(pressed(name)).toBe('true');
    });

    it('say only the nearest list is on, in a list of one kind inside the other', async () => {
      const inner: ContentNode = { type: 'orderedList', attrs: { start: 1 }, content: [item] };
      const { cursorAt, pressed, settle } = await openBar([
        {
          type: 'bulletList',
          content: [{ type: 'listItem', content: [{ type: 'paragraph' }, inner] }],
        },
      ]);

      cursorAt('Aria');
      await settle();

      expect(pressed('Liste numérotée')).toBe('true');
      expect(pressed('Liste à puces')).toBe('false');
    });

    it('change the level of an item with the two indent buttons', async () => {
      const list: ContentNode = { type: 'bulletList', content: [item, item] };
      const { click, cursorAt, nodes } = await openBar([list]);
      cursorAt('Aria');

      await click('Augmenter le retrait');
      expect(nodes()).toEqual([{ type: 'bulletList', content: [{ type: 'listItem', content: [paragraph, { type: 'bulletList', content: [item] }] }] }]);

      await click('Diminuer le retrait');
      expect(nodes()).toEqual([list]);
    });

    it('have no indent button to use outside a list, and no other state on them', async () => {
      const { click, disabled, pressed, written } = await openBar();

      expect(disabled('Augmenter le retrait')).toBe('true');
      expect(disabled('Diminuer le retrait')).toBe('true');
      expect(pressed('Augmenter le retrait')).toBeNull();
      expect(disabled('Gras')).toBeNull();
      await click('Augmenter le retrait');
      await click('Diminuer le retrait');

      expect(written).not.toHaveBeenCalled();
    });

    it('keep the focus on a button that stops being of use', async () => {
      const list: ContentNode = { type: 'bulletList', content: [item] };
      const { button, click, disabled } = await openBar([list]);
      button('Diminuer le retrait').focus();

      await click('Diminuer le retrait');

      expect(disabled('Diminuer le retrait')).toBe('true');
      expect(button('Diminuer le retrait').disabled).toBe(false);
      expect(document.activeElement).toBe(button('Diminuer le retrait'));
    });

    it('stop indenting at five levels', async () => {
      const deepest = (levels: number): ContentNode => ({
        type: 'bulletList',
        content:
          levels === 1
            ? [item, { type: 'listItem', content: [{ type: 'paragraph', content: text('Brom') }] }]
            : [{ type: 'listItem', content: [paragraph, deepest(levels - 1)] }],
      });
      const { cursorAt, disabled, settle } = await openBar([deepest(5)]);

      cursorAt('Brom');
      await settle();

      expect(disabled('Augmenter le retrait')).toBe('true');
      expect(disabled('Diminuer le retrait')).toBeNull();
    });

    it('stop indenting an item whose own list already reaches five levels', async () => {
      const deepest = (levels: number): ContentNode => ({
        type: 'bulletList',
        content:
          levels === 2
            ? [item, { type: 'listItem', content: [{ type: 'paragraph', content: text('Brom') }, { type: 'bulletList', content: [item] }] }]
            : [{ type: 'listItem', content: [paragraph, deepest(levels - 1)] }],
      });
      const { cursorAt, disabled, settle } = await openBar([deepest(5)]);

      cursorAt('Brom');
      await settle();

      expect(disabled('Augmenter le retrait')).toBe('true');
    });
  });
});
