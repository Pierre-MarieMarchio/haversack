import { undoDepth } from '@tiptap/pm/history';
import { vi } from 'vitest';
import examples from '../../../../../testing/document-contents.json';
import { found, openPage, textContent } from '../../../../../testing/written-page';
import type { ContentNode } from '../../models/document.model';
import { blocksOf, isKnownContent } from '../../rules/content.rules';

const paragraph = (text?: string): ContentNode =>
  text === undefined ? { type: 'paragraph' } : { type: 'paragraph', content: [{ type: 'text', text }] };
const title = (level: number, text: string): ContentNode => ({
  type: 'heading',
  attrs: { level },
  content: [{ type: 'text', text }],
});
const item = (...content: ContentNode[]): ContentNode => ({ type: 'listItem', content });
const bullets = (...content: ContentNode[]): ContentNode => ({ type: 'bulletList', content });
const numbers = (start: number, ...content: ContentNode[]): ContentNode => ({
  type: 'orderedList',
  attrs: { start },
  content,
});

const marked = (text: string, ...types: string[]): ContentNode => ({
  type: 'text',
  text,
  marks: types.map((type) => ({ type })),
});
const line = (...content: (string | ContentNode)[]): ContentNode => ({
  type: 'paragraph',
  content: content.map((part) => (typeof part === 'string' ? { type: 'text', text: part } : part)),
});

/** `levels` bulleted lists, one in the other, each with one item named after its level. */
function nested(levels: number, last: readonly ContentNode[] = [], from = 1): ContentNode {
  const rest = from === levels ? last : [nested(levels, last, from + 1)];

  return bullets(item(paragraph(`n${String(from)}`), ...rest));
}

function listLevels(nodes: readonly ContentNode[]): number {
  return Math.max(
    0,
    ...nodes.map(
      (node) => (node.type === 'bulletList' || node.type === 'orderedList' ? 1 : 0) + listLevels(node.content ?? []),
    ),
  );
}

function texts(nodes: readonly ContentNode[]): readonly string[] {
  return nodes.flatMap((node) => (node.text === undefined ? texts(node.content ?? []) : [node.text]));
}

const nestedHtml = (levels: number, from = 1): string =>
  `<ul><li>n${String(from)}${from === levels ? '' : nestedHtml(levels, from + 1)}</li></ul>`;

const shiftAlt = { altKey: true, shiftKey: true };

