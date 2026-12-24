import { undoDepth } from '@tiptap/pm/history';
import { openPage } from '../../../../../testing/written-page';
import type { ContentNode } from '../../models/document.model';
import { applyTextStyle, textStyleOf, type TextStyle } from './text-style';

const content = (text: string): ContentNode[] => [{ type: 'text', text }];
const paragraph = (text: string): ContentNode => ({ type: 'paragraph', content: content(text) });
const title = (level: 1 | 2, text: string): ContentNode => ({ type: 'heading', attrs: { level }, content: content(text) });
const item = (...nodes: ContentNode[]): ContentNode => ({ type: 'listItem', content: nodes });
const bullets = (...items: ContentNode[]): ContentNode => ({ type: 'bulletList', content: items });

const openText = (...nodes: ContentNode[]) => openPage([{ type: 'TEXT', content: nodes }]);

describe('textStyleOf', () => {
  it.each<[TextStyle, ContentNode]>([
    ['text', paragraph('Aria')],
    ['title1', title(1, 'Aria')],
    ['title2', title(2, 'Aria')],
    ['text', bullets(item(paragraph('Aria')))],
  ])('says « %s » of the line the cursor is in', async (style, node) => {
    const { editor, cursorAt } = await openText(node);

    cursorAt('Aria');

    expect(textStyleOf(editor.state)).toBe(style);
  });

  it.each<[string, TextStyle | 'mixed', readonly ContentNode[]]>([
    ['a title and a paragraph', 'mixed', [title(1, 'Aria'), paragraph('Brom')]],
    ['titles of two levels', 'mixed', [title(1, 'Aria'), title(2, 'Brom')]],
    ['a title and a list', 'mixed', [title(2, 'Aria'), bullets(item(paragraph('Brom')))]],
    ['two titles of one level', 'title2', [title(2, 'Aria'), title(2, 'Brom')]],
    ['a paragraph and a list', 'text', [paragraph('Aria'), bullets(item(paragraph('Brom')))]],
  ])('reads a whole selection, of %s', async (_name, style, nodes) => {
    const { editor } = await openText(...nodes);

    editor.commands.selectAll();

    expect(textStyleOf(editor.state)).toBe(style);
  });
});

describe('applyTextStyle', () => {
  it('turns every line of the selection into a title of the level', async () => {
    const { editor, nodes } = await openText(paragraph('Aria'), title(1, 'Brom'));
    editor.commands.selectAll();

    applyTextStyle(editor, 'title2');

    expect(nodes()).toEqual([title(2, 'Aria'), title(2, 'Brom')]);
  });

  it('turns a selection that holds a list into titles altogether, which one undo gives back', async () => {
    const before = [paragraph('Aria'), bullets(item(paragraph('Brom'), bullets(item(paragraph('Cyr')))))];
    const opened = await openText(...before);
    const { editor, nodes } = opened;
    editor.commands.selectAll();

    applyTextStyle(editor, 'title1');

    expect(nodes()).toEqual([title(1, 'Aria'), title(1, 'Brom'), title(1, 'Cyr')]);
    // One write is one transaction: the history would merge two that follow each other closely, and hide them.
    expect(opened.written).toHaveBeenCalledTimes(1);
    expect(undoDepth(editor.state)).toBe(1);
    editor.commands.undo();
    expect(nodes()).toEqual(before);
  });

  it('takes an item out of its list to make a title of it', async () => {
    const { editor, nodes, cursorAt } = await openText(bullets(item(paragraph('Aria'))));
    cursorAt('Aria');

    applyTextStyle(editor, 'title1');

    expect(nodes()).toEqual([title(1, 'Aria')]);
    expect(() => {
      editor.state.doc.check();
    }).not.toThrow();
  });

  it('changes the titles alone for « text », and leaves the items in their list', async () => {
    const list = bullets(item(paragraph('Brom')));
    const { editor, nodes } = await openText(title(1, 'Aria'), list, title(2, 'Cyr'));
    editor.commands.selectAll();

    applyTextStyle(editor, 'text');

    expect(nodes()).toEqual([paragraph('Aria'), list, paragraph('Cyr')]);
  });

  it.each<[TextStyle, ContentNode]>([
    ['text', paragraph('Aria')],
    ['text', bullets(item(paragraph('Aria')))],
    ['title1', title(1, 'Aria')],
    ['title2', title(2, 'Aria')],
  ])('changes nothing when « %s » is in force, the undo history included', async (style, node) => {
    const { editor, nodes, cursorAt, written } = await openText(node);
    cursorAt('Aria');

    applyTextStyle(editor, style);

    expect(nodes()).toEqual([node]);
    expect(undoDepth(editor.state)).toBe(0);
    expect(written).not.toHaveBeenCalled();
  });
});
