import { found, openPage } from '../../../../../testing/written-page';
import type { ContentNode } from '../../models/document.model';

const paragraph: ContentNode = { type: 'paragraph', content: [{ type: 'text', text: 'Aria' }] };
const item: ContentNode = { type: 'listItem', content: [paragraph] };

const names = [
  'Titre 1',
  'Titre 2',
  'Liste à puces',
  'Liste numérotée',
  'Gras',
  'Italique',
  'Augmenter le retrait',
  'Diminuer le retrait',
];

async function openBar(content: readonly ContentNode[] = [paragraph]) {
  const opened = await openPage([{ type: 'TEXT', content }]);
  const bar = () => found(opened.element.querySelector<HTMLElement>('[role="toolbar"]'), 'toolbar');
  const buttons = () => [...bar().querySelectorAll('button')];
  const settle = () => opened.fixture.whenStable();
  const pressed = (name: string) => opened.button(name).getAttribute('aria-pressed');
  const disabled = (name: string) => opened.button(name).getAttribute('aria-disabled');
  const key = async (name: string, modifiers: KeyboardEventInit = {}) => {
    const kept = !(document.activeElement as HTMLElement).dispatchEvent(
      new KeyboardEvent('keydown', { key: name, ...modifiers, bubbles: true, cancelable: true }),
    );
    await settle();

    return kept;
  };

  return { ...opened, bar, buttons, settle, pressed, disabled, key };
}

describe('FormattingBar', () => {
  it('is a toolbar named « Mise en forme », above the text, with its eight buttons', async () => {
    const { bar, buttons, page } = await openBar();

    expect(bar().getAttribute('aria-label')).toBe('Mise en forme');
    expect(buttons().map((button) => button.textContent.trim())).toEqual(names);
    expect(bar().compareDocumentPosition(page) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('gives the two indent buttons their shortcut in a tooltip', async () => {
    const { button } = await openBar();

    expect(button('Augmenter le retrait').title).toBe('Alt+Maj+→');
    expect(button('Diminuer le retrait').title).toBe('Alt+Maj+←');
  });

  describe('keyboard', () => {
    it('is one stop of the Tab key, on the button last focused', async () => {
      const { buttons, button, settle } = await openBar();
      const stops = () => buttons().filter((candidate) => candidate.tabIndex === 0);

      expect(stops()).toEqual([button('Titre 1')]);
      button('Gras').focus();
      await settle();

      expect(stops()).toEqual([button('Gras')]);
    });

    it('moves with the arrows from a button to the next, around its ends', async () => {
      const { button, key } = await openBar();
      button('Titre 1').focus();

      expect(await key('ArrowRight')).toBe(true);
      expect(document.activeElement).toBe(button('Titre 2'));
      await key('ArrowLeft');
      await key('ArrowLeft');
      expect(document.activeElement).toBe(button('Diminuer le retrait'));
      await key('ArrowRight');
      expect(document.activeElement).toBe(button('Titre 1'));
    });

    it('leaves to the browser an arrow held with another key, and Tab', async () => {
      const { button, key } = await openBar();
      button('Titre 1').focus();

      expect(await key('ArrowRight', { altKey: true })).toBe(false);
      expect(await key('Tab')).toBe(false);
      expect(document.activeElement).toBe(button('Titre 1'));
    });
  });

  describe('buttons', () => {
    it.each<[string, ContentNode]>([
      ['Titre 1', { type: 'heading', attrs: { level: 1 }, content: paragraph.content }],
      ['Titre 2', { type: 'heading', attrs: { level: 2 }, content: paragraph.content }],
      ['Liste à puces', { type: 'bulletList', content: [item] }],
      ['Liste numérotée', { type: 'orderedList', attrs: { start: 1 }, content: [item] }],
    ])('turn the line into « %s » and back, and say which is on', async (name, expected) => {
      const { buttons, click, pressed, nodes } = await openBar();
      const on = () => buttons().filter((button) => button.getAttribute('aria-pressed') === 'true');

      expect(pressed(name)).toBe('false');
      await click(name);
      expect(nodes()).toEqual([expected]);
      expect(on().map((button) => button.textContent.trim())).toEqual([name]);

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

    it('take a title out of its list', async () => {
      const { click, nodes, editor } = await openBar([{ type: 'bulletList', content: [item] }]);

      await click('Titre 1');

      expect(nodes()).toEqual([{ type: 'heading', attrs: { level: 1 }, content: paragraph.content }]);
      expect(() => {
        editor.state.doc.check();
      }).not.toThrow();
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
            ? [item, { type: 'listItem', content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Brom' }] }] }]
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
            ? [item, { type: 'listItem', content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Brom' }] }, { type: 'bulletList', content: [item] }] }]
            : [{ type: 'listItem', content: [paragraph, deepest(levels - 1)] }],
      });
      const { cursorAt, disabled, settle } = await openBar([deepest(5)]);

      cursorAt('Brom');
      await settle();

      expect(disabled('Augmenter le retrait')).toBe('true');
    });

    it('keep the selection of the text on a click', async () => {
      const { button } = await openBar();

      const kept = !button('Gras').dispatchEvent(new MouseEvent('mousedown', { bubbles: true, cancelable: true }));

      expect(kept).toBe(true);
    });
  });
});