describe('DocumentEditor', () => {
  describe('with the examples the server reads too', () => {
    it.each(examples.accepted)('opens $name and writes it back unchanged', async ({ content }) => {
      const written = content as unknown as readonly ContentNode[];
      const { editor, nodes, lastWritten } = await openPage([{ type: 'TEXT', content: written }]);

      expect(nodes()).toEqual(written);
      editor.commands.insertContentAt(editor.state.doc.content.size, 'x');
      editor.commands.undo();
      expect(lastWritten()).toEqual({ format: 1, blocks: blocksOf(written) });
    });
  });

  describe('the page', () => {
    it('writes what is typed, and nothing when it only opens', async () => {
      const { type, written, lastWritten } = await openPage();

      expect(written).not.toHaveBeenCalled();
      type('Aria');

      expect(lastWritten()).toEqual(textContent([paragraph('Aria')]));
    });

    it('writes no block once emptied', async () => {
      const { press, lastWritten } = await openPage([
        { type: 'TEXT', content: [title(1, 'Aria'), bullets(item(paragraph('Elfe')))] },
      ]);

      press('a', { ctrlKey: true });
      press('Backspace');

      expect(lastWritten()).toEqual({ format: 1, blocks: [] });
    });

    it('loads its content once, when it opens', async () => {
      const { content, nodes, fixture } = await openPage([{ type: 'TEXT', content: [paragraph('Aria')] }]);

      content.set(textContent([paragraph('Brom')]));
      await fixture.whenStable();

      expect(nodes()).toEqual([paragraph('Aria')]);
    });

    it('says once when it is ready, and takes the cursor when asked', async () => {
      const { ready, fixture, page } = await openPage();

      expect(ready).toHaveBeenCalledOnce();
      fixture.componentInstance.focus();

      expect(document.activeElement).toBe(page);
    });

    it('is named for a screen reader, as a text of several lines', async () => {
      const { page } = await openPage();

      expect(page.getAttribute('role')).toBe('textbox');
      expect(page.getAttribute('aria-label')).toBe('Texte du document');
      expect(page.getAttribute('aria-multiline')).toBe('true');
    });

    it('says what to do on an empty document only', async () => {
      const { element, type } = await openPage();
      const waiting = () => element.querySelector('.is-editor-empty')?.getAttribute('data-placeholder');

      expect(waiting()).toBe("Écrivez ici. Votre texte s'enregistre tout seul.");
      type('a');

      expect(waiting()).toBeUndefined();
    });

    it('keeps the line it scrolls to clear of what stays above the text, however tall it grows', async () => {
      const { element, editor } = await openPage();
      const stays = found(element.querySelector('.writing-head'), 'what stays above the text');

      Object.defineProperty(stays, 'offsetHeight', { value: 108 });

      expect(editor.view.someProp('scrollMargin')).toHaveProperty('top', 113);
      expect(editor.view.someProp('scrollThreshold')).toHaveProperty('top', 113);
    });

    it('destroys its editor with itself', async () => {
      const { editor, fixture } = await openPage();

      fixture.destroy();

      expect(editor.isDestroyed).toBe(true);
    });

    it('shows a script written as text, and runs none', async () => {
      const { page } = await openPage([{ type: 'TEXT', content: [paragraph('<script>alert(1)</script>')] }]);

      expect(page.textContent).toBe('<script>alert(1)</script>');
      expect(page.querySelector('script')).toBeNull();
    });
  });

  describe('titles', () => {
    it('shows them under the title of the document, as h2 and h3', async () => {
      const { page } = await openPage([{ type: 'TEXT', content: [title(1, 'Aria'), title(2, 'Elfe')] }]);

      expect(page.querySelector('h2')?.textContent).toBe('Aria');
      expect(page.querySelector('h3')?.textContent).toBe('Elfe');
      expect(page.querySelector('h1')).toBeNull();
    });

    it('reads the h1 and h2 of another page as titles 1 and 2, and a smaller heading as a paragraph', async () => {
      const { pasteHtml, nodes } = await openPage();

      pasteHtml('<h1>Aria</h1><h2>Elfe</h2><h3>Forêt</h3>');

      expect(nodes()).toEqual([title(1, 'Aria'), title(2, 'Elfe'), paragraph('Forêt')]);
    });

    it('keeps the level of a title copied and pasted', async () => {
      const content = [title(1, 'Aria'), title(2, 'Elfe')];
      const source = await openPage([{ type: 'TEXT', content }]);
      const copied = source.editor.view.serializeForClipboard(source.editor.state.doc.slice(0)).dom.innerHTML;
      const target = await openPage();

      target.pasteHtml(copied);

      expect(target.nodes()).toEqual(content);
    });

    it.each<[string, ContentNode]>([
      ['# ', { type: 'heading', attrs: { level: 1 } }],
      ['## ', { type: 'heading', attrs: { level: 2 } }],
      ['### ', paragraph('### ')],
    ])('turns a line that starts with « %s » into what it asks for', async (typed, expected) => {
      const { type, nodes } = await openPage();

      type(typed);

      expect(nodes()).toEqual([expected]);
    });

    it.each<[string, readonly ContentNode[]]>([
      ['first', [paragraph('Aria')]],
      ['second', [paragraph('Brom'), paragraph('Aria')]],
    ])('stays out of a list: « # » typed in the %s paragraph of an item is text', async (_which, paragraphs) => {
      const { type, cursorAt, nodes } = await openPage([{ type: 'TEXT', content: [bullets(item(...paragraphs))] }]);

      cursorAt('Aria', 0);
      type('# ');

      expect(nodes()).toEqual([bullets(item(...paragraphs.slice(0, -1), paragraph('# Aria')))]);
    });
  });

  describe('numbered lists', () => {
    it.each([
      ['0. ', 1],
      ['3. ', 3],
      ['99999999999. ', 1],
    ])('starts the list typed as « %s » at %i', async (typed, start) => {
      const { type, lastWritten } = await openPage();

      type(`${typed}Aria`);

      expect(lastWritten()).toEqual(textContent([numbers(start, item(paragraph('Aria')))]));
    });

    it.each([
      ['<ol type="a" start="abc">', 1],
      ['<ol start="0">', 1],
      ['<ol start="-2">', 1],
      ['<ol type="I" start="4">', 4],
    ])('keeps of a pasted %s a start of %i and no type', async (opening, start) => {
      const { pasteHtml, lastWritten } = await openPage();

      pasteHtml(`${opening}<li>Aria</li></ol>`);

      expect(lastWritten()).toEqual(textContent([numbers(start, item(paragraph('Aria')))]));
    });

    it.each(['M. Dupont', 'A. Martin', '0. Aria'])('leaves a pasted line « %s » as the text it is', async (line) => {
      const { pasteText, nodes } = await openPage();

      pasteText(line);

      expect(nodes()).toEqual([paragraph(line)]);
    });
  });

  describe('five levels of lists at most', () => {
    it('brings a deeper pasted list back to five levels, every text kept in its order', async () => {
      const { pasteHtml, editor, nodes, lastWritten } = await openPage();

      pasteHtml(
        '<ul><li>n1<ul><li>n2<ul><li>n3<ul><li>n4<ul><li>n5<ul><li>n6a<ul><li>n7</li></ul></li><li>n6b</li></ul>' +
          '<p>after</p></li><li>n5b</li></ul></li></ul></li></ul></li></ul></li></ul>',
      );

      expect(listLevels(nodes())).toBe(5);
      expect(texts(nodes())).toEqual(['n1', 'n2', 'n3', 'n4', 'n5', 'n6a', 'n7', 'n6b', 'after', 'n5b']);
      expect(isKnownContent(lastWritten() ?? textContent([]))).toBe(true);
      expect(() => {
        editor.state.doc.check();
      }).not.toThrow();
    });

    it('does not let a list typed in an item of the fifth level go deeper', async () => {
      const { type, cursorAt, nodes } = await openPage([{ type: 'TEXT', content: [nested(5, [paragraph('deeper')])] }]);

      cursorAt('deeper', 0);
      type('- ');

      expect(listLevels(nodes())).toBe(5);
      expect(texts(nodes())).toEqual(['n1', 'n2', 'n3', 'n4', 'n5', 'deeper']);
    });

    it('stops the shortcut at five levels, and keeps the key', async () => {
      const { type, press, cursorAt, nodes } = await openPage([{ type: 'TEXT', content: [nested(4)] }]);
      cursorAt('n4');
      press('Enter');
      type('last');

      press('ArrowRight', shiftAlt);
      expect(listLevels(nodes())).toBe(5);
      press('Enter');
      type('deeper');

      expect(press('ArrowRight', shiftAlt)).toBe(false);
      expect(listLevels(nodes())).toBe(5);
    });
  });

  describe('keyboard', () => {
    const list = [bullets(item(paragraph('Aria')), item(paragraph('Brom')))];

    async function inSecondItem() {
      const opened = await openPage([{ type: 'TEXT', content: list }]);
      opened.cursorAt('Brom');

      return opened;
    }

    it.each([false, true])('leaves Tab to the browser, in a list too (shift: %s)', async (shiftKey) => {
      const { press, nodes } = await inSecondItem();

      expect(press('Tab', { shiftKey })).toBe(true);
      expect(nodes()).toEqual(list);
    });

    it('indents and outdents an item with Alt+Shift+arrows', async () => {
      const { press, nodes } = await inSecondItem();

      expect(press('ArrowRight', shiftAlt)).toBe(false);
      expect(nodes()).toEqual([bullets(item(paragraph('Aria'), bullets(item(paragraph('Brom')))))]);

      expect(press('ArrowLeft', shiftAlt)).toBe(false);
      expect(nodes()).toEqual(list);
    });

    it.each(['ArrowRight', 'ArrowLeft'])('leaves Alt+Shift+%s to the browser outside a list', async (key) => {
      const { press } = await openPage([{ type: 'TEXT', content: [paragraph('Aria')] }]);

      expect(press(key, shiftAlt)).toBe(true);
    });

    it('makes a paragraph with Shift+Enter, as with Enter', async () => {
      const { type, press, nodes } = await openPage();

      type('Aria');
      press('Enter', { shiftKey: true });
      type('Brom');

      expect(nodes()).toEqual([paragraph('Aria'), paragraph('Brom')]);
    });

    it.each<[string, string, object]>([
      ['Ctrl+Shift+Z', 'Z', { ctrlKey: true, shiftKey: true, keyCode: 90 }],
      ['Ctrl+Y', 'y', { ctrlKey: true }],
    ])('undoes with Ctrl+Z and does again with %s', async (_name, key, modifiers) => {
      const { type, press, nodes } = await openPage();
      type('Aria');

      press('z', { ctrlKey: true });
      expect(nodes()).toEqual([paragraph()]);

      press(key, modifiers);
      expect(nodes()).toEqual([paragraph('Aria')]);
    });
  });

  describe('Backspace at the start of a title', () => {
    const boldTitle: ContentNode = { type: 'heading', attrs: { level: 2 }, content: [marked('Elfe', 'bold')] };

    async function atStartOf(before: readonly ContentNode[], last: ContentNode = title(2, 'Elfe')) {
      const opened = await openPage([{ type: 'TEXT', content: [...before, last] }]);
      opened.cursorAt('Elfe', 0);

      return opened;
    }

    it.each<[string, object]>([
      ['Backspace', {}],
      ['Shift+Backspace', { shiftKey: true }],
      ['Ctrl+Backspace', { ctrlKey: true }],
    ])('gives the text back under %s, its marks kept, which one undo reverts', async (_name, modifiers) => {
      const { press, editor, nodes } = await atStartOf([paragraph('Brom')], boldTitle);

      expect(press('Backspace', modifiers)).toBe(false);

      expect(nodes()).toEqual([paragraph('Brom'), line(marked('Elfe', 'bold'))]);
      expect(undoDepth(editor.state)).toBe(1);
      editor.commands.undo();
      expect(nodes()).toEqual([paragraph('Brom'), boldTitle]);
    });

    it.each<[string, readonly ContentNode[]]>([
      ['on the first line', []],
      ['after a paragraph', [paragraph('Brom')]],
      ['after a title', [title(1, 'Brom')]],
      ['after a list', [bullets(item(paragraph('Brom')))]],
    ])('gives the text back %s', async (_where, before) => {
      const { press, nodes } = await atStartOf(before);

      press('Backspace');

      expect(nodes()).toEqual([...before, paragraph('Elfe')]);
    });

    it('gives the text back to an empty title too', async () => {
      const content = [paragraph('Brom'), { type: 'heading', attrs: { level: 1 } }];
      const { press, editor, nodes } = await openPage([{ type: 'TEXT', content }]);
      editor.commands.setTextSelection(editor.state.doc.content.size - 1);

      press('Backspace');

      expect(nodes()).toEqual([paragraph('Brom'), paragraph()]);
    });

    it.each<[string, ContentNode, readonly ContentNode[]]>([
      ['joins it to a paragraph before', paragraph('Brom'), [paragraph('BromElfe')]],
      ['joins it to a title before', title(1, 'Brom'), [title(1, 'BromElfe')]],
      [
        'makes an item of it after a list',
        bullets(item(paragraph('Brom'))),
        [bullets(item(paragraph('Brom')), item(paragraph('Elfe')))],
      ],
    ])('then, pressed again, %s', async (_name, before, expected) => {
      const { press, nodes } = await atStartOf([before]);

      press('Backspace');
      press('Backspace');

      expect(nodes()).toEqual(expected);
    });

    it.each<[string, readonly ContentNode[], ContentNode, readonly ContentNode[]]>([
      [
        'of a second item',
        [],
        bullets(item(paragraph('Brom')), item(paragraph('Elfe'))),
        [bullets(item(paragraph('Brom'), paragraph('Elfe')))],
      ],
      [
        'of the one item after a paragraph',
        [paragraph('Brom')],
        bullets(item(paragraph('Elfe'))),
        [paragraph('Brom'), paragraph('Elfe')],
      ],
    ])('is left to the editor at the start of any other line, %s', async (_where, before, last, expected) => {
      const { press, nodes } = await atStartOf(before, last);

      press('Backspace');

      expect(nodes()).toEqual(expected);
    });

    it('gives « # » back first, right after it made the title', async () => {
      const { type, press, nodes } = await openPage();
      type('# ');

      press('Backspace');

      expect(nodes()).toEqual([paragraph('# ')]);
    });

    it.each<[string, number, number, ContentNode]>([
      ['in the middle of it', 2, 2, title(2, 'Elfe')],
      ['on a selection that starts it', 0, 2, title(2, 'fe')],
    ])('leaves a title as it is %s', async (_where, from, to, expected) => {
      const { press, editor, nodes } = await atStartOf([]);
      editor.commands.setTextSelection({ from: from + 1, to: to + 1 });

      press('Backspace');

      expect(nodes()).toEqual([expected]);
    });

    it.each<[string, string, object]>([
      ['Alt+Backspace', 'Backspace', { altKey: true }],
      ['Ctrl+H', 'h', { ctrlKey: true, keyCode: 72 }],
    ])('leaves %s to the browser on a PC', async (_name, key, modifiers) => {
      const { press, nodes } = await atStartOf([paragraph('Brom')]);

      expect(press(key, modifiers)).toBe(true);
      expect(nodes()).toEqual([paragraph('Brom'), title(2, 'Elfe')]);
    });

    describe.each(['MacIntel', 'iPad'])('on %s', (platform) => {
      beforeEach(() => {
        vi.spyOn(navigator, 'platform', 'get').mockReturnValue(platform);
      });

      afterEach(() => {
        vi.restoreAllMocks();
      });

      const keys: readonly [string, string, object][] = [
        ['Option+Backspace', 'Backspace', { altKey: true }],
        ['Ctrl+H', 'h', { ctrlKey: true, keyCode: 72 }],
      ];

      it.each(keys)('gives the text back under %s', async (_name, key, modifiers) => {
        const { press, nodes } = await atStartOf([paragraph('Brom')]);

        press(key, modifiers);

        expect(nodes()).toEqual([paragraph('Brom'), paragraph('Elfe')]);
      });

      it.each(keys)('gives « # » back first under %s', async (_name, key, modifiers) => {
        const { type, press, nodes } = await openPage();
        type('# ');

        press(key, modifiers);

        expect(nodes()).toEqual([paragraph('# ')]);
      });
    });
  });

  describe('the shortcuts of the styles', () => {
    const ctrlAlt = { ctrlKey: true, altKey: true };
    const list = bullets(item(paragraph('Aria')));

    it('leaves a line of a list in its list with Ctrl+Alt+0, and keeps the key', async () => {
      const { press, cursorAt, editor, nodes } = await openPage([{ type: 'TEXT', content: [list] }]);
      cursorAt('Aria');

      expect(press('0', ctrlAlt)).toBe(false);

      expect(nodes()).toEqual([list]);
      expect(undoDepth(editor.state)).toBe(0);
    });

    it('gives the text back to a title with Ctrl+Alt+0', async () => {
      const { press, cursorAt, nodes } = await openPage([{ type: 'TEXT', content: [title(2, 'Aria')] }]);
      cursorAt('Aria');

      press('0', ctrlAlt);

      expect(nodes()).toEqual([paragraph('Aria')]);
    });

    it.each([1, 2])('makes a title %i with its digit, and gives the text back the second time', async (level) => {
      const { press, cursorAt, nodes } = await openPage([{ type: 'TEXT', content: [paragraph('Aria')] }]);
      cursorAt('Aria');

      press(String(level), ctrlAlt);
      expect(nodes()).toEqual([title(level, 'Aria')]);

      expect(press(String(level), ctrlAlt)).toBe(false);
      expect(nodes()).toEqual([paragraph('Aria')]);
    });

    it.each([1, 2])('makes titles %i of a selection that holds a list, as the menu does', async (level) => {
      const { press, editor, nodes } = await openPage([{ type: 'TEXT', content: [paragraph('Brom'), list] }]);
      editor.commands.selectAll();

      press(String(level), ctrlAlt);

      expect(nodes()).toEqual([title(level, 'Brom'), title(level, 'Aria')]);
    });
  });

  describe('a paste', () => {
    it.each<[string, string, readonly ContentNode[]]>([
      ['a table', '<table><tr><td>Aria</td><td>Elfe</td></tr></table>', [paragraph('Aria'), paragraph('Elfe')]],
      ['an image', '<p>Aria<img src="x.png" onerror="window.pasted = true"></p>', [paragraph('Aria')]],
      ['a link', '<p><a href="javascript:alert(1)">Aria</a></p>', [paragraph('Aria')]],
      ['a script', '<p>Aria</p><script>window.pasted = true</script>', [paragraph('Aria')]],
      ['a handler', '<p onclick="window.pasted = true" style="color: red">Aria</p>', [paragraph('Aria')]],
      ['an underline and a quote', '<blockquote><p><u>Aria</u></p></blockquote>', [paragraph('Aria')]],
      ['a heading in a list', '<ul><li>Aria<h1>Elfe</h1></li></ul>', [bullets(item(paragraph('Aria'))), title(1, 'Elfe')]],
    ])('keeps of %s what the page allows', async (_name, html, expected) => {
      const { pasteHtml, page, nodes } = await openPage();

      pasteHtml(html);

      expect(nodes()).toEqual(expected);
      expect(page.querySelector('img:not(.ProseMirror-separator), a, script, table, [onclick]')).toBeNull();
      expect(window).not.toHaveProperty('pasted');
    });

    it('keeps bold and italic', async () => {
      const { pasteHtml, nodes } = await openPage();

      pasteHtml('<p><b>Aria</b> <i>Brom</i></p>');

      expect(nodes()).toEqual([
        {
          type: 'paragraph',
          content: [
            { type: 'text', text: 'Aria', marks: [{ type: 'bold' }] },
            { type: 'text', text: ' ' },
            { type: 'text', text: 'Brom', marks: [{ type: 'italic' }] },
          ],
        },
      ]);
    });

    const lines = '<span style="display: block">Aria</span><span style="display: block">Brom</span>';
    it.each<[string, string, readonly ContentNode[]]>([
      ['shown on two lines', `<h1>${lines}</h1>`, [title(1, 'Aria'), title(1, 'Brom')]],
      ['copied from here', `<h3 data-level="2">${lines}</h3>`, [title(2, 'Aria'), title(2, 'Brom')]],
      [
        'laid out in a row, its anchor first',
        '<h2 style="display: flex"><a>#</a><span>Aria</span></h2>',
        [title(2, '#'), title(2, 'Aria')],
      ],
      ['made of paragraphs', '<h2><p>Aria</p><p>Brom</p></h2>', [title(2, 'Aria'), title(2, 'Brom')]],
      [
        'around a list, which stays one',
        '<h2>Aria<ul><li>Brom</li></ul>Cyr</h2>',
        [title(2, 'Aria'), bullets(item(paragraph('Brom'))), title(2, 'Cyr')],
      ],
      ['that shows a picture beside its words', '<h2 style="display: flex"><img><span>Aria</span></h2>', [title(2, 'Aria')]],
    ])('makes a title of every line of a title %s', async (_name, html, expected) => {
      const { pasteHtml, nodes } = await openPage();

      pasteHtml(html);

      expect(nodes()).toEqual(expected);
    });

    it('keeps the italic a style writes around a block, and the blanks it keeps', async () => {
      const { pasteHtml, nodes } = await openPage();

      pasteHtml(
        '<span style="font-style: italic"><div>Aria</div></span>' +
          '<span style="white-space: pre-wrap"><div>Brom   Cyr</div></span>',
      );

      expect(nodes()).toEqual([
        { type: 'paragraph', content: [{ type: 'text', text: 'Aria', marks: [{ type: 'italic' }] }] },
        paragraph('Brom   Cyr'),
      ]);
    });

    it('keeps the bold of an inline element on the blocks it holds', async () => {
      const { pasteHtml, nodes } = await openPage();

      pasteHtml('<b><div>Aria</div><ul><li>Brom</li></ul></b>');

      const bold = (text: string): ContentNode => ({
        type: 'paragraph',
        content: [{ type: 'text', text, marks: [{ type: 'bold' }] }],
      });
      expect(nodes()).toEqual([bold('Aria'), bullets(item(bold('Brom')))]);
    });

    it('keeps plain text as it is, its asterisks too', async () => {
      const { pasteText, nodes } = await openPage();

      pasteText('Jet *secret* de <script>');

      expect(nodes()).toEqual([paragraph('Jet *secret* de <script>')]);
    });

    it.each<[string, string, readonly ContentNode[]]>([
      ['in a paragraph', '<p>Aria<br>Brom</p>', [paragraph('Aria'), paragraph('Brom')]],
      ['between words alone', 'Aria<br>Brom', [paragraph('Aria'), paragraph('Brom')]],
      ['twice in a row', '<p>Aria<br><br>Brom</p>', [paragraph('Aria'), paragraph(), paragraph('Brom')]],
      ['in a list item', '<ul><li>Aria<br>Brom</li></ul>', [bullets(item(paragraph('Aria'), paragraph('Brom')))]],
      ['that fills an empty line', '<p>Aria</p><p><br></p><p>Brom</p>', [paragraph('Aria'), paragraph(), paragraph('Brom')]],
      ['between two blocks', '<p>Aria</p><br><p>Brom</p>', [paragraph('Aria'), paragraph('Brom')]],
      [
        'alone in its div',
        '<div>Aria</div><div><br></div><div>Brom</div>',
        [paragraph('Aria'), paragraph(), paragraph('Brom')],
      ],
      ...[
        ['alone in an inline element of its div', '<div><span><br></span></div>'],
        ['alone in inline elements one in another', '<div><span><b><i><br></i></b></span></div>'],
        ['alone in a quote', '<blockquote><br></blockquote>'],
        ['alone in a section', '<section><br></section>'],
        ['alone in a preformatted block', '<pre>\n\n</pre>'],
        ['alone between two divs', '<br>'],
        ['that a return makes between two divs', '<span style="white-space: pre-wrap">\n</span>'],
      ].map<[string, string, readonly ContentNode[]]>(([name, between]) => [
        name,
        `<div>Aria</div>${between}<div>Brom</div>`,
        [paragraph('Aria'), paragraph(), paragraph('Brom')],
      ]),
      [
        'that a style makes between inline elements',
        '<p><span style="display: block">Aria</span><a style="display: block">Brom</a>Cyr</p>',
        [paragraph('Aria'), paragraph('Brom'), paragraph('Cyr')],
      ],
      [
        'that a style makes around an element of a list item',
        '<ul><li>Aria<span style="display: flex">Brom</span></li></ul>',
        [bullets(item(paragraph('Aria'), paragraph('Brom')))],
      ],
      [
        'alone in a title, which stays one',
        '<p>Aria</p><h1><br></h1><p>Brom</p>',
        [paragraph('Aria'), { type: 'heading', attrs: { level: 1 } }, paragraph('Brom')],
      ],
      [
        'that ends a section',
        '<section>Aria<br></section><section>Brom</section>',
        [paragraph('Aria'), paragraph('Brom')],
      ],
      ...['dt', 'main', 'nav', 'center'].map<[string, string, readonly ContentNode[]]>((tag) => [
        `before the «${tag}» the browser sets apart`,
        `<div>Aria<br><${tag}>Brom</${tag}></div><${tag}>Cyr</${tag}>Dara`,
        [paragraph('Aria'), paragraph('Brom'), paragraph('Cyr'), paragraph('Dara')],
      ]),
      [
        'that ends a term of a definition list',
        '<dl><dt>Aria<br></dt><dt>Brom</dt></dl>',
        [paragraph('Aria'), paragraph('Brom')],
      ],
      [
        'left between two sections',
        '<section>Aria</section><br><section>Brom</section>',
        [paragraph('Aria'), paragraph(), paragraph('Brom')],
      ],
      [
        'that only links shown as cards make',
        '<a style="display: block"><div>Aria</div></a><a style="display: block"><p>Brom</p></a>',
        [paragraph('Aria'), paragraph('Brom')],
      ],
      [
        'that ends an element its style makes a block',
        '<span style="display: block">Aria<br></span><span style="display: block">Brom</span>',
        [paragraph('Aria'), paragraph('Brom')],
      ],
      [
        'that a picture shown as a block makes',
        '<p>Aria<img style="display: block">Brom</p>',
        [paragraph('Aria'), paragraph('Brom')],
      ],
      [
        'around a list held by a flexible element',
        '<span style="display: flex"><ul><li>Aria</li></ul></span>Brom',
        [bullets(item(paragraph('Aria'))), paragraph('Brom')],
      ],
      [
        'between the items of a flexible element',
        '<div style="display: flex"><span>Aria</span><span>Brom</span></div>',
        [paragraph('Aria'), paragraph('Brom')],
      ],
      [
        'around a block held by an inline element, and no other',
        '<div>Aria<span>Brom<div>Cyr</div></span>Dara</div>',
        [paragraph('AriaBrom'), paragraph('Cyr'), paragraph('Dara')],
      ],
      [
        'alone in a heading the editor reads as a paragraph',
        '<h3><br></h3><p>Aria</p>',
        [paragraph(), paragraph('Aria')],
      ],
      [
        'alone on its line inside an inline element',
        '<p>Aria</p><center>\n  <a>\n<br>\n</a></center><p>Brom</p>',
        [paragraph('Aria'), paragraph(), paragraph('Brom')],
      ],
      ['before a nested block', '<div>Aria<br><div>Brom</div></div>', [paragraph('Aria'), paragraph('Brom')]],
      ['before a line of one hard space', '<p>Aria<br>&nbsp;</p>', [paragraph('Aria'), paragraph('\u00a0')]],
      ['of a preformatted block', '<pre>Aria\nBrom</pre>', [paragraph('Aria'), paragraph('Brom')]],
      ['of preformatted code', '<pre><code>Aria\nBrom\n</code></pre>', [paragraph('Aria'), paragraph('Brom')]],
      ['written for Windows', '<pre>Aria\r\nBrom\r\n</pre>', [paragraph('Aria'), paragraph('Brom')]],
      [
        'left empty in a preformatted block',
        '<pre>Aria\n\n\nBrom</pre>',
        [paragraph('Aria'), paragraph(), paragraph(), paragraph('Brom')],
      ],
      [
        'of preformatted text in a list item',
        '<ul><li><pre>Aria\nBrom</pre></li></ul>',
        [bullets(item(paragraph('Aria'), paragraph('Brom')))],
      ],
      ...['pre', 'pre-wrap', 'pre-line', 'break-spaces'].map<[string, string, readonly ContentNode[]]>((kept) => [
        `under white-space: ${kept}`,
        `<div style="white-space: ${kept}">Aria\nBrom</div>`,
        [paragraph('Aria'), paragraph('Brom')],
      ]),
      [
        'a parent keeps, through a child that inherits',
        '<div style="white-space: pre-wrap"><p><span style="white-space: inherit">Aria\nBrom</span></p></div>',
        [paragraph('Aria'), paragraph('Brom')],
      ],
    ])('makes paragraphs of a line break %s', async (_name, html, expected) => {
      const { pasteHtml, nodes } = await openPage();

      pasteHtml(html);

      expect(nodes()).toEqual(expected);
    });

    it.each([
      ['a blank', '<p>Aria<br>\n</p>'],
      ['a comment', '<p>Aria<br><!--EndFragment--></p>'],
      ['the end of the inline element around it', '<p><span>Aria<br></span> </p>'],
      ['an inline element that holds nothing', '<div>Aria<br><span><b></b> </span></div>'],
      ['nothing, in a cell beside it', '<table><tr><td>Aria</td><td><br></td></tr></table>'],
    ])('adds no empty paragraph for a line break followed by %s alone', async (_name, html) => {
      const { pasteHtml, nodes } = await openPage();

      pasteHtml(html);

      expect(nodes()).toEqual([paragraph('Aria')]);
    });

    it.each([
      ['ordinary text', '<p>Aria\nBrom</p>'],
      ['a preformatted block told to collapse', '<pre style="white-space: normal">Aria\nBrom</pre>'],
      [
        'a child that collapses under a parent that keeps',
        '<div style="white-space: pre-wrap"><p style="white-space: nowrap">Aria\nBrom</p></div>',
      ],
    ])('leaves as a space the return of %s', async (_name, html) => {
      const { pasteHtml, nodes } = await openPage();

      pasteHtml(html);

      expect(nodes()).toEqual([paragraph('Aria Brom')]);
    });

    it('adds nothing for the returns that lay out the tags of a preformatted list or table', async () => {
      const { pasteHtml, nodes } = await openPage();

      pasteHtml(
        '<div style="white-space: pre-wrap"><ul>\n\n<li>Aria</li>\n\n  <li>Brom</li></ul>' +
          '<ol>\n\n<li>Cyr</li>\n\n</ol><table>\n\n<colgroup>\n\n<col>\n\n</colgroup>\n\n' +
          '<thead>\n\n<tr>\n\n<th>Dara</th></tr></thead>\n\n<tbody>\n\n  <tr>\n\n<td>Elfe</td>\n\n</tr>' +
          '\n\n</tbody>\n\n<tfoot>\n\n<tr><td>Fen</td></tr></tfoot></table></div>',
      );

      expect(nodes()).toEqual([
        bullets(item(paragraph('Aria')), item(paragraph('Brom'))),
        numbers(1, item(paragraph('Cyr'))),
        paragraph('Dara'),
        paragraph('Elfe'),
        paragraph('Fen'),
      ]);
    });

    it('keeps a page copied from the editor as it was', async () => {
      const content = [
        paragraph('  Aria  '),
        paragraph(),
        bullets(item(paragraph('Brom'), paragraph())),
        numbers(3, item(paragraph('Cyr'))),
        paragraph('Dara'),
      ];
      const source = await openPage([{ type: 'TEXT', content }]);
      const copied = source.editor.view.serializeForClipboard(source.editor.state.doc.slice(0)).dom.innerHTML;
      const target = await openPage();

      target.pasteHtml(copied);

      expect(target.nodes()).toEqual(content);
    });
  });

  describe('a copy from another application', () => {
    const docs = (body: string) =>
      `<meta charset='utf-8'><b style="font-weight:normal;" id="docs-internal-guid-1f0e9c2a-7fff-4b1d">` +
      `${body}</b><br class="Apple-interchange-newline">`;
    const run = (text: string, weight = 400, style = 'normal') =>
      `<span style="font-size:11pt;font-family:Arial,sans-serif;color:#000000;background-color:transparent;` +
      `font-weight:${String(weight)};font-style:${style};font-variant:normal;text-decoration:none;` +
      `vertical-align:baseline;white-space:pre-wrap;">${text}</span>`;
    const spaced = 'dir="ltr" style="line-height:1.38;margin-top:0pt;margin-bottom:0pt;"';
    const paragraphOfDocs = (runs: string) => `<p ${spaced}>${runs}</p>`;
    const itemOfDocs = (level: number, text: string) =>
      `<li dir="ltr" style="list-style-type:disc;font-size:11pt;white-space:pre;" aria-level="${String(level)}">` +
      `<p ${spaced} role="presentation">${run(text)}</p></li>`;

    const word = (body: string) =>
      `<html xmlns:o="urn:schemas-microsoft-com:office:office" xmlns:w="urn:schemas-microsoft-com:office:word">\r\n` +
      `<head>\r\n<meta http-equiv=Content-Type content="text/html; charset=utf-8">\r\n` +
      `<!--[if gte mso 9]><xml><o:OfficeDocumentSettings><o:AllowPNG/>` +
      `</o:OfficeDocumentSettings></xml><![endif]-->\r\n` +
      `<style>\r\n<!--\r\np.MsoNormal {margin:0cm; font-size:11.0pt;}\r\n-->\r\n</style>\r\n</head>\r\n` +
      `<body lang=FR style='tab-interval:35.4pt'>\r\n<!--StartFragment-->\r\n\r\n${body}\r\n\r\n` +
      `<!--EndFragment-->\r\n</body>\r\n</html>`;

    const libreOffice = (body: string) =>
      `<!DOCTYPE HTML PUBLIC "-//W3C//DTD HTML 4.0 Transitional//EN">\n<html>\n<head>\n` +
      `\t<meta http-equiv="content-type" content="text/html; charset=utf-8"/>\n\t<title></title>\n` +
      `\t<style type="text/css">\n\t\tp { margin-bottom: 0.25cm; line-height: 115% }\n` +
      `\t\th1.western { font-family: "Liberation Sans", sans-serif }\n\t</style>\n</head>\n` +
      `<body lang="fr-FR" dir="ltr">\n${body}\n</body>\n</html>`;
    const spacedByLibreOffice = 'style="line-height: 100%; margin-bottom: 0cm"';

    it.each<[string, string, readonly ContentNode[]]>([
      [
        'Google Docs, its titles and styled words',
        docs(
          `<h1 dir="ltr" style="line-height:1.38;margin-top:20pt;margin-bottom:6pt;">${run('Aria')}</h1>` +
            paragraphOfDocs(run('Une ') + run('elfe', 700) + run(' très ') + run('discrète', 400, 'italic')) +
            `<br />` +
            paragraphOfDocs(run('Cyr', 700, 'italic')) +
            `<br />` +
            `<h2 dir="ltr" style="line-height:1.38;margin-top:18pt;margin-bottom:6pt;">${run('Brom')}</h2>`,
        ),
        [
          title(1, 'Aria'),
          line('Une ', marked('elfe', 'bold'), ' très ', marked('discrète', 'italic')),
          line(marked('Cyr', 'bold', 'italic')),
          paragraph(),
          title(2, 'Brom'),
        ],
      ],
      [
        'Google Docs, a list in a list',
        docs(
          `<ul style="margin-top:0;margin-bottom:0;padding-inline-start:48px;">${itemOfDocs(1, 'Aria')}` +
            `<ul style="margin-top:0;margin-bottom:0;padding-inline-start:48px;">${itemOfDocs(2, 'Brom')}</ul>` +
            `${itemOfDocs(1, 'Cyr')}</ul>`,
        ),
        [bullets(item(paragraph('Aria'), bullets(item(paragraph('Brom')))), item(paragraph('Cyr')))],
      ],
      [
        'Word',
        word(
          `<h1>Aria<o:p></o:p></h1>\r\n\r\n` +
            `<p class=MsoNormal>Une <b>elfe</b> très <i>discrète</i><o:p></o:p></p>\r\n\r\n` +
            `<p class=MsoNormal><o:p>&nbsp;</o:p></p>\r\n\r\n` +
            `<p class=MsoNormal><span style='mso-bidi-font-weight:bold'>Brom</span> et <b\r\n` +
            `style='mso-bidi-font-weight:normal'><span style='color:red'>Cyr</span></b><o:p></o:p></p>\r\n\r\n` +
            `<p class=MsoNormal><!--[if gte vml 1]><v:shape id="x"/><![endif]-->` +
            `<![if !vml]><![endif]>Dara<o:p></o:p></p>`,
        ),
        [
          title(1, 'Aria'),
          line('Une ', marked('elfe', 'bold'), ' très ', marked('discrète', 'italic')),
          paragraph('\u00a0'),
          line('Brom et ', marked('Cyr', 'bold')),
          paragraph('Dara'),
        ],
      ],
      [
        'LibreOffice',
        libreOffice(
          `<h1 class="western">Aria</h1>\n` +
            `<p ${spacedByLibreOffice}>Une <b>elfe</b> très <i>discrète</i></p>\n` +
            `<p ${spacedByLibreOffice}><br/>\n\n</p>\n` +
            `<ul>\n\t<li><p ${spacedByLibreOffice}>Brom</p>\n\t<ul>\n` +
            `\t\t<li><p ${spacedByLibreOffice}><i><b>Cyr</b></i></p>\n` +
            `\t</ul>\n\t<li><p ${spacedByLibreOffice}>Dara</p>\n</ul>`,
        ),
        [
          title(1, 'Aria'),
          line('Une ', marked('elfe', 'bold'), ' très ', marked('discrète', 'italic')),
          paragraph(),
          bullets(
            item(paragraph('Brom'), bullets(item(line(marked('Cyr', 'bold', 'italic'))))),
            item(paragraph('Dara')),
          ),
        ],
      ],
    ])('keeps the titles, lists and marks of %s', async (_name, html, expected) => {
      const { pasteHtml, nodes } = await openPage();

      pasteHtml(html);

      expect(nodes()).toEqual(expected);
    });
  });

  describe('characters the database cannot keep', () => {
    const refused = 'a\u0000b\uD800c\uDC00d🌲';

    it('drops them as they are typed', async () => {
      const { type, editor, lastWritten } = await openPage();

      type('A');
      editor.commands.insertContent(refused);

      expect(lastWritten()).toEqual(textContent([paragraph('Aabcd🌲')]));
    });

    it('drops them from a paste', async () => {
      const { pasteText, lastWritten } = await openPage();

      pasteText(refused);

      expect(lastWritten()).toEqual(textContent([paragraph('abcd🌲')]));
    });
  });

  it('writes nothing but what the App and the server know, through typing, buttons and pastes', async () => {
    const { type, press, click, chooseStyle, pasteHtml, pasteText, editor, written } = await openPage();

    type('# Aria');
    press('Enter');
    type('0. un');
    press('Enter');
    type('# deux');
    await chooseStyle('Titre 1');
    type(' **gras** *penché* ');
    press('Enter');
    await click('Liste à puces');
    type('trois');
    press('Enter');
    type('quatre');
    await click('Augmenter le retrait');
    await chooseStyle('Titre 2');
    await click('Liste numérotée');
    await click('Gras');
    await click('Italique');
    type('cinq');
    press('Enter');
    pasteHtml(`<ol type="a" start="abc"><li>six</li></ol>${nestedHtml(7)}<table><tr><td><h1>sept</h1></td></tr></table>`);
    pasteText('3. huit\n4. neuf\u0000\uD800');
    editor.commands.selectAll();
    await click('Liste à puces');
    await click('Augmenter le retrait');
    await click('Diminuer le retrait');

    expect(written.mock.calls.length).toBeGreaterThan(20);
    for (const [content] of written.mock.calls) {
      expect(isKnownContent(content)).toBe(true);
    }
  });
});
